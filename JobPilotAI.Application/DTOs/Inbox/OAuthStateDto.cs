namespace JobPilotAI.Application.DTOs.Inbox;

public sealed record GmailOAuthStateDto(string StateHash, string UserId, string CodeVerifier, DateTime ExpiresAtUtc);
