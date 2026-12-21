
using InternshipTracker.Domain.Common;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.Domain.Entities;

public class StatusHistory : BaseEntity
{
    public int ApplicationId { get; set; }

    public ApplicationStatus PreviousStatus { get; set; }

    public ApplicationStatus NewStatus { get; set; }

    public string? Remarks { get; set; }

    public int ChangedByUserId { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public Application Application { get; set; } = null!;
}
