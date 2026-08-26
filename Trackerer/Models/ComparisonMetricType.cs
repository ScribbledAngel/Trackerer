using SQLite;

namespace Trackerer.Models;

/// <summary>
/// A configurable comparison dimension for grouping PR entries, e.g. "Menstrual Phase" or
/// "Shift Type". The actual selectable options live in <see cref="ComparisonMetricValue"/>.
/// </summary>
public class ComparisonMetricType
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public override string ToString() => Name;
}
