using JobPilotAI.Application.DTOs.Authentication;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JobPilotAI.Infrastructure.Identity;

public sealed class AuthenticationService : IAuthenticationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JobPilotDbContext _dbContext;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _timeProvider;

    public AuthenticationService(UserManager<ApplicationUser> userManager, JobPilotDbContext dbContext,
        ITokenService tokenService, TimeProvider timeProvider)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _tokenService = tokenService;
        _timeProvider = timeProvider;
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
        if (stored is null || stored.RevokedAtUtc is not null || stored.ExpiresAtUtc <= now)
            throw new InvalidCredentialsException();

        var user = await _userManager.FindByIdAsync(stored.UserId);
        if (user is null)
            throw new InvalidCredentialsException();

        var replacement = _tokenService.CreateRefreshToken();
        var replacementHash = _tokenService.HashRefreshToken(replacement.Token);
        stored.RevokedAtUtc = now;
        stored.ReplacedByTokenHash = replacementHash;
        _dbContext.RefreshTokens.Add(new StoredRefreshToken
        {
            UserId = user.Id,
            TokenHash = replacementHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = replacement.ExpiresAtUtc
        });
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidCredentialsException();
        }

        return CreateResponse(user, replacement);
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

    private async Task<AuthenticationResponseDto> IssueTokensAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var refresh = _tokenService.CreateRefreshToken();
        _dbContext.RefreshTokens.Add(new StoredRefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashRefreshToken(refresh.Token),
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            ExpiresAtUtc = refresh.ExpiresAtUtc
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
        return CreateResponse(user, refresh);
    }

    private AuthenticationResponseDto CreateResponse(ApplicationUser user, (string Token, DateTime ExpiresAtUtc) refresh)
    {
        var access = _tokenService.CreateAccessToken(user.Id, user.Email ?? user.UserName ?? string.Empty);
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
}
