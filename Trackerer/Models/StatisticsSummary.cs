namespace Trackerer.Models;

public class StatisticsSummary
{
    public double CompletionPercentage { get; set; }
    public int TotalXpEarned { get; set; }
    public int TasksCompleted { get; set; }
    public int PhotosAdded { get; set; }
    public int CurrentStreak { get; set; }
    public int LongestStreak { get; set; }
    public int CurrentLevel { get; set; }
    public int DaysActive { get; set; }
    public int PerfectDays { get; set; }
}
