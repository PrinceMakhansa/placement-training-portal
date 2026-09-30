using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Domain.Entities;

namespace PlacementPortal.Api.Data;

public class PlacementPortalDbContext(DbContextOptions<PlacementPortalDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("user");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id");
            entity.Property(user => user.Nickname).HasColumnName("nickname").HasMaxLength(32).IsRequired();
            entity.HasIndex(user => user.Nickname).IsUnique().HasDatabaseName("ix_user_nickname");
            entity.Property(user => user.SessionToken).HasColumnName("session_token").IsRequired();
            entity.HasIndex(user => user.SessionToken).IsUnique().HasDatabaseName("ix_user_session_token");
            entity.Property(user => user.CurrentStreak).HasColumnName("current_streak").IsRequired().HasDefaultValue(0);
            entity.Property(user => user.LastStreakDate).HasColumnName("last_streak_date");
            entity.Property(user => user.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<AdminUser>(entity =>
        {
            entity.ToTable("admin_user");
            entity.HasKey(admin => admin.Id);
            entity.Property(admin => admin.Id).HasColumnName("id");
            entity.Property(admin => admin.Username).HasColumnName("username").HasMaxLength(50).IsRequired();
            entity.HasIndex(admin => admin.Username).IsUnique().HasDatabaseName("ix_admin_user_username");
            entity.Property(admin => admin.PasswordHash).HasColumnName("password_hash").HasMaxLength(100).IsRequired();
            entity.Property(admin => admin.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");
        });
    }
}
