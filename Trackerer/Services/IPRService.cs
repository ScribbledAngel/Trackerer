using Trackerer.Models;

namespace Trackerer.Services;

public interface IPRService
{
    // PR Types
    Task<List<PRType>> GetPRTypesAsync();
    Task<PRType?> GetPRTypeByIdAsync(int id);
    Task<int> CreatePRTypeAsync(PRType type);
    Task<int> UpdatePRTypeAsync(PRType type);

    /// <summary>Deletes a PR type and every entry logged against it.</summary>
    Task DeletePRTypeAsync(int id);

    // Comparison metric types
    Task<List<ComparisonMetricType>> GetComparisonMetricTypesAsync();
    Task<int> CreateComparisonMetricTypeAsync(ComparisonMetricType type);
    Task<int> UpdateComparisonMetricTypeAsync(ComparisonMetricType type);

    /// <summary>Deletes a comparison metric type, its values, and clears the tag from any entries using them.</summary>
    Task DeleteComparisonMetricTypeAsync(int id);

    // Comparison metric values
    Task<List<ComparisonMetricValue>> GetComparisonMetricValuesAsync(int comparisonMetricTypeId);
    Task<int> CreateComparisonMetricValueAsync(ComparisonMetricValue value);
    Task<int> UpdateComparisonMetricValueAsync(ComparisonMetricValue value);

    /// <summary>Deletes a comparison metric value and clears the tag from any entries using it.</summary>
    Task DeleteComparisonMetricValueAsync(int id);

    // Entries
    Task<List<PREntry>> GetEntriesForTypeAsync(int prTypeId);
    Task<int> LogEntryAsync(PREntry entry);
    Task DeleteEntryAsync(int entryId);

    /// <summary>The current best value for a type (respecting <see cref="PRType.LowerIsBetter"/>), or null if no entries yet.</summary>
    Task<PREntry?> GetBestEntryAsync(int prTypeId);
}
