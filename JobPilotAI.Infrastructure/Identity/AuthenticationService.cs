using JobPilotAI.Application.DTOs.Authentication;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Infrastructure.Persistence;
using JobPilotAI.Application.Configuration;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JobPilotAI.Infrastructure.Identity;

public sealed class AuthenticationService : IAuthenticationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly JobPilotDbContext _dbContext;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _timeProvider;
    private readonly IEmailSender _emailSender;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, JobPilotDbContext dbContext,
        ITokenService tokenService, TimeProvider timeProvider, IEmailSender emailSender,
        Microsoft.Extensions.Options.IOptions<JwtSettings> jwtSettings, ILogger<AuthenticationService> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
        _tokenService = tokenService;
        _timeProvider = timeProvider;
        _emailSender = emailSender;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<AuthenticationResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var email = request.Email.Trim();
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = false };
        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
                throw new DuplicateEmailException();
            throw new RegistrationRejectedException();
        }

        await EnsureRoleExistsAsync("Candidate");
        var roleResult = await _userManager.AddToRoleAsync(user, "Candidate");
        if (!roleResult.Succeeded) throw new RegistrationRejectedException();

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthenticationResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || await _userManager.IsLockedOutAsync(user))
            throw new InvalidCredentialsException();

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user);
            throw new InvalidCredentialsException();
        }
        await _userManager.ResetAccessFailedCountAsync(user);

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthenticationResponseDto> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var tokenHash = _tokenService.HashRefreshToken(refreshToken);
        var stored = await _dbContext.RefreshTokens.SingleOrDefaultAsync(
            token => token.TokenHash == tokenHash, cancellationToken);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (stored is null || stored.ExpiresAtUtc <= now)
            throw new InvalidCredentialsException();
        if (stored.RevokedAtUtc is not null)
        {
            if (stored.ReplacedByTokenHash is not null)
                await RevokeTokenFamilyAsync(stored.UserId, stored.TokenFamilyId, cancellationToken);
            throw new InvalidCredentialsException();
        }

        var user = await _userManager.FindByIdAsync(stored.UserId);
        if (user is null)
            throw new InvalidCredentialsException();

        var replacement = _tokenService.CreateRefreshToken();
        var replacementHash = _tokenService.HashRefreshToken(replacement.Token);
        stored.TokenFamilyId ??= Guid.NewGuid();
        stored.RevokedAtUtc = now;
        stored.ReplacedByTokenHash = replacementHash;
        _dbContext.RefreshTokens.Add(new StoredRefreshToken
        {
            UserId = user.Id,
            TokenHash = replacementHash,
            TokenFamilyId = stored.TokenFamilyId,
            CreatedAtUtc = now,
            ExpiresAtUtc = replacement.ExpiresAtUtc
        });
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _dbContext.ChangeTracker.Clear();
            var current = await _dbContext.RefreshTokens.AsNoTracking()
                .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
            await RevokeTokenFamilyAsync(stored.UserId, current?.TokenFamilyId ?? stored.TokenFamilyId, cancellationToken);
            throw new InvalidCredentialsException();
        }

        return await CreateResponseAsync(user, replacement);
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var tokenHash = _tokenService.HashRefreshToken(refreshToken);
        var stored = await _dbContext.RefreshTokens.SingleOrDefaultAsync(
            token => token.TokenHash == tokenHash, cancellationToken);
        if (stored is null || stored.RevokedAtUtc is not null)
            return;

        stored.RevokedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await _userManager.FindByIdAsync(userId) ?? throw new InvalidCredentialsException();
        var roles = await _userManager.GetRolesAsync(user);
        return new CurrentUserDto(user.Id, user.Email ?? string.Empty, roles.ToArray());
    }

    public async Task ChangePasswordAsync(string userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await _userManager.FindByIdAsync(userId) ?? throw new InvalidCredentialsException();
        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) throw new PasswordOperationRejectedException();
        await RevokeAllRefreshTokensAsync(user.Id, cancellationToken);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_emailSender.IsConfigured) return;
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null) return;
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var resetUrl = $"{_jwtSettings.PasswordResetUrl.TrimEnd('#')}#email={Uri.EscapeDataString(user.Email ?? string.Empty)}&token={Uri.EscapeDataString(token)}";
        try { await _emailSender.SendPasswordResetAsync(user.Email!, resetUrl, cancellationToken); }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning("Password reset email delivery failed: {ErrorType}", exception.GetType().Name);
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null) throw new PasswordOperationRejectedException();
        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded) throw new PasswordOperationRejectedException();
        await RevokeAllRefreshTokensAsync(user.Id, cancellationToken);
    }

    private async Task RevokeAllRefreshTokensAsync(string userId, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var active = await _dbContext.RefreshTokens.Where(token => token.UserId == userId && token.RevokedAtUtc == null).ToListAsync(cancellationToken);
        foreach (var token in active) token.RevokedAtUtc = now;
        if (active.Count > 0) await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task RevokeTokenFamilyAsync(string userId, Guid? familyId, CancellationToken cancellationToken)
    {
        var active = await _dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null &&
                (familyId.HasValue ? token.TokenFamilyId == familyId : token.TokenFamilyId == null))
            .ToListAsync(cancellationToken);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        foreach (var token in active) token.RevokedAtUtc = now;
        if (active.Count > 0) await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<AuthenticationResponseDto> IssueTokensAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var refresh = _tokenService.CreateRefreshToken();
        _dbContext.RefreshTokens.Add(new StoredRefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashRefreshToken(refresh.Token),
            TokenFamilyId = Guid.NewGuid(),
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            ExpiresAtUtc = refresh.ExpiresAtUtc
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await CreateResponseAsync(user, refresh);
    }

    private async Task<AuthenticationResponseDto> CreateResponseAsync(ApplicationUser user, (string Token, DateTime ExpiresAtUtc) refresh)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var access = _tokenService.CreateAccessToken(user.Id, user.Email ?? user.UserName ?? string.Empty, roles.ToArray());
        return new AuthenticationResponseDto
        {
            AccessToken = access.Token,
            AccessTokenExpiresAtUtc = access.ExpiresAtUtc,
            RefreshToken = refresh.Token,
            RefreshTokenExpiresAtUtc = refresh.ExpiresAtUtc,
            UserId = user.Id,
            Email = user.Email ?? string.Empty
        };
    }

    private async Task EnsureRoleExistsAsync(string roleName)
    {
        if (await _roleManager.RoleExistsAsync(roleName)) return;
        var result = await _roleManager.CreateAsync(new IdentityRole(roleName));
        if (!result.Succeeded && !await _roleManager.RoleExistsAsync(roleName))
            throw new RegistrationRejectedException();
    }
}
