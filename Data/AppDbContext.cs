using Microsoft.EntityFrameworkCore;
using MSDCAR_SCIM_Prototype.Entities;

namespace MSDCAR_SCIM_Prototype.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<ExternalGroup> ExternalGroups => Set<ExternalGroup>();
    public DbSet<ExternalUser> ExternalUsers => Set<ExternalUser>();
    public DbSet<ScimToken> ScimTokens => Set<ScimToken>();
    public DbSet<ScimAuditLog> ScimAuditLogs => Set<ScimAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Vendor>().HasKey(x => x.VendorId);

        modelBuilder.Entity<ExternalGroup>().HasKey(x => x.Id);
        modelBuilder.Entity<ExternalGroup>()
            .HasIndex(x => x.ExternalGroupId)
            .IsUnique();

        modelBuilder.Entity<ExternalUser>().HasKey(x => x.Id);
        modelBuilder.Entity<ExternalUser>()
            .HasIndex(x => x.ExternalUserId)
            .IsUnique();

        modelBuilder.Entity<ExternalUser>()
            .HasIndex(x => x.Email)
            .IsUnique();

        modelBuilder.Entity<ScimToken>().HasKey(x => x.Id);
        modelBuilder.Entity<ScimAuditLog>().HasKey(x => x.Id);
    }
}