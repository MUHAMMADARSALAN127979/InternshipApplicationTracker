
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
    public DbSet<ApplicationSnapshot> ApplicationSnapshots
        => Set<ApplicationSnapshot>();
    public DbSet<Interview> Interviews => Set<Interview>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // One user has one student profile.
        modelBuilder.Entity<Student>()
            .HasOne(s => s.User)
            .WithOne(u => u.StudentProfile)
            .HasForeignKey<Student>(s => s.UserId);

        // One user has one employer profile.
        modelBuilder.Entity<Employer>()
            .HasOne(e => e.User)
            .WithOne(u => u.EmployerProfile)
            .HasForeignKey<Employer>(e => e.UserId);

        // One company can have multiple employers.
        modelBuilder.Entity<Employer>()
            .HasOne(e => e.Company)
            .WithMany(c => c.Employers)
            .HasForeignKey(e => e.CompanyId);

        // One company can publish multiple internships.
        modelBuilder.Entity<Internship>()
            .HasOne(i => i.Company)
            .WithMany(c => c.Internships)
            .HasForeignKey(i => i.CompanyId);

        // One student can submit multiple applications.
        modelBuilder.Entity<Application>()
            .HasOne(a => a.Student)
            .WithMany()
            .HasForeignKey(a => a.StudentId);

        // One internship can receive multiple applications.
        modelBuilder.Entity<Application>()
            .HasOne(a => a.Internship)
            .WithMany(i => i.Applications)
            .HasForeignKey(a => a.InternshipId);

        // Prevent duplicate applications.
        modelBuilder.Entity<Application>()
            .HasIndex(a => new { a.StudentId, a.InternshipId })
            .IsUnique();

        // Application status history.
        modelBuilder.Entity<StatusHistory>()
            .HasOne(h => h.Application)
            .WithMany()
            .HasForeignKey(h => h.ApplicationId);

        // BR-6: One immutable snapshot per application.
        modelBuilder.Entity<ApplicationSnapshot>(entity =>
        {
            entity.HasOne(s => s.Application)
                .WithOne()
                .HasForeignKey<ApplicationSnapshot>(
                    s => s.ApplicationId);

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

        // One application can have multiple interviews.
        modelBuilder.Entity<Interview>()
            .HasOne(i => i.Application)
            .WithMany()
            .HasForeignKey(i => i.ApplicationId);
    }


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
        ValidateSnapshotImmutability();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        ValidateSnapshotImmutability();

        return base.SaveChangesAsync(cancellationToken);
    }

}
