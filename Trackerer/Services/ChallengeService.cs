using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class ChallengeService : IChallengeService
{
    private readonly IChallengeRepository _challengeRepository;
    private readonly IUserProgressRepository _userProgressRepository;
    private readonly IAchievementService _achievementService;

    public ChallengeService(
        IChallengeRepository challengeRepository,
        IUserProgressRepository userProgressRepository,
        IAchievementService achievementService)
    {
        _challengeRepository = challengeRepository;
        _userProgressRepository = userProgressRepository;
        _achievementService = achievementService;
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

        return result;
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
