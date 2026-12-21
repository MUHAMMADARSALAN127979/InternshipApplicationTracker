
using InternshipTracker.Domain.Common;
using static System.Net.Mime.MediaTypeNames;

namespace InternshipTracker.Domain.Entities;

public class Internship : BaseEntity
{
    public int CompanyId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string RequiredSkills { get; set; } = string.Empty;

    public int AvailablePositions { get; set; }

    public DateTime ClosingDate { get; set; }

    public bool IsApproved { get; set; }

    public bool IsActive { get; set; } = true;

    public Company Company { get; set; } = null!;

    public ICollection<Application> Applications { get; set; }
        = new List<Application>();
}
