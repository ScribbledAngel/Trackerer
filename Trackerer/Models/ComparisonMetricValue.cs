using SQLite;

namespace Trackerer.Models;

/// <summary>
/// One selectable option within a <see cref="ComparisonMetricType"/>'s configurable list —
/// e.g. "Menstruation"/"Follicular"/"Ovulation"/"Luteal" under the "Menstrual Phase" type.
/// </summary>
public class ComparisonMetricValue
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ComparisonMetricTypeId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
