using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Data;

public class PlacementPortalDbContext(DbContextOptions<PlacementPortalDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<ResourceVote> ResourceVotes => Set<ResourceVote>();
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();
    public DbSet<ReadingProgress> ReadingProgresses => Set<ReadingProgress>();
    public DbSet<Test> Tests => Set<Test>();
    public DbSet<TestQuestion> TestQuestions => Set<TestQuestion>();
    public DbSet<TestAttempt> TestAttempts => Set<TestAttempt>();
    public DbSet<UserAnswer> UserAnswers => Set<UserAnswer>();
    public DbSet<TestViolation> TestViolations => Set<TestViolation>();
    public DbSet<DailyChallenge> DailyChallenges => Set<DailyChallenge>();
    public DbSet<DailyChallengeAnswer> DailyChallengeAnswers => Set<DailyChallengeAnswer>();
    public DbSet<QuestionReport> QuestionReports => Set<QuestionReport>();
    public DbSet<Contribution> Contributions => Set<Contribution>();
    public DbSet<MockInterviewSession> MockInterviewSessions => Set<MockInterviewSession>();
    public DbSet<MockInterviewAnswer> MockInterviewAnswers => Set<MockInterviewAnswer>();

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
            entity.Property(user => user.IsGuest).HasColumnName("is_guest").IsRequired().HasDefaultValue(true);
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash").HasMaxLength(255);
            entity.Property(user => user.Email).HasColumnName("email").HasMaxLength(255);
            entity.HasIndex(user => user.Email).IsUnique().HasFilter("email IS NOT NULL").HasDatabaseName("ix_user_email");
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

        modelBuilder.Entity<Resource>(entity =>
        {
            entity.ToTable("resource", t =>
            {
                t.HasCheckConstraint("ck_resource_format", "format IN ('markdown', 'link')");
                t.HasCheckConstraint(
                    "ck_resource_format_content",
                    "(format = 'markdown' AND content IS NOT NULL) OR (format = 'link' AND url IS NOT NULL)");
            });
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            entity.Property(r => r.Topic).HasColumnName("topic").HasMaxLength(50).IsRequired();
            entity.Property(r => r.Format)
                .HasColumnName("format")
                .HasMaxLength(20)
                .IsRequired()
                .HasConversion(
                    v => v.ToString().ToLowerInvariant(),
                    v => Enum.Parse<ResourceFormat>(v, true));
            entity.Property(r => r.Content).HasColumnName("content").HasColumnType("text");
            entity.Property(r => r.Url).HasColumnName("url").HasMaxLength(500);
            entity.Property(r => r.CreatedById).HasColumnName("created_by_id").IsRequired();
            entity.Property(r => r.UpvoteCount).HasColumnName("upvote_count").IsRequired().HasDefaultValue(0);
            entity.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");
            entity.Property(r => r.UpdatedAt).HasColumnName("updated_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasOne(r => r.CreatedBy)
                .WithMany()
                .HasForeignKey(r => r.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => new { r.Topic, r.Format })
                .HasDatabaseName("ix_resource_topic_format");
            entity.HasIndex(r => r.UpvoteCount)
                .HasDatabaseName("ix_resource_upvote_count");
        });

        modelBuilder.Entity<ResourceVote>(entity =>
        {
            entity.ToTable("resource_vote", t =>
            {
                t.HasCheckConstraint("ck_resource_vote_value", "value IN (1, -1)");
            });
            entity.HasKey(rv => new { rv.ResourceId, rv.UserId });
            entity.Property(rv => rv.ResourceId).HasColumnName("resource_id");
            entity.Property(rv => rv.UserId).HasColumnName("user_id");
            entity.Property(rv => rv.Value).HasColumnName("value").HasColumnType("smallint").IsRequired();
            entity.Property(rv => rv.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasOne(rv => rv.Resource)
                .WithMany(r => r.Votes)
                .HasForeignKey(rv => rv.ResourceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rv => rv.User)
                .WithMany()
                .HasForeignKey(rv => rv.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Bookmark>(entity =>
        {
            entity.ToTable("bookmark");
            entity.HasKey(b => new { b.ResourceId, b.UserId });
            entity.Property(b => b.ResourceId).HasColumnName("resource_id");
            entity.Property(b => b.UserId).HasColumnName("user_id");
            entity.Property(b => b.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasOne(b => b.Resource)
                .WithMany(r => r.Bookmarks)
                .HasForeignKey(b => b.ResourceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(b => b.User)
                .WithMany()
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReadingProgress>(entity =>
        {
            entity.ToTable("reading_progress", t =>
            {
                t.HasCheckConstraint("ck_reading_progress_percent_read", "percent_read >= 0 AND percent_read <= 100");
            });
            entity.HasKey(rp => new { rp.ResourceId, rp.UserId });
            entity.Property(rp => rp.ResourceId).HasColumnName("resource_id");
            entity.Property(rp => rp.UserId).HasColumnName("user_id");
            entity.Property(rp => rp.PercentRead).HasColumnName("percent_read").IsRequired().HasDefaultValue(0);
            entity.Property(rp => rp.UpdatedAt).HasColumnName("updated_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasOne(rp => rp.Resource)
                .WithMany(r => r.ReadingProgresses)
                .HasForeignKey(rp => rp.ResourceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rp => rp.User)
                .WithMany()
                .HasForeignKey(rp => rp.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Test>(entity =>
        {
            entity.ToTable("test", t =>
            {
                t.HasCheckConstraint("ck_test_type", "type IN ('mcq', 'coding')");
                t.HasCheckConstraint(
                    "ck_test_difficulty",
                    "difficulty IS NULL OR difficulty IN ('easy', 'medium', 'hard')");
                t.HasCheckConstraint("ck_test_mode", "mode IN ('normal', 'strict')");
                t.HasCheckConstraint("ck_test_question_count", "question_count BETWEEN 5 AND 50");
                t.HasCheckConstraint("ck_test_time_limit_minutes", "time_limit_minutes BETWEEN 5 AND 120");
            });

            entity.HasKey(t => t.Id);
            entity.Property(t => t.Id).HasColumnName("id");
            entity.Property(t => t.CreatedById).HasColumnName("created_by_id").IsRequired();
            entity.Property(t => t.Topics).HasColumnName("topics").HasColumnType("jsonb").IsRequired();
            entity.Property(t => t.Type).HasColumnName("type").HasMaxLength(30).IsRequired();
            entity.Property(t => t.Difficulty).HasColumnName("difficulty").HasMaxLength(20);
            entity.Property(t => t.QuestionCount).HasColumnName("question_count").IsRequired();
            entity.Property(t => t.TimeLimitMinutes).HasColumnName("time_limit_minutes").IsRequired();
            entity.Property(t => t.Mode).HasColumnName("mode").HasMaxLength(20).IsRequired().HasDefaultValue(TestMode.Normal);
            entity.Property(t => t.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasOne(t => t.CreatedBy)
                .WithMany()
                .HasForeignKey(t => t.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TestQuestion>(entity =>
        {
            entity.ToTable("test_question");
            entity.HasKey(tq => new { tq.TestId, tq.QuestionId });
            entity.Property(tq => tq.TestId).HasColumnName("test_id");
            entity.Property(tq => tq.QuestionId).HasColumnName("question_id");
            entity.Property(tq => tq.OrderIndex).HasColumnName("order_index").IsRequired();

            entity.HasIndex(tq => new { tq.TestId, tq.OrderIndex })
                .IsUnique()
                .HasDatabaseName("ix_test_question_test_id_order_index");

            entity.HasOne(tq => tq.Test)
                .WithMany(t => t.Questions)
                .HasForeignKey(tq => tq.TestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(tq => tq.Question)
                .WithMany()
                .HasForeignKey(tq => tq.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TestAttempt>(entity =>
        {
            entity.ToTable("test_attempt", t =>
            {
                var validStatuses = string.Join(", ", AttemptStatus.All.Select(v => $"'{v}'"));
                t.HasCheckConstraint("ck_test_attempt_status", $"status IN ({validStatuses})");
            });

            entity.HasKey(ta => ta.Id);
            entity.Property(ta => ta.Id).HasColumnName("id");
            entity.Property(ta => ta.TestId).HasColumnName("test_id").IsRequired();
            entity.Property(ta => ta.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(ta => ta.Status).HasColumnName("status").HasMaxLength(30).IsRequired().HasDefaultValue(AttemptStatus.InProgress);
            entity.Property(ta => ta.Score).HasColumnName("score").HasPrecision(10, 2);
            entity.Property(ta => ta.MaxScore).HasColumnName("max_score");
            entity.Property(ta => ta.IsAutoSubmitted).HasColumnName("is_auto_submitted").IsRequired().HasDefaultValue(false);
            entity.Property(ta => ta.IsFlagged).HasColumnName("is_flagged").IsRequired().HasDefaultValue(false);
            entity.Property(ta => ta.ViolationCount).HasColumnName("violation_count").IsRequired().HasDefaultValue(0);
            entity.Property(ta => ta.StartedAt).HasColumnName("started_at").IsRequired().HasDefaultValueSql("now()");
            entity.Property(ta => ta.ExpiresAt).HasColumnName("expires_at").IsRequired();
            entity.Property(ta => ta.SubmittedAt).HasColumnName("submitted_at");

            entity.HasIndex(ta => new { ta.UserId, ta.Status })
                .HasDatabaseName("ix_test_attempt_user_id_status");
            entity.HasIndex(ta => new { ta.TestId, ta.Status })
                .HasDatabaseName("ix_test_attempt_test_id_status");

            entity.HasOne(ta => ta.Test)
                .WithMany(t => t.Attempts)
                .HasForeignKey(ta => ta.TestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(ta => ta.User)
                .WithMany(u => u.TestAttempts)
                .HasForeignKey(ta => ta.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserAnswer>(entity =>
        {
            entity.ToTable("user_answer");

            entity.HasKey(ua => ua.Id);
            entity.Property(ua => ua.Id).HasColumnName("id");
            entity.Property(ua => ua.AttemptId).HasColumnName("attempt_id").IsRequired();
            entity.Property(ua => ua.QuestionId).HasColumnName("question_id").IsRequired();
            entity.Property(ua => ua.SelectedOptionIndex).HasColumnName("selected_option_index");
            entity.Property(ua => ua.Code).HasColumnName("code").HasColumnType("text");
            entity.Property(ua => ua.Language).HasColumnName("language").HasMaxLength(30);
            entity.Property(ua => ua.IsCorrect).HasColumnName("is_correct");
            entity.Property(ua => ua.ScoreAwarded).HasColumnName("score_awarded").HasPrecision(4, 2);
            entity.Property(ua => ua.ExecutionOutput).HasColumnName("execution_output").HasColumnType("jsonb");
            entity.Property(ua => ua.AnsweredAt).HasColumnName("answered_at").IsRequired().HasDefaultValueSql("now()");
            entity.Property(ua => ua.UpdatedAt).HasColumnName("updated_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(ua => new { ua.AttemptId, ua.QuestionId })
                .IsUnique()
                .HasDatabaseName("ix_user_answer_attempt_id_question_id");

            entity.HasOne(ua => ua.Attempt)
                .WithMany(ta => ta.Answers)
                .HasForeignKey(ua => ua.AttemptId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ua => ua.Question)
                .WithMany()
                .HasForeignKey(ua => ua.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TestViolation>(entity =>
        {
            entity.ToTable("test_violation");

            entity.HasKey(tv => tv.Id);
            entity.Property(tv => tv.Id).HasColumnName("id");
            entity.Property(tv => tv.AttemptId).HasColumnName("attempt_id").IsRequired();
            entity.Property(tv => tv.Type).HasColumnName("type").HasMaxLength(30).IsRequired();
            entity.Property(tv => tv.OccurredAt).HasColumnName("occurred_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(tv => tv.AttemptId)
                .HasDatabaseName("ix_test_violation_attempt_id");

            entity.HasOne(tv => tv.Attempt)
                .WithMany(ta => ta.Violations)
                .HasForeignKey(tv => tv.AttemptId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DailyChallenge>(entity =>
        {
            entity.ToTable("daily_challenge");

            entity.HasKey(dc => dc.Id);
            entity.Property(dc => dc.Id).HasColumnName("id");
            entity.Property(dc => dc.ChallengeDate).HasColumnName("challenge_date").IsRequired();
            entity.Property(dc => dc.QuestionId).HasColumnName("question_id").IsRequired();
            entity.Property(dc => dc.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(dc => dc.ChallengeDate)
                .IsUnique()
                .HasDatabaseName("ix_daily_challenge_challenge_date");

            entity.HasOne(dc => dc.Question)
                .WithMany()
                .HasForeignKey(dc => dc.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DailyChallengeAnswer>(entity =>
        {
            entity.ToTable("daily_challenge_answer");

            entity.HasKey(answer => answer.Id);
            entity.Property(answer => answer.Id).HasColumnName("id");
            entity.Property(answer => answer.ChallengeId).HasColumnName("challenge_id").IsRequired();
            entity.Property(answer => answer.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(answer => answer.SelectedOptionIndex).HasColumnName("selected_option_index").IsRequired();
            entity.Property(answer => answer.IsCorrect).HasColumnName("is_correct").IsRequired();
            entity.Property(answer => answer.AnsweredAt).HasColumnName("answered_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(answer => new { answer.ChallengeId, answer.UserId })
                .IsUnique()
                .HasDatabaseName("ix_daily_challenge_answer_challenge_id_user_id");

            entity.HasOne(answer => answer.Challenge)
                .WithMany(challenge => challenge.Answers)
                .HasForeignKey(answer => answer.ChallengeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(answer => answer.User)
                .WithMany()
                .HasForeignKey(answer => answer.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QuestionReport>(entity =>
        {
            entity.ToTable("question_report", t =>
            {
                var validReasons = string.Join(", ", ReportReason.All.Select(reason => $"'{reason}'"));
                t.HasCheckConstraint("ck_question_report_reason", $"reason IN ({validReasons})");

                var validStatuses = string.Join(", ", ReportStatus.All.Select(status => $"'{status}'"));
                t.HasCheckConstraint("ck_question_report_status", $"status IN ({validStatuses})");
            });

            entity.HasKey(report => report.Id);
            entity.Property(report => report.Id).HasColumnName("id");
            entity.Property(report => report.QuestionId).HasColumnName("question_id").IsRequired();
            entity.Property(report => report.ReportedById).HasColumnName("reported_by_id").IsRequired();
            entity.Property(report => report.Reason).HasColumnName("reason").HasMaxLength(30).IsRequired();
            entity.Property(report => report.Details).HasColumnName("details").HasMaxLength(500);
            entity.Property(report => report.Status).HasColumnName("status").HasMaxLength(20).IsRequired().HasDefaultValue(ReportStatus.Open);
            entity.Property(report => report.ResolvedAt).HasColumnName("resolved_at");
            entity.Property(report => report.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(report => new { report.QuestionId, report.ReportedById })
                .IsUnique()
                .HasDatabaseName("ix_question_report_question_id_reported_by_id");

            entity.HasIndex(report => report.Status)
                .HasDatabaseName("ix_question_report_status");

            entity.HasOne(report => report.Question)
                .WithMany()
                .HasForeignKey(report => report.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(report => report.ReportedBy)
                .WithMany()
                .HasForeignKey(report => report.ReportedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Contribution>(entity =>
        {
            entity.ToTable("contribution", t =>
            {
                var validStatuses = string.Join(", ", ContributionStatus.All.Select(status => $"'{status}'"));
                t.HasCheckConstraint("ck_contribution_status", $"status IN ({validStatuses})");
            });

            entity.HasKey(contribution => contribution.Id);
            entity.Property(contribution => contribution.Id).HasColumnName("id");
            entity.Property(contribution => contribution.QuestionId).HasColumnName("question_id").IsRequired();
            entity.Property(contribution => contribution.SubmittedById).HasColumnName("submitted_by_id").IsRequired();
            entity.Property(contribution => contribution.Status)
                .HasColumnName("status")
                .HasMaxLength(20)
                .IsRequired()
                .HasDefaultValue(ContributionStatus.Pending);
            entity.Property(contribution => contribution.ReviewerNote).HasColumnName("reviewer_note").HasMaxLength(500);
            entity.Property(contribution => contribution.ReviewedAt).HasColumnName("reviewed_at");
            entity.Property(contribution => contribution.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(contribution => contribution.QuestionId)
                .IsUnique()
                .HasDatabaseName("ix_contribution_question_id");
            entity.HasIndex(contribution => new { contribution.SubmittedById, contribution.Status })
                .HasDatabaseName("ix_contribution_submitted_by_id_status");
            entity.HasIndex(contribution => contribution.Status)
                .HasDatabaseName("ix_contribution_status");

            entity.HasOne(contribution => contribution.Question)
                .WithMany()
                .HasForeignKey(contribution => contribution.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(contribution => contribution.SubmittedBy)
                .WithMany()
                .HasForeignKey(contribution => contribution.SubmittedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MockInterviewSession>(entity =>
        {
            entity.ToTable("mock_interview_session", t =>
            {
                t.HasCheckConstraint("ck_mock_interview_session_question_count", "question_count BETWEEN 3 AND 10");
            });

            entity.HasKey(session => session.Id);
            entity.Property(session => session.Id).HasColumnName("id");
            entity.Property(session => session.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(session => session.Topics).HasColumnName("topics").HasColumnType("jsonb").IsRequired();
            entity.Property(session => session.QuestionCount).HasColumnName("question_count").IsRequired();
            entity.Property(session => session.QuestionIds).HasColumnName("question_ids").HasColumnType("jsonb").IsRequired();
            entity.Property(session => session.TotalSelfScore).HasColumnName("total_self_score").HasPrecision(4, 2);
            entity.Property(session => session.StartedAt).HasColumnName("started_at").IsRequired().HasDefaultValueSql("now()");
            entity.Property(session => session.CompletedAt).HasColumnName("completed_at");

            entity.HasIndex(session => new { session.UserId, session.CompletedAt })
                .HasDatabaseName("ix_mock_interview_session_user_id_completed_at");

            entity.HasOne(session => session.User)
                .WithMany()
                .HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MockInterviewAnswer>(entity =>
        {
            entity.ToTable("mock_interview_answer", t =>
            {
                t.HasCheckConstraint(
                    "ck_mock_interview_answer_self_rating",
                    "self_rating IS NULL OR self_rating BETWEEN 1 AND 5");
            });

            entity.HasKey(answer => answer.Id);
            entity.Property(answer => answer.Id).HasColumnName("id");
            entity.Property(answer => answer.SessionId).HasColumnName("session_id").IsRequired();
            entity.Property(answer => answer.QuestionId).HasColumnName("question_id").IsRequired();
            entity.Property(answer => answer.ResponseNotes).HasColumnName("response_notes").HasColumnType("text");
            entity.Property(answer => answer.ChecklistSelfScores).HasColumnName("checklist_self_scores").HasColumnType("jsonb");
            entity.Property(answer => answer.SelfRating).HasColumnName("self_rating");
            entity.Property(answer => answer.DurationSeconds).HasColumnName("duration_seconds");
            entity.Property(answer => answer.UpdatedAt).HasColumnName("updated_at").IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(answer => new { answer.SessionId, answer.QuestionId })
                .IsUnique()
                .HasDatabaseName("ix_mock_interview_answer_session_id_question_id");

            entity.HasOne(answer => answer.Session)
                .WithMany(session => session.Answers)
                .HasForeignKey(answer => answer.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(answer => answer.Question)
                .WithMany()
                .HasForeignKey(answer => answer.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
