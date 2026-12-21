
using InternshipTracker.Domain.Common;

namespace InternshipTracker.Domain.Entities;

public class ApplicationSnapshot : BaseEntity
{
    public int ApplicationId { get; set; }

    public string StudentName { get; set; } = string.Empty;

    public string StudentNumber { get; set; } = string.Empty;

    public string DegreeProgram { get; set; } = string.Empty;

    public string CVFilePath { get; set; } = string.Empty;

    public string CVFileHash { get; set; } = string.Empty;

    public Application Application { get; set; } = null!;
}
