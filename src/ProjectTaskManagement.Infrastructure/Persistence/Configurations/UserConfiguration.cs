using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Enums;

namespace ProjectTaskManagement.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public const string EmailIndexName = "IX_Users_Email";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table => table.HasCheckConstraint(
            "CK_Users_Role", "[Role] IN (N'Member', N'Admin')"));
        builder.HasKey(user => user.Id);

        builder.Property(user => user.Id).ValueGeneratedNever();

        builder.Property(user => user.Name)
            .HasMaxLength(User.MaxNameLength)
            .IsRequired();

        builder.Property(user => user.Email)
            .HasMaxLength(User.MaxEmailLength)
            .UseCollation("Latin1_General_100_CI_AS")
            .IsRequired();

        builder.Property(user => user.Role)
            .HasConversion<string>()
            .HasMaxLength(16)
            .HasDefaultValue(UserRole.Member);

        builder.Property(user => user.PasswordHash)
            .HasMaxLength(512);

        builder.Property(user => user.CreatedAt)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.HasIndex(user => user.Email)
            .HasDatabaseName(EmailIndexName)
            .IsUnique();
    }
}
