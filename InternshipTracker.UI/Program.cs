
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Business.Services;
using InternshipTracker.Data.Context;
using InternshipTracker.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InternshipTracker.UI;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        var services = new ServiceCollection();

        services.AddScoped<ApplicationStatusService>();
        services.AddScoped<ApplicationValidationService>();
        services.AddScoped<EmployerAuthorizationService>();
        services.AddScoped<SelectionCapacityService>();
        services.AddScoped<ApplicationSubmissionService>();
        services.AddScoped<ApplicationReviewService>();

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<INotificationPublisher, TcpNotificationPublisher>();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection")));

        services.AddTransient<Form1>();

        using var serviceProvider = services.BuildServiceProvider();

        Application.Run(serviceProvider.GetRequiredService<Form1>());
    }
}
