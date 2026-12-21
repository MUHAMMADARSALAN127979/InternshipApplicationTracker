
using InternshipTracker.Domain.Common;

namespace InternshipTracker.Domain.Entities;

public class Employer : BaseEntity
{
    public int UserId { get; set; }

    public int CompanyId { get; set; }

    public string JobTitle { get; set; } = string.Empty;

    public User User { get; set; } = null!;

    public Company Company { get; set; } = null!;
}
