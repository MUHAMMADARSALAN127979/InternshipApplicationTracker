
using InternshipTracker.Domain.Common;

namespace InternshipTracker.Domain.Entities;

public class Company : BaseEntity
{
    public string CompanyName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string ContactEmail { get; set; } = string.Empty;

    public bool IsApproved { get; set; }

    public ICollection<Employer> Employers { get; set; } = new List<Employer>();

    public ICollection<Internship> Internships { get; set; } = new List<Internship>();
}
