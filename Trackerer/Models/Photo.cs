using SQLite;

namespace Trackerer.Models;

public class Photo
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ChallengeId { get; set; }

    [Indexed]
    public DateTime Date { get; set; }

    public string FilePath { get; set; } = string.Empty;

    public string Caption { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; }

    [Ignore]
    public bool FileExists => !string.IsNullOrEmpty(FilePath) && File.Exists(FilePath);
}
