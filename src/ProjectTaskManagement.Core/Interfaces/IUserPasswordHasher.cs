using ProjectTaskManagement.Core.Entities;

namespace ProjectTaskManagement.Core.Interfaces;

public interface IUserPasswordHasher
{
    string Hash(User user, string password);

    bool Verify(User? user, string password);
}
