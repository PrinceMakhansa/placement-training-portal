using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Data;

public class PlacementPortalDbContext(DbContextOptions<PlacementPortalDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Question> Questions => Set<Question>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("user");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id");
            entity.Property(user => user.Nickname).HasColumnName("nickname").HasMaxLength(32).IsRequired();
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

        modelBuilder.Entity<Question>(entity =>
        {
            entity.ToTable("question");
            entity.HasKey(q => q.Id);
            entity.Property(q => q.Id).HasColumnName("id");
            entity.Property(q => q.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            entity.Property(q => q.Type).HasColumnName("type").HasMaxLength(30).IsRequired();
            entity.Property(q => q.Topic).HasColumnName("topic").HasMaxLength(50).IsRequired();
            entity.Property(q => q.Difficulty).HasColumnName("difficulty").HasMaxLength(20).IsRequired();
            entity.Property(q => q.Statement).HasColumnName("statement").HasColumnType("text").IsRequired();
            entity.Property(q => q.Options).HasColumnName("options").HasColumnType("jsonb");
            entity.Property(q => q.CorrectOptionIndex).HasColumnName("correct_option_index");
            entity.Property(q => q.Language).HasColumnName("language").HasMaxLength(30);
            entity.Property(q => q.StarterCode).HasColumnName("starter_code").HasColumnType("text");
            entity.Property(q => q.TestCases).HasColumnName("test_cases").HasColumnType("jsonb");
            entity.Property(q => q.ExpectedPoints).HasColumnName("expected_points").HasColumnType("jsonb");
            entity.Property(q => q.Explanation).HasColumnName("explanation").HasColumnType("text");
            entity.Property(q => q.Status).HasColumnName("status").HasMaxLength(30).IsRequired().HasDefaultValue(QuestionStatus.Approved);
            entity.Property(q => q.Source).HasColumnName("source").HasMaxLength(30).IsRequired().HasDefaultValue(QuestionSource.Admin);
            entity.Property(q => q.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");
            entity.Property(q => q.UpdatedAt).HasColumnName("updated_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(q => new { q.Status, q.Type, q.Topic, q.Difficulty })
                .HasDatabaseName("ix_question_status_type_topic_difficulty");
            entity.HasIndex(q => q.Status)
                .HasDatabaseName("ix_question_status");

            var validTypes = string.Join(", ", QuestionType.All.Select(v => $"'{v}'"));
            entity.HasCheckConstraint("ck_question_type", $"type IN ({validTypes})");

            var validDifficulties = string.Join(", ", Difficulty.All.Select(v => $"'{v}'"));
            entity.HasCheckConstraint("ck_question_difficulty", $"difficulty IN ({validDifficulties})");

            var validStatuses = string.Join(", ", QuestionStatus.All.Select(v => $"'{v}'"));
            entity.HasCheckConstraint("ck_question_status", $"status IN ({validStatuses})");

            var validSources = string.Join(", ", QuestionSource.All.Select(v => $"'{v}'"));
            entity.HasCheckConstraint("ck_question_source", $"source IN ({validSources})");
        });
    }
}
