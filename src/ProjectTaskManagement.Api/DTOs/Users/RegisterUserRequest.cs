using System.ComponentModel.DataAnnotations;

namespace ProjectTaskManagement.Api.DTOs.Users;

public class RegisterUserRequest : CreateUserRequest
{
    [Required]
    [StringLength(128, MinimumLength = 15)]
    public string Password { get; set; } = string.Empty;
}
