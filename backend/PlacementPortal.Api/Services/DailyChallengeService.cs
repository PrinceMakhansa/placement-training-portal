using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class DailyChallengeService(PlacementPortalDbContext db)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private const int RecentQuestionWindowDays = 14;

    public async Task<DailyChallengeResponse> GetTodayAsync(int userId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var challenge = await GetOrCreateAsync(today, ct);
        var question = challenge.Question
            ?? await db.Questions.FirstAsync(q => q.Id == challenge.QuestionId, ct);

        var answer = await db.DailyChallengeAnswers
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.ChallengeId == challenge.Id && a.UserId == userId, ct);

        var user = await db.Users.AsNoTracking().FirstAsync(u => u.Id == userId, ct);
        var options = ParseOptions(question);
        var effectiveStreak = StreakCalculator.Effective(user.CurrentStreak, user.LastStreakDate, today);

        return new DailyChallengeResponse(
            Date: today,
            Question: new DailyQuestionDto(
                Id: question.Id,
                Title: question.Title,
                Statement: question.Statement,
                Topic: question.Topic,
                Difficulty: question.Difficulty,
                Options: options),
            CompletedToday: answer != null,
            WasCorrect: answer?.IsCorrect,
            CurrentStreak: effectiveStreak,
            SelectedOptionIndex: answer?.SelectedOptionIndex,
            CorrectOptionIndex: answer != null ? question.CorrectOptionIndex : null,
            Explanation: answer != null ? question.Explanation : null);
    }

    public async Task<DailyAnswerResponse> AnswerAsync(
        int userId,
        DailyAnswerRequest request,
        CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var challenge = await GetOrCreateAsync(today, ct);
        var question = challenge.Question
            ?? await db.Questions.FirstAsync(q => q.Id == challenge.QuestionId, ct);

        var alreadyAnswered = await db.DailyChallengeAnswers
            .AnyAsync(a => a.ChallengeId == challenge.Id && a.UserId == userId, ct);

        if (alreadyAnswered)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.AlreadyAnswered,
                "You already answered today's challenge.");
        }

        var options = ParseOptions(question);
        if (request.SelectedOptionIndex < 0 || request.SelectedOptionIndex >= options.Count)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Selected option is out of range for this question.");
        }

        if (question.CorrectOptionIndex is null)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.Conflict,
                "Today's challenge has no answer key configured.");
        }

        var isCorrect = question.CorrectOptionIndex == request.SelectedOptionIndex;
        var now = DateTime.UtcNow;

        db.DailyChallengeAnswers.Add(new DailyChallengeAnswer
        {
            ChallengeId = challenge.Id,
            UserId = userId,
            SelectedOptionIndex = request.SelectedOptionIndex,
            IsCorrect = isCorrect,
            AnsweredAt = now
        });

        var user = await db.Users.FirstAsync(u => u.Id == userId, ct);
        user.CurrentStreak = StreakCalculator.Advance(user.CurrentStreak, user.LastStreakDate, today);
        user.LastStreakDate = today;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two tabs raced; the unique (challenge_id, user_id) index settles it.
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.AlreadyAnswered,
                "You already answered today's challenge.");
        }

        return new DailyAnswerResponse(
            WasCorrect: isCorrect,
            CorrectOptionIndex: question.CorrectOptionIndex.Value,
            Explanation: question.Explanation,
            CurrentStreak: user.CurrentStreak);
    }

    private async Task<DailyChallenge> GetOrCreateAsync(DateOnly today, CancellationToken ct)
    {
        var existing = await db.DailyChallenges
            .Include(challenge => challenge.Question)
            .FirstOrDefaultAsync(challenge => challenge.ChallengeDate == today, ct);

        if (existing != null)
        {
            return existing;
        }

        var recentQuestionIds = await db.DailyChallenges
            .Where(challenge => challenge.ChallengeDate >= today.AddDays(-RecentQuestionWindowDays))
            .Select(challenge => challenge.QuestionId)
            .ToListAsync(ct);

        var candidates = await db.Questions
            .Where(q => q.Status == QuestionStatus.Approved
                && q.Type == QuestionType.Mcq
                && !recentQuestionIds.Contains(q.Id))
            .Select(q => q.Id)
            .ToListAsync(ct);

        if (candidates.Count == 0)
        {
            candidates = await db.Questions
                .Where(q => q.Status == QuestionStatus.Approved && q.Type == QuestionType.Mcq)
                .Select(q => q.Id)
                .ToListAsync(ct);
        }

        if (candidates.Count == 0)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.Conflict,
                "No approved multiple-choice question is available for today's challenge.");
        }

        var challenge = new DailyChallenge
        {
            ChallengeDate = today,
            QuestionId = candidates[Random.Shared.Next(candidates.Count)],
            CreatedAt = DateTime.UtcNow
        };

        db.DailyChallenges.Add(challenge);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Another request inserted today's row first; re-read it below.
            db.Entry(challenge).State = EntityState.Detached;
        }

        return await db.DailyChallenges
            .Include(existingChallenge => existingChallenge.Question)
            .FirstAsync(existingChallenge => existingChallenge.ChallengeDate == today, ct);
    }

    private static IReadOnlyList<string> ParseOptions(Question question)
    {
        if (string.IsNullOrWhiteSpace(question.Options))
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.Conflict,
                "Today's challenge is missing its options.");
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(question.Options, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.Conflict,
                "Today's challenge has malformed options.");
        }
    }
}
