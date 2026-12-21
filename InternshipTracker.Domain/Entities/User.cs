
using InternshipTracker.Domain.Common;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Domain.Entities;

public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string PasswordSalt { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public bool IsActive { get; set; } = true;

    public Student? StudentProfile { get; set; }

    public Employer? EmployerProfile { get; set; }
}
