
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.Data.Context;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Employer> Employers => Set<Employer>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Internship> Internships => Set<Internship>();
    public DbSet<Application> Applications => Set<Application>();
    public DbSet<StatusHistory> StatusHistories => Set<StatusHistory>();
    public DbSet<ApplicationSnapshot> ApplicationSnapshots => Set<ApplicationSnapshot>();
    public DbSet<Interview> Interviews => Set<Interview>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // =========================================
        // USER
        // =========================================

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // =========================================
        // STUDENT
        // =========================================

        modelBuilder.Entity<Student>()
            .HasOne(s => s.User)
            .WithOne(u => u.StudentProfile)
            .HasForeignKey<Student>(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Student>()
            .HasIndex(s => s.StudentNumber)
            .IsUnique();

        // =========================================
        // EMPLOYER
        // =========================================

        modelBuilder.Entity<Employer>()
            .HasOne(e => e.User)
            .WithOne(u => u.EmployerProfile)
            .HasForeignKey<Employer>(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // =========================================
        // COMPANY
        // =========================================

        modelBuilder.Entity<Employer>()
            .HasOne(e => e.Company)
            .WithMany(c => c.Employers)
            .HasForeignKey(e => e.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        // =========================================
        // INTERNSHIP
        // =========================================

        modelBuilder.Entity<Internship>()
            .HasOne(i => i.Company)
            .WithMany(c => c.Internships)
            .HasForeignKey(i => i.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Internship>()
            .ToTable(table =>
                table.HasCheckConstraint(
                    "CK_Internships_AvailablePositions_NonNegative",
                    "[AvailablePositions] >= 0"));

        // =========================================
        // APPLICATION
        // =========================================

        modelBuilder.Entity<Application>()
            .HasOne(a => a.Student)
            .WithMany()
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Application>()
            .HasOne(a => a.Internship)
            .WithMany(i => i.Applications)
            .HasForeignKey(a => a.InternshipId)
            .OnDelete(DeleteBehavior.Restrict);

        // Prevent duplicate applications.
        modelBuilder.Entity<Application>()
            .HasIndex(a => new { a.StudentId, a.InternshipId })
            .IsUnique();

        // =========================================
        // STATUS HISTORY
        // =========================================

        modelBuilder.Entity<StatusHistory>()
            .HasOne(h => h.Application)
            .WithMany()
            .HasForeignKey(h => h.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Connect the user who changed the application status.
        modelBuilder.Entity<StatusHistory>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(h => h.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // =========================================
        // APPLICATION SNAPSHOT
        // =========================================

        modelBuilder.Entity<ApplicationSnapshot>(entity =>
        {
            entity.HasOne(s => s.Application)
                .WithOne()
                .HasForeignKey<ApplicationSnapshot>(
                    s => s.ApplicationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(s => s.StudentName)
                .IsRequired();

            entity.Property(s => s.StudentNumber)
                .IsRequired();

            entity.Property(s => s.DegreeProgram)
                .IsRequired();

            entity.Property(s => s.CVFilePath)
                .IsRequired();

            entity.Property(s => s.CVFileHash)
                .IsRequired()
                .HasMaxLength(64);

            entity.HasIndex(s => s.ApplicationId)
                .IsUnique();
        });

        // =========================================
        // INTERVIEW
        // =========================================

        modelBuilder.Entity<Interview>()
            .HasOne(i => i.Application)
            .WithMany()
            .HasForeignKey(i => i.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    // =============================================
    // SNAPSHOT IMMUTABILITY
    // =============================================

    private void ValidateSnapshotImmutability()
    {
        var changedSnapshots = ChangeTracker
            .Entries<ApplicationSnapshot>()
            .Where(entry =>
                entry.State == EntityState.Modified ||
                entry.State == EntityState.Deleted);

        if (changedSnapshots.Any())
        {
            throw new InvalidOperationException(
                "Application snapshots cannot be modified or deleted.");
        }
    }

    public override int SaveChanges()
    {
        return SaveChanges(true);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ValidateSnapshotImmutability();

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return SaveChangesAsync(true, cancellationToken);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ValidateSnapshotImmutability();

        return base.SaveChangesAsync(
            acceptAllChangesOnSuccess,
            cancellationToken);
    }
}
