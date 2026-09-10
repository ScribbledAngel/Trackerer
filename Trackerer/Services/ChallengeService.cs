using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class ChallengeService : IChallengeService
{
    private readonly IChallengeRepository _challengeRepository;
    private readonly IUserProgressRepository _userProgressRepository;
    private readonly IAchievementService _achievementService;
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskCompletionRepository _taskCompletionRepository;

    public ChallengeService(
        IChallengeRepository challengeRepository,
        IUserProgressRepository userProgressRepository,
        IAchievementService achievementService,
        ITaskRepository taskRepository,
        ITaskCompletionRepository taskCompletionRepository)
    {
        _challengeRepository = challengeRepository;
        _userProgressRepository = userProgressRepository;
        _achievementService = achievementService;
        _taskRepository = taskRepository;
        _taskCompletionRepository = taskCompletionRepository;
    }

    public async Task<Challenge?> GetActiveChallengeAsync()
    {
        return await _challengeRepository.GetActiveChallengeAsync();
    }

    public async Task<Challenge?> GetChallengeByIdAsync(int id)
    {
        return await _challengeRepository.GetByIdAsync(id);
    }

    public async Task<List<Challenge>> GetAllChallengesAsync()
    {
        return await _challengeRepository.GetAllAsync();
    }

    public async Task<int> CreateChallengeAsync(string name, int durationDays)
    {
        // Deactivate any existing active challenge
        var existingActive = await _challengeRepository.GetActiveChallengeAsync();
        if (existingActive != null)
        {
            existingActive.IsActive = false;
            await _challengeRepository.UpdateAsync(existingActive);
        }

        var challenge = new Challenge
        {
            Name = name,
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddDays(durationDays - 1),
            Duration = durationDays,
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        var result = await _challengeRepository.InsertAsync(challenge);

        // Initialize user progress
        await InitializeUserProgressAsync(challenge.Id);

        // Initialize achievements
        await _achievementService.InitializeAchievementsAsync(challenge.Id);

        // Seed the classic 75Hard task list so there's something to check off day one.
        // These are fully editable/deletable afterward via the Settings task list.
        await SeedDefaultTasksAsync(challenge.Id);

        return result;
    }

    private async Task SeedDefaultTasksAsync(int challengeId)
    {
        var defaultTasks = new[]
        {
            new ChallengeTask { Name = "Workout 1 (45 min)", Icon = TaskIcon.Dumbbell, XpReward = 20, IsRequired = true, SortOrder = 1 },
            new ChallengeTask { Name = "Workout 2 - Outdoors (45 min)", Icon = TaskIcon.Run, XpReward = 20, IsRequired = true, SortOrder = 2 },
            new ChallengeTask { Name = "Follow a Diet (no cheat meals, no alcohol)", Icon = TaskIcon.Apple, XpReward = 15, IsRequired = true, SortOrder = 3 },
            new ChallengeTask { Name = "Drink 1 Gallon of Water", Icon = TaskIcon.Water, XpReward = 15, IsRequired = true, SortOrder = 4 },
            new ChallengeTask { Name = "Read 10 Pages (non-fiction)", Icon = TaskIcon.Book, XpReward = 15, IsRequired = true, SortOrder = 5 },
            new ChallengeTask { Name = "Take a Progress Photo", Icon = TaskIcon.Camera, XpReward = 15, IsRequired = true, AutoCompleteOnPhoto = true, SortOrder = 6 },
        };

        foreach (var task in defaultTasks)
        {
            task.ChallengeId = challengeId;
            task.IsActive = true;
            task.CreatedAt = DateTime.Now;
            await _taskRepository.InsertAsync(task);
        }
    }

    public async Task<int> UpdateChallengeAsync(Challenge challenge)
    {
        return await _challengeRepository.UpdateAsync(challenge);
    }

    public async Task<bool> EndChallengeAsync(int challengeId)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge == null) return false;

        challenge.IsActive = false;
        await _challengeRepository.UpdateAsync(challenge);
        return true;
    }

    public async Task<DateTime?> GetPendingCatchUpDateAsync(int challengeId)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge == null || !challenge.IsActive) return null;

        var yesterday = DateTime.Today.AddDays(-1);

        // A day can only be judged once it's over, so the oldest day that might still need
        // finalizing is whatever comes right after the last one we finalized (or the challenge
        // start, if none have been finalized yet) — capped at yesterday, since today isn't over.
        var checkFrom = challenge.LastResetCheckDate == default
            ? challenge.StartDate.Date
            : challenge.LastResetCheckDate.Date.AddDays(1);
        if (checkFrom < challenge.StartDate.Date)
        {
            checkFrom = challenge.StartDate.Date;
        }

        return checkFrom <= yesterday ? checkFrom : null;
    }

    public async Task<DateTime?> AdvanceCatchUpAsync(int challengeId)
    {
        while (true)
        {
            var pending = await GetPendingCatchUpDateAsync(challengeId);
            if (pending == null) return null;

            if (await HasIncompleteRequiredTasksAsync(challengeId, pending.Value))
            {
                // This day still needs the user's attention — stop here and let them catch up
                // on it (via a UI backed by FinalizeDayAsync) rather than silently deciding
                // pass/fail on their behalf before they've had the chance to fix it.
                return pending;
            }

            // Every required task was already done at the time — nothing to catch up on,
            // resolve it silently and keep scanning in case more than one day is pending.
            await FinalizeDayAsync(challengeId, pending.Value);
        }
    }

    public async Task<bool> FinalizeDayAsync(int challengeId, DateTime date)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge == null || !challenge.IsActive) return false;

        var normalizedDate = date.Date;
        var today = DateTime.Today;
        var yesterday = today.AddDays(-1);

        if (await HasIncompleteRequiredTasksAsync(challengeId, normalizedDate))
        {
            // Still missing a required task -> restart at Day 1, per strict 75Hard rules.
            challenge.StartDate = today;
            challenge.EndDate = today.AddDays(challenge.Duration - 1);
            challenge.RestartCount++;
            challenge.LastResetCheckDate = yesterday;
            await _challengeRepository.UpdateAsync(challenge);

            var progress = await _userProgressRepository.GetProgressForChallengeAsync(challengeId);
            if (progress != null)
            {
                progress.CurrentStreak = 0;
                progress.LastCompletionDate = DateTime.MinValue;
                progress.UpdatedAt = DateTime.Now;
                await _userProgressRepository.UpdateAsync(progress);
            }

            return true;
        }

        // All required tasks done (whether ticked at the time or caught up on since) — this
        // day is resolved as a full pass. Only ever advances LastResetCheckDate forward one
        // day at a time so a later pending day is never skipped over.
        challenge.LastResetCheckDate = normalizedDate;
        await _challengeRepository.UpdateAsync(challenge);
        return false;
    }

    private async Task<bool> HasIncompleteRequiredTasksAsync(int challengeId, DateTime date)
    {
        var requiredTasks = (await _taskRepository.GetActiveTasksForChallengeAsync(challengeId))
            .Where(t => t.IsRequired)
            .ToList();
        if (requiredTasks.Count == 0) return false; // nothing configured yet, can't have missed anything

        var completions = await _taskCompletionRepository.GetCompletionsForDateAsync(date, challengeId);
        return requiredTasks.Any(rt => !completions.Any(c => c.TaskId == rt.Id && c.Completed));
    }

    public async Task InitializeUserProgressAsync(int challengeId)
    {
        var existingProgress = await _userProgressRepository.GetProgressForChallengeAsync(challengeId);
        if (existingProgress != null) return;

        var progress = new UserProgress
        {
            ChallengeId = challengeId,
            CurrentXp = 0,
            CurrentLevel = 1,
            CurrentStreak = 0,
            LongestStreak = 0,
            LastCompletionDate = DateTime.MinValue,
            UpdatedAt = DateTime.Now
        };

        await _userProgressRepository.InsertAsync(progress);
    }
}
