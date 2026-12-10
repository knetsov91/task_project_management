using Microsoft.AspNetCore.Identity;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.Api.Security;

public class UserPasswordHasher(IPasswordHasher<User> passwordHasher) : IUserPasswordHasher
{
    public string Hash(User user, string password)
    {
        return passwordHasher.HashPassword(user, password);
    }
}
