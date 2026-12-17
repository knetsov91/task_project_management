namespace ProjectTaskManagement.Core.Exceptions;

public class ProjectEditForbiddenException() : Exception("Only the project owner can edit this project.")
{
}
