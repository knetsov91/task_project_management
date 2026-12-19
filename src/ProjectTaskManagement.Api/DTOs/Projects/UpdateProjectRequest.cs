using System.ComponentModel.DataAnnotations;
using ProjectTaskManagement.Core.Entities;

namespace ProjectTaskManagement.Api.DTOs.Projects;

public class UpdateProjectRequest
{
    [Required]
    [MaxLength(Project.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(Project.MaxDescriptionLength)]
    public string? Description { get; set; }
}
