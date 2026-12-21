
using InternshipTracker.Domain.Common;

namespace InternshipTracker.Domain.Entities;

public class Student : BaseEntity
{
    public int UserId { get; set; }

    public string StudentNumber { get; set; } = string.Empty;

    public string DegreeProgram { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public string? CVFilePath { get; set; }

    public User User { get; set; } = null!;
}
