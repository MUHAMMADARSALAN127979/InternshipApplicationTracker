
using InternshipTracker.Domain.Common;

namespace InternshipTracker.Domain.Entities;

public class Interview : BaseEntity
{
    public int ApplicationId { get; set; }

    public DateTime ScheduledAt { get; set; }

    public string Location { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public Application Application { get; set; } = null!;
}
