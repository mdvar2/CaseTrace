using CaseTrace.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CaseTrace.Infrastructure.Data;

public class CaseTraceDbContext : DbContext
{
    public CaseTraceDbContext(DbContextOptions<CaseTraceDbContext> options)
        : base(options)
    {
    }

    public DbSet<Case> Cases => Set<Case>();
    public DbSet<Suspect> Suspects => Set<Suspect>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Evidence> Evidence => Set<Evidence>();
    public DbSet<EvidenceLinkEntity> EvidenceLinks => Set<EvidenceLinkEntity>();
    public DbSet<PlacementEntity> Placements => Set<PlacementEntity>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<CaseMember> CaseMembers => Set<CaseMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // =====================================================
        // USERS: one account per email (stored in lower case)
        // =====================================================
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("Users");
            entity.Property(u => u.Email).HasMaxLength(256);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.PasswordHash).HasMaxLength(512);
        });

        // =====================================================
        // CASE MEMBERS: who may see a case (roles belong to the case)
        // =====================================================
        modelBuilder.Entity<CaseMember>(entity =>
        {
            entity.ToTable("CaseMembers");
            entity.HasKey(m => new { m.CaseId, m.UserId });
            entity.Property(m => m.Role).HasMaxLength(32);
            entity.HasIndex(m => m.UserId);
            entity.HasOne<Case>().WithMany()
                .HasForeignKey(m => m.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<AppUser>().WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // =====================================================
        // CASES
        // =====================================================
        modelBuilder.Entity<Case>(entity =>
        {
            entity.ToTable("Cases");
            entity.Property(c => c.Title).HasMaxLength(200);
            entity.Property(c => c.Summary).HasMaxLength(4000);
        });

        // =====================================================
        // SUSPECTS
        // =====================================================
        modelBuilder.Entity<Suspect>(entity =>
        {
            entity.Property(s => s.Name).HasMaxLength(200);
            entity.Property(s => s.Description).HasMaxLength(2000);
            entity.HasOne<Case>().WithMany()
                .HasForeignKey(s => s.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // =====================================================
        // LOCATIONS: one name per case (decision 0002)
        // =====================================================
        modelBuilder.Entity<Location>(entity =>
        {
            entity.Property(l => l.Name).HasMaxLength(200);
            entity.HasIndex(l => new { l.CaseId, l.Name }).IsUnique();
            entity.HasOne<Case>().WithMany()
                .HasForeignKey(l => l.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // =====================================================
        // EVIDENCE (includes witness statements and observations)
        // =====================================================
        modelBuilder.Entity<Evidence>(entity =>
        {
            entity.ToTable("Evidence");
            entity.Property(e => e.Kind).HasConversion<string>().HasMaxLength(32);
            entity.Property(e => e.Label).HasMaxLength(200);
            entity.Property(e => e.Details).HasMaxLength(4000);
            entity.HasOne<Case>().WithMany()
                .HasForeignKey(e => e.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // =====================================================
        // EVIDENCE LINKS: one link per evidence and suspect
        // =====================================================
        modelBuilder.Entity<EvidenceLinkEntity>(entity =>
        {
            entity.ToTable("EvidenceLinks");
            entity.Property(l => l.Type).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(l => new { l.EvidenceId, l.SuspectId }).IsUnique();
            entity.HasOne<Evidence>().WithMany()
                .HasForeignKey(l => l.EvidenceId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Suspect>().WithMany()
                .HasForeignKey(l => l.SuspectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // =====================================================
        // PLACEMENTS: end must be after start (decision 0001)
        // =====================================================
        modelBuilder.Entity<PlacementEntity>(entity =>
        {
            entity.ToTable("Placements", table =>
                table.HasCheckConstraint(
                    "CK_Placements_EndUtc_After_StartUtc",
                    "\"EndUtc\" > \"StartUtc\""));
            entity.Property(p => p.Source).HasConversion<string>().HasMaxLength(32);
            entity.Property(p => p.Note).HasMaxLength(1000);
            // The same claim cannot be recorded twice (a double-click must not double a score).
            entity.HasIndex(p => new { p.SuspectId, p.LocationId, p.StartUtc, p.EndUtc, p.Source, p.EvidenceId })
                .IsUnique()
                .AreNullsDistinct(false);
            entity.HasOne<Case>().WithMany()
                .HasForeignKey(p => p.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Suspect>().WithMany()
                .HasForeignKey(p => p.SuspectId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Location>().WithMany()
                .HasForeignKey(p => p.LocationId)
                .OnDelete(DeleteBehavior.NoAction);
            entity.HasOne<Evidence>().WithMany()
                .HasForeignKey(p => p.EvidenceId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}