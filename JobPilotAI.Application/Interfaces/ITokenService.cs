namespace JobPilotAI.Application.Interfaces;

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateAccessToken(string userId, string email, IReadOnlyCollection<string>? roles = null);
    (string Token, DateTime ExpiresAtUtc) CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
}
