namespace ProjectTaskManagement.Api.DTOs.Users;

public class LoginResponse
{
    public required string AccessToken { get; init; }
    public required string TokenType { get; init; }
    public required int ExpiresIn { get; init; }
}
