namespace ProjectManagement.Domain.Services
{
    public interface IAuthService
    {
        Task<string?> AuthenticateAsync(string username, string password);
        string GenerateToken(string userId, string username);
        bool VerifyPassword(string password, string hash);
        string HashPassword(string password);
    }
}
