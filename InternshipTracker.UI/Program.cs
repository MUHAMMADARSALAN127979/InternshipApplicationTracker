
using InternshipTracker.Business.Abstractions;
using InternshipTracker.Business.Services;
using InternshipTracker.Data.Context;
using InternshipTracker.Data.Repositories;
using InternshipTracker.Data.Seed;
using InternshipTracker.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InternshipTracker.UI;

internal static class Program
{
    [STAThread]
    static async Task Main()
    {
        ApplicationConfiguration.Initialize();

        // Load environment variables from the project .env file.
        LoadEnvironmentVariablesFromDotEnv();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        var services = new ServiceCollection();

        // =============================================================
        // Business services
        // =============================================================

        services.AddScoped<ApplicationStatusService>();
        services.AddScoped<ApplicationValidationService>();
        services.AddScoped<EmployerAuthorizationService>();
        services.AddScoped<SelectionCapacityService>();
        services.AddScoped<ApplicationSubmissionService>();
        services.AddScoped<ApplicationReviewService>();
        services.AddScoped<PlacementOfficerApplicationService>();
        services.AddScoped<InterviewService>();
        services.AddScoped<RegistrationService>();

        // =============================================================
        // Employer services
        // =============================================================

        services.AddScoped<CompanyProfileService>();
        services.AddScoped<EmployerInternshipService>();
        services.AddScoped<EmployerApplicationService>();

        // =============================================================
        // Student services
        // =============================================================

        services.AddScoped<StudentInternshipService>();
        services.AddScoped<StudentApplicationService>();
        services.AddScoped<StudentProfileService>();

        // =============================================================
        // Repositories
        // =============================================================

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IApplicationRepository, ApplicationRepository>();
        services.AddScoped<IInterviewRepository, InterviewRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IInternshipRepository, InternshipRepository>();

        // =============================================================
        // Authentication
        // =============================================================

        services.AddScoped<AuthenticationService>();

        // =============================================================
        // Shared services
        // =============================================================

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddSingleton<
            INotificationPublisher,
            TcpNotificationPublisher>();

        // =============================================================
        // Database
        // =============================================================

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection")));

        // =============================================================
        // Main form
        // =============================================================

        services.AddTransient<Form1>();

        using var serviceProvider = services.BuildServiceProvider();

        using var scope = serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        // Create database tables and seed initial accounts.
        await DatabaseSeeder.SeedAsync(dbContext);

        var form = scope.ServiceProvider
            .GetRequiredService<Form1>();

        Application.Run(form);
    }

    // =============================================================
    // Load .env file
    // =============================================================

    private static void LoadEnvironmentVariablesFromDotEnv()
    {
        DirectoryInfo? directory = new DirectoryInfo(
            AppContext.BaseDirectory);

        string? envFilePath = null;

        // Search the application directory and its parent directories.
        while (directory != null)
        {
            string candidate = Path.Combine(
                directory.FullName,
                ".env");

            if (File.Exists(candidate))
            {
                envFilePath = candidate;
                break;
            }

            directory = directory.Parent;
        }

        if (envFilePath == null)
        {
            Console.WriteLine(
                "No .env file found. Checking existing system environment variables.");

            return;
        }

        foreach (string line in File.ReadAllLines(envFilePath))
        {
            string trimmedLine = line.Trim();

            // Ignore blank lines and comments.
            if (string.IsNullOrWhiteSpace(trimmedLine) ||
                trimmedLine.StartsWith("#"))
            {
                continue;
            }

            // Support optional export syntax.
            if (trimmedLine.StartsWith("export "))
            {
                trimmedLine = trimmedLine.Substring(7).Trim();
            }

            int separatorIndex = trimmedLine.IndexOf('=');

            if (separatorIndex <= 0)
            {
                continue;
            }

            string key = trimmedLine
                .Substring(0, separatorIndex)
                .Trim();

            string value = trimmedLine
                .Substring(separatorIndex + 1)
                .Trim();

            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            // Remove matching surrounding quotes.
            if (value.Length >= 2 &&
                ((value.StartsWith("\"") && value.EndsWith("\"")) ||
                 (value.StartsWith("'") && value.EndsWith("'"))))
            {
                value = value.Substring(1, value.Length - 2);
            }

            // Preserve environment variables already set by Windows.
            string? existingValue =
                Environment.GetEnvironmentVariable(key);

            if (string.IsNullOrWhiteSpace(existingValue))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }

        Console.WriteLine(
            "Environment variables loaded from .env file.");
    }
}
