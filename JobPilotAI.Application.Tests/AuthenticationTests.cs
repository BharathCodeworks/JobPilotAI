using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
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
        Assert.NotEmpty((await fixture.Service.RefreshAsync(refreshed.RefreshToken)).AccessToken);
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
    public async Task CandidateEndpoint_RejectsUnauthenticatedRequest()
    {
        using var factory = new ConfiguredApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/candidate");

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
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

        private AuthFixture(ServiceProvider provider, AsyncServiceScope scope, JobPilotDbContext db, AuthenticationService service, TestTimeProvider timeProvider)
        {
            _provider = provider;
            _scope = scope;
            Db = db;
            Service = service;
            TimeProvider = timeProvider;
        }

        public static async Task<AuthFixture> CreateAsync()
        {
            var services = new ServiceCollection();
            services.AddLogging();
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
            }).AddEntityFrameworkStores<JobPilotDbContext>();

            var timeProvider = new TestTimeProvider();
            services.AddSingleton<TimeProvider>(timeProvider);
            services.AddSingleton<ITokenService, TestTokenService>();
            var provider = services.BuildServiceProvider();
            var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<JobPilotDbContext>();
            await db.Database.EnsureCreatedAsync();
            var service = new AuthenticationService(
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                db, scope.ServiceProvider.GetRequiredService<ITokenService>(), timeProvider);
            // Keep the fixture scope alive with the context for its lifetime.
            return new AuthFixture(provider, scope, db, service, timeProvider);
        }

        public async ValueTask DisposeAsync()
        {
            await _scope.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    private sealed class TestTokenService : ITokenService
    {
        public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(string userId, string email) => ("test-access-token", DateTime.UtcNow.AddMinutes(15));
        public (string Token, DateTime ExpiresAtUtc) CreateRefreshToken() => (Guid.NewGuid().ToString("N"), DateTime.UtcNow.AddDays(14));
        public string HashRefreshToken(string refreshToken) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan value) => _now += value;
    }
}
