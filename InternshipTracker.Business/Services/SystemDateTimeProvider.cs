using InternshipTracker.Business.Abstractions;

namespace InternshipTracker.Business.Services;

public class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}