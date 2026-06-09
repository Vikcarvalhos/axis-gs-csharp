using Microsoft.EntityFrameworkCore;
using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Technology> Technologies => Set<Technology>();

    public DbSet<ImpactCategory> ImpactCategories => Set<ImpactCategory>();

    public DbSet<ImpactRelation> ImpactRelations => Set<ImpactRelation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users", t =>
                t.HasCheckConstraint(
                    "CK_Users_Role",
                    "`Role` IN ('Administrator', 'Researcher')"));

            entity.HasKey(u => u.Id);

            entity.Property(u => u.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(u => u.PasswordHash)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(u => u.Role)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasIndex(u => u.Email)
                .IsUnique()
                .HasDatabaseName("UQ_Users_Email");
        });

        modelBuilder.Entity<ImpactCategory>(entity =>
        {
            entity.ToTable("ImpactCategories");

            entity.HasKey(c => c.Id);

            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(c => c.Description)
                .HasMaxLength(1000);
        });

        modelBuilder.Entity<Technology>(entity =>
        {
            entity.ToTable("Technologies", t =>
                t.HasCheckConstraint(
                    "CK_Technologies_CreationYear",
                    "`CreationYear` BETWEEN 1900 AND 2026"));

            entity.HasKey(t => t.Id);

            entity.Property(t => t.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(t => t.Description)
                .HasMaxLength(1000);

            entity.Property(t => t.SpaceMission)
                .HasMaxLength(200);

            entity.Property(t => t.CategoryId)
                .IsRequired();

            entity.HasOne(t => t.Category)
                .WithMany(c => c.Technologies)
                .HasForeignKey(t => t.CategoryId)
                .HasConstraintName("FK_Technologies_ImpactCategories_CategoryId")
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(t => t.CategoryId)
                .HasDatabaseName("IX_Technologies_CategoryId");
        });

        modelBuilder.Entity<ImpactRelation>(entity =>
        {
            entity.ToTable("ImpactRelations", t =>
                t.HasCheckConstraint(
                    "CK_ImpactRelations_ImpactLevel",
                    "`ImpactLevel` IN ('Low', 'Medium', 'High')"));

            entity.HasKey(r => r.Id);

            entity.Property(r => r.TechnologyId)
                .IsRequired();

            entity.Property(r => r.CategoryId)
                .IsRequired();

            entity.Property(r => r.ImpactLevel)
                .IsRequired()
                .HasMaxLength(10);

            entity.HasOne(r => r.Technology)
                .WithMany(t => t.ImpactRelations)
                .HasForeignKey(r => r.TechnologyId)
                .HasConstraintName("FK_ImpactRelations_Technologies_TechnologyId")
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Category)
                .WithMany(c => c.ImpactRelations)
                .HasForeignKey(r => r.CategoryId)
                .HasConstraintName("FK_ImpactRelations_ImpactCategories_CategoryId")
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.TechnologyId)
                .HasDatabaseName("IX_ImpactRelations_TechnologyId");

            entity.HasIndex(r => r.CategoryId)
                .HasDatabaseName("IX_ImpactRelations_CategoryId");
        });
    }
}
