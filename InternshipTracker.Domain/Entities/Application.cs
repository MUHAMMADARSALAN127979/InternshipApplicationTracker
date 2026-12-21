
using InternshipTracker.Domain.Common;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Domain.Entities;

public class Application : BaseEntity
{
    public int StudentId { get; set; }

    public int InternshipId { get; set; }

    public ApplicationStatus Status { get; set; }
        = ApplicationStatus.Submitted;

    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;

    public string? CoverLetter { get; set; }

    public Student Student { get; set; } = null!;

    public Internship Internship { get; set; } = null!;
}
