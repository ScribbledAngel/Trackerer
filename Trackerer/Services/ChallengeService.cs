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

    public async Task<bool> CheckAndApplyDailyResetAsync(int challengeId)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge == null || !challenge.IsActive) return false;

        var today = DateTime.Today;
        var yesterday = today.AddDays(-1);

        // LastResetCheckDate tracks the last day that has actually been walked by the loop
        // below (i.e. yesterday-or-earlier, since a day in progress can't be judged yet).
        // It must NOT be set to `today` — a day can only be evaluated once it's over, so the
        // loop here only ever inspects days strictly before `today`. Marking `today` itself as
        // "checked" before it has elapsed means the very next time the app opens (tomorrow),
        // checkFrom would start at today+1 and permanently skip evaluating today — every day
        // would silently escape being checked forever. (This was a real, ~always-on bug: it
        // meant a missed required task never actually extended/reset the challenge.)
        if (challenge.LastResetCheckDate.Date >= yesterday)
        {
            // Already evaluated everything through yesterday, nothing new to check.
            return false;
        }

        // Walk every full day between the last check (or the challenge start) and yesterday,
        // looking for days that missed a required task.
        var checkFrom = challenge.LastResetCheckDate == default
            ? challenge.StartDate.Date
            : challenge.LastResetCheckDate.Date.AddDays(1);
        if (checkFrom < challenge.StartDate.Date)
        {
            checkFrom = challenge.StartDate.Date;
        }

        var requiredTasks = (await _taskRepository.GetActiveTasksForChallengeAsync(challengeId))
            .Where(t => t.IsRequired)
            .ToList();

        for (var day = checkFrom; day < today; day = day.AddDays(1))
        {
            if (requiredTasks.Count == 0) continue; // nothing configured yet, can't have missed anything

            var completions = await _taskCompletionRepository.GetCompletionsForDateAsync(day, challengeId);
            var allRequiredDone = requiredTasks.All(rt => completions.Any(c => c.TaskId == rt.Id && c.Completed));

            if (!allRequiredDone)
            {
                // Missed a required task -> restart at Day 1, per strict 75Hard rules. Once
                // this fires the challenge starts over as of today, so every day between here
                // and `today` is moot — no need to keep walking the rest of the range.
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
        }

        challenge.LastResetCheckDate = yesterday;
        await _challengeRepository.UpdateAsync(challenge);
        return false;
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
