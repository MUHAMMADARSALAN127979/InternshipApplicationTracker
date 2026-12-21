namespace InternshipTracker.Business.Abstractions;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}