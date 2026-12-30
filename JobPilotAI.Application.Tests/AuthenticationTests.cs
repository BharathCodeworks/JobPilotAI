using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Net.Http.Json;
using JobPilotAI.Application.Configuration;
using JobPilotAI.Application.DTOs.Authentication;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Infrastructure.Identity;
using JobPilotAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace JobPilotAI.Application.Tests;

public sealed class AuthenticationTests
{
    private const string Password = "SecurePass123!";

    [Fact]
    public async Task RegisterAsync_CreatesUserAndReturnsTokens()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        var result = await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.Equal("user@example.com", result.Email);
        Assert.NotEqual(result.RefreshToken, await fixture.Db.RefreshTokens.Select(token => token.TokenHash).SingleAsync());
    }

    [Fact]
    public async Task RegisterAsync_RejectsDuplicateEmail()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        var request = new RegisterRequestDto { Email = "user@example.com", Password = Password };
        await fixture.Service.RegisterAsync(request);

        await Assert.ThrowsAsync<DuplicateEmailException>(() => fixture.Service.RegisterAsync(request));
    }

    [Fact]
    public async Task LoginAsync_ReturnsTokensForValidCredentials()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });

        var result = await fixture.Service.LoginAsync(new LoginRequestDto { Email = "user@example.com", Password = Password });

        Assert.Equal("user@example.com", result.Email);
        Assert.NotEmpty(result.AccessToken);
    }

    [Fact]
    public async Task LoginAsync_RejectsInvalidCredentials()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => fixture.Service.LoginAsync(
            new LoginRequestDto { Email = "user@example.com", Password = "WrongPassword123!" }));
    }

    [Fact]
    public void JwtToken_ValidatesIssuerAudienceSignatureAndExpiration()
    {
        var settings = TestJwtSettings();
        var tokenService = new JwtTokenService(Options.Create(settings), TimeProvider.System);
        var issued = tokenService.CreateAccessToken("user-1", "user@example.com");
        var handler = new JwtSecurityTokenHandler();
        handler.MapInboundClaims = false;
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = settings.Issuer,
            ValidateAudience = true,
            ValidAudience = settings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        var principal = handler.ValidateToken(issued.Token, parameters, out _);
        Assert.Equal("user-1", principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        var invalidIssuerParameters = parameters.Clone();
        invalidIssuerParameters.ValidIssuer = "wrong-issuer";
        Assert.Throws<SecurityTokenInvalidIssuerException>(() => handler.ValidateToken(issued.Token,
            invalidIssuerParameters, out _));
    }

    [Fact]
    public async Task RefreshAsync_RejectsExpiredRefreshToken()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        var registered = await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });
        fixture.TimeProvider.Advance(TimeSpan.FromDays(15));

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => fixture.Service.RefreshAsync(registered.RefreshToken));
    }

    [Fact]
    public async Task RefreshAsync_RevokesOldTokenAndIssuesReplacement()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        var registered = await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });
        var refreshed = await fixture.Service.RefreshAsync(registered.RefreshToken);

        Assert.NotEqual(registered.RefreshToken, refreshed.RefreshToken);
        await Assert.ThrowsAsync<InvalidCredentialsException>(() => fixture.Service.RefreshAsync(registered.RefreshToken));
        await Assert.ThrowsAsync<InvalidCredentialsException>(() => fixture.Service.RefreshAsync(refreshed.RefreshToken));
    }

    [Fact]
    public async Task RevokeAsync_PreventsRefreshTokenReuse()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        var registered = await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });
        await fixture.Service.RevokeAsync(registered.RefreshToken);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => fixture.Service.RefreshAsync(registered.RefreshToken));
    }

    [Fact]
    public async Task RefreshAsync_ReplayRevokesOnlyTheCompromisedFamily()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        var first = await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });
        var second = await fixture.Service.LoginAsync(new LoginRequestDto { Email = "user@example.com", Password = Password });
        var rotated = await fixture.Service.RefreshAsync(first.RefreshToken);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => fixture.Service.RefreshAsync(first.RefreshToken));
        await Assert.ThrowsAsync<InvalidCredentialsException>(() => fixture.Service.RefreshAsync(rotated.RefreshToken));
        Assert.NotEmpty((await fixture.Service.RefreshAsync(second.RefreshToken)).AccessToken);
    }

    [Fact]
    public async Task PasswordResetToken_IsSingleUseAndRevokesSessions()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        var registered = await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });
        await fixture.Service.ForgotPasswordAsync(new ForgotPasswordRequestDto { Email = "user@example.com" });
        var resetUrl = fixture.EmailSender.LastResetUrl;
        Assert.NotNull(resetUrl);
        var fragment = new Uri(resetUrl!).Fragment.TrimStart('#');
        var values = System.Web.HttpUtility.ParseQueryString(fragment);
        var email = values["email"]!;
        var token = values["token"]!;

        await fixture.Service.ResetPasswordAsync(new ResetPasswordRequestDto { Email = email, Token = token, NewPassword = "ChangedPass123!" });
        await Assert.ThrowsAsync<PasswordOperationRejectedException>(() => fixture.Service.ResetPasswordAsync(new ResetPasswordRequestDto { Email = email, Token = token, NewPassword = "ChangedAgain123!" }));
        await Assert.ThrowsAsync<InvalidCredentialsException>(() => fixture.Service.RefreshAsync(registered.RefreshToken));
        var login = await fixture.Service.LoginAsync(new LoginRequestDto { Email = email, Password = "ChangedPass123!" });
        Assert.NotEmpty(login.AccessToken);
    }

    [Fact]
    public async Task PasswordResetToken_Expires()
    {
        await using var fixture = await AuthFixture.CreateAsync(TimeSpan.FromMilliseconds(1));
        await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });
        var user = await fixture.UserManager.FindByEmailAsync("user@example.com");
        var token = await fixture.UserManager.GeneratePasswordResetTokenAsync(user!);
        await Task.Delay(20);
        await Assert.ThrowsAsync<PasswordOperationRejectedException>(() => fixture.Service.ResetPasswordAsync(new ResetPasswordRequestDto { Email = "user@example.com", Token = token, NewPassword = "ChangedPass123!" }));
    }

    [Fact]
    public async Task ForgotPassword_DeliveryFailureKeepsGenericFlowAndDoesNotThrow()
    {
        await using var fixture = await AuthFixture.CreateAsync();
        await fixture.Service.RegisterAsync(new RegisterRequestDto { Email = "user@example.com", Password = Password });
        fixture.EmailSender.ThrowOnSend = true;

        await fixture.Service.ForgotPasswordAsync(new ForgotPasswordRequestDto { Email = "user@example.com" });

        Assert.NotNull(fixture.EmailSender.LastResetUrl);
    }

    [Fact]
    public async Task CandidateEndpoint_RejectsUnauthenticatedRequest()
    {
        using var factory = new ConfiguredApiFactory();
        using var client = factory.CreateClient();
        var candidateResponse = await client.GetAsync("/api/candidate");
        var identityResponse = await client.GetAsync("/api/v1/auth/me");
        var changePasswordResponse = await client.PostAsJsonAsync("/api/v1/auth/change-password", new { currentPassword = Password, newPassword = Password });
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, candidateResponse.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, identityResponse.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, changePasswordResponse.StatusCode);
    }

    private static JwtSettings TestJwtSettings() => new()
    {
        Issuer = "JobPilotAI.Tests",
        Audience = "JobPilotAI.Tests.Client",
        SigningKey = "tests-only-signing-key-never-use-in-production-123456",
        AccessTokenMinutes = 15,
        RefreshTokenDays = 14
    };

    private sealed class ConfiguredApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Authentication:Jwt:Issuer"] = "JobPilotAI.Tests",
                    ["Authentication:Jwt:Audience"] = "JobPilotAI.Tests.Client",
                    ["Authentication:Jwt:SigningKey"] = "tests-only-signing-key-never-use-in-production-123456",
                    ["Authentication:Jwt:AccessTokenMinutes"] = "15",
                    ["Authentication:Jwt:RefreshTokenDays"] = "14"
                }));
        }
    }

    private sealed class AuthFixture : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly AsyncServiceScope _scope;
        public JobPilotDbContext Db { get; }
        public AuthenticationService Service { get; }
        public TestTimeProvider TimeProvider { get; }
        public TestEmailSender EmailSender { get; }
        public UserManager<ApplicationUser> UserManager => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        private AuthFixture(ServiceProvider provider, AsyncServiceScope scope, JobPilotDbContext db, AuthenticationService service, TestTimeProvider timeProvider, TestEmailSender emailSender)
        {
            _provider = provider;
            _scope = scope;
            Db = db;
            Service = service;
            TimeProvider = timeProvider;
            EmailSender = emailSender;
        }

        public static async Task<AuthFixture> CreateAsync(TimeSpan? resetTokenLifetime = null)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            var keyDirectory = Path.Combine(Path.GetTempPath(), "JobPilotAI-Test-DataProtection", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(keyDirectory);
            services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyDirectory)).SetApplicationName("JobPilotAI.Tests");
            services.AddDbContext<JobPilotDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            }).AddRoles<IdentityRole>().AddEntityFrameworkStores<JobPilotDbContext>().AddDefaultTokenProviders();
            services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = resetTokenLifetime ?? TimeSpan.FromMinutes(30));

            var timeProvider = new TestTimeProvider();
            services.AddSingleton<TimeProvider>(timeProvider);
            services.AddSingleton<ITokenService, TestTokenService>();
            services.AddSingleton<TestEmailSender>();
            services.AddSingleton<IEmailSender>(provider => provider.GetRequiredService<TestEmailSender>());
            var provider = services.BuildServiceProvider();
            var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<JobPilotDbContext>();
            await db.Database.EnsureCreatedAsync();
            var service = new AuthenticationService(
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(), db,
                scope.ServiceProvider.GetRequiredService<ITokenService>(), timeProvider,
                scope.ServiceProvider.GetRequiredService<IEmailSender>(),
                Options.Create(new JwtSettings { Issuer = "test", Audience = "test", SigningKey = new string('x', 32), PasswordResetUrl = "https://app.example/reset" }),
                scope.ServiceProvider.GetRequiredService<ILogger<AuthenticationService>>());
            // Keep the fixture scope alive with the context for its lifetime.
            return new AuthFixture(provider, scope, db, service, timeProvider, provider.GetRequiredService<TestEmailSender>());
        }

        public async ValueTask DisposeAsync()
        {
            await _scope.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    private sealed class TestTokenService : ITokenService
    {
        public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(string userId, string email, IReadOnlyCollection<string>? roles = null) => ("test-access-token", DateTime.UtcNow.AddMinutes(15));
        public (string Token, DateTime ExpiresAtUtc) CreateRefreshToken() => (Guid.NewGuid().ToString("N"), DateTime.UtcNow.AddDays(14));
        public string HashRefreshToken(string refreshToken) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }

    private sealed class TestEmailSender : IEmailSender
    {
        public bool IsConfigured => true;
        public string? LastResetUrl { get; private set; }
        public bool ThrowOnSend { get; set; }
        public Task SendPasswordResetAsync(string email, string resetUrl, CancellationToken cancellationToken = default)
        {
            LastResetUrl = resetUrl;
            return ThrowOnSend ? Task.FromException(new InvalidOperationException("Simulated email failure.")) : Task.CompletedTask;
        }
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan value) => _now += value;
    }
}
