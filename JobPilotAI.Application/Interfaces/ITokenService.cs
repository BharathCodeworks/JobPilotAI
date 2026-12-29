namespace JobPilotAI.Application.Interfaces;

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateAccessToken(string userId, string email);
    (string Token, DateTime ExpiresAtUtc) CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
}
