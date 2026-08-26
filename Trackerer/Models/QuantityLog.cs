using System.Text.Json;

namespace Trackerer.Models;

/// <summary>
/// The individual amounts logged today for a Quantity task (e.g. 0.5, 1.5, 1 toward a 3L
/// target) — kept so the Tasks page can show and undo each addition, not just the running total.
/// </summary>
public class QuantityLog
{
    public List<double> Amounts { get; set; } = new();

    public double Total => Amounts.Sum();

    public string ToJson() => JsonSerializer.Serialize(this);

    public static QuantityLog FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new QuantityLog();
        try
        {
            return JsonSerializer.Deserialize<QuantityLog>(json) ?? new QuantityLog();
        }
        catch
        {
            // Corrupt/old data shouldn't crash the app — just treat it as an empty log.
            return new QuantityLog();
        }
    }
}
