using Microsoft.AspNetCore.Identity;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.Api.Security;

public class UserPasswordHasher(IPasswordHasher<User> passwordHasher) : IUserPasswordHasher
{
    private static readonly User DummyUser = new() { Name = string.Empty, Email = string.Empty };
    private readonly Lazy<string> _dummyHash = new(() =>
        passwordHasher.HashPassword(DummyUser, Guid.NewGuid().ToString("N")));

    public string Hash(User user, string password)
    {
        return passwordHasher.HashPassword(user, password);
    }

    public bool Verify(User? user, string password)
    {
        var hash = user?.PasswordHash;
        var result = passwordHasher.VerifyHashedPassword(user ?? DummyUser, hash ?? _dummyHash.Value, password);
        return hash is not null && result != PasswordVerificationResult.Failed;
    }
}
