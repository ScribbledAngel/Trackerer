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
    private readonly IXpService _xpService;

    public ChallengeService(
        IChallengeRepository challengeRepository,
        IUserProgressRepository userProgressRepository,
        IAchievementService achievementService,
        ITaskRepository taskRepository,
        ITaskCompletionRepository taskCompletionRepository,
        IXpService xpService)
    {
        _challengeRepository = challengeRepository;
        _userProgressRepository = userProgressRepository;
        _achievementService = achievementService;
        _taskRepository = taskRepository;
        _taskCompletionRepository = taskCompletionRepository;
        _xpService = xpService;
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

        // Only the single most recently elapsed day (yesterday) is ever in play — an older gap
        // that was never opened/resolved at the time (e.g. the app wasn't opened for a few
        // days) is water under the bridge as long as yesterday itself was a full pass. This is
        // deliberately NOT a backlog walked in order: a stale miss from days ago shouldn't keep
        // blocking today just because it was never individually addressed back then.
        if (yesterday < challenge.StartDate.Date) return null; // challenge hasn't had a full day elapse yet
        return challenge.LastResetCheckDate.Date < yesterday ? yesterday : null;
    }

    public async Task<DateTime?> AdvanceCatchUpAsync(int challengeId)
    {
        var pending = await GetPendingCatchUpDateAsync(challengeId);
        if (pending == null) return null;

        if (await HasIncompleteRequiredTasksAsync(challengeId, pending.Value))
        {
            // Yesterday still needs the user's attention — stop here and let them catch up on
            // it (via a UI backed by FinalizeDayAsync) rather than silently deciding pass/fail
            // on their behalf before they've had the chance to fix it.
            return pending;
        }

        // Already fully done — nothing to catch up on, resolve it silently.
        await FinalizeDayAsync(challengeId, pending.Value);
        return null;
    }

    public async Task<bool> FinalizeDayAsync(int challengeId, DateTime date)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge == null || !challenge.IsActive) return false;

        var normalizedDate = date.Date;
        var hasIncomplete = await HasIncompleteRequiredTasksAsync(challengeId, normalizedDate);

        // The "day count" is entirely derived from the current streak (see
        // GetCurrentDayAsync/XpService.RecalculateStreakAsync, which reads the real
        // TaskCompletion history directly) — so finalizing a day never needs to mutate
        // StartDate/EndDate. A missed day just naturally shows up as a lower day number and a
        // reset streak once it's recomputed; RestartCount here is kept purely as a lifetime
        // "how many times has this happened" stat.
        if (hasIncomplete)
        {
            challenge.RestartCount++;
        }

        challenge.LastResetCheckDate = normalizedDate;
        await _challengeRepository.UpdateAsync(challenge);
        return hasIncomplete;
    }

    public async Task<int> GetCurrentDayAsync(int challengeId)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge == null || !challenge.IsActive) return 0;

        // "Day N" is however many consecutive required-complete days you're on, plus the day
        // you're currently working on — i.e. CurrentStreak (consecutive complete days ending
        // yesterday or today) + 1. This deliberately ignores calendar dates entirely: an old
        // gap further back than yesterday doesn't matter once the streak has since recovered.
        var currentStreak = await _xpService.GetCurrentStreakAsync(challengeId);
        return Math.Min(currentStreak + 1, challenge.Duration);
    }

    public async Task<DateTime> GetProjectedEndDateAsync(int challengeId)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge == null) return DateTime.Today;

        // The projected finish date if the current streak holds from here: today counts as
        // whatever "Day N" it currently is, so Duration - N more days finishes it out. This
        // moves whenever the streak does, instead of sitting fixed at the original
        // StartDate + Duration once a required task has ever been missed.
        var currentDay = await GetCurrentDayAsync(challengeId);
        return DateTime.Today.AddDays(challenge.Duration - currentDay);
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
