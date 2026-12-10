using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Exceptions;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.Core.Services;

public class UserService(IUserRepository users, TimeProvider timeProvider, IUserPasswordHasher passwordHasher)
{
    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return users.GetAllAsync(cancellationToken);
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return users.GetByIdAsync(id, cancellationToken);
    }

    public async Task<User?> AuthenticateAsync(
        string email, string password, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var user = await users.GetByEmailAsync(email.Trim(), cancellationToken);
        return passwordHasher.Verify(user, password) ? user : null;
    }

    public async Task<User?> UpdateAsync(
        Guid id, string? name, string? email, CancellationToken cancellationToken = default)
    {
        if (name is null && email is null)
        {
            throw new ArgumentException("At least one field must be provided.");
        }

        if (name is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        }

        if (email is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(email);
        }

        var user = await users.GetByIdAsync(id, cancellationToken);

        if (user is null)
        {
            return null;
        }

        if (name is not null)
        {
            user.Name = name.Trim();
        }

        if (email is not null)
        {
            var trimmedEmail = email.Trim();

            if (trimmedEmail != user.Email
                && await users.EmailExistsAsync(trimmedEmail, id, cancellationToken))
            {
                throw new DuplicateEmailException();
            }

            user.Email = trimmedEmail;
        }

        await users.UpdateAsync(user, cancellationToken);

        return user;
    }

    public Task<User> CreateAsync(
        string name, string email, CancellationToken cancellationToken = default)
    {
        return CreateUserAsync(name, email, null, cancellationToken);
    }

    public Task<User> RegisterAsync(
        string name, string email, string password, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        return CreateUserAsync(name, email, password, cancellationToken);
    }

    private async Task<User> CreateUserAsync(
        string name, string email, string? password, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        var trimmedEmail = email.Trim();

        if (await users.EmailExistsAsync(trimmedEmail, null, cancellationToken))
        {
            throw new DuplicateEmailException();
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Email = trimmedEmail,
            CreatedAt = timeProvider.GetUtcNow()
        };

        if (password is not null)
        {
            user.PasswordHash = passwordHasher.Hash(user, password);
        }

        await users.AddAsync(user, cancellationToken);

        return user;
    }
}
