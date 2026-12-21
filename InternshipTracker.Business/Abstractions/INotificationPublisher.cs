
namespace InternshipTracker.Business.Abstractions;

public interface INotificationPublisher
{
    Task PublishAsync(string message);
}
