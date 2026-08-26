using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class PRService : IPRService
{
    private readonly IPRTypeRepository _prTypeRepository;
    private readonly IComparisonMetricTypeRepository _comparisonMetricTypeRepository;
    private readonly IComparisonMetricValueRepository _comparisonMetricValueRepository;
    private readonly IPREntryRepository _prEntryRepository;

    public PRService(
        IPRTypeRepository prTypeRepository,
        IComparisonMetricTypeRepository comparisonMetricTypeRepository,
        IComparisonMetricValueRepository comparisonMetricValueRepository,
        IPREntryRepository prEntryRepository)
    {
        _prTypeRepository = prTypeRepository;
        _comparisonMetricTypeRepository = comparisonMetricTypeRepository;
        _comparisonMetricValueRepository = comparisonMetricValueRepository;
        _prEntryRepository = prEntryRepository;
    }

    public async Task<List<PRType>> GetPRTypesAsync() => await _prTypeRepository.GetAllOrderedAsync();

    public async Task<PRType?> GetPRTypeByIdAsync(int id) => await _prTypeRepository.GetByIdAsync(id);

    public async Task<int> CreatePRTypeAsync(PRType type)
    {
        type.CreatedAt = DateTime.Now;
        return await _prTypeRepository.InsertAsync(type);
    }

    public async Task<int> UpdatePRTypeAsync(PRType type) => await _prTypeRepository.UpdateAsync(type);

    public async Task DeletePRTypeAsync(int id)
    {
        var entries = await _prEntryRepository.GetEntriesForTypeAsync(id);
        foreach (var entry in entries)
        {
            await _prEntryRepository.DeleteAsync(entry);
        }

        await _prTypeRepository.DeleteByIdAsync(id);
    }

    public async Task<List<ComparisonMetricType>> GetComparisonMetricTypesAsync() =>
        await _comparisonMetricTypeRepository.GetAllOrderedAsync();

    public async Task<int> CreateComparisonMetricTypeAsync(ComparisonMetricType type)
    {
        type.CreatedAt = DateTime.Now;
        return await _comparisonMetricTypeRepository.InsertAsync(type);
    }

    public async Task<int> UpdateComparisonMetricTypeAsync(ComparisonMetricType type) =>
        await _comparisonMetricTypeRepository.UpdateAsync(type);

    public async Task DeleteComparisonMetricTypeAsync(int id)
    {
        var values = await _comparisonMetricValueRepository.GetValuesForTypeAsync(id);
        foreach (var value in values)
        {
            await ClearTagFromEntriesAsync(value.Id);
            await _comparisonMetricValueRepository.DeleteAsync(value);
        }

        await _comparisonMetricTypeRepository.DeleteByIdAsync(id);
    }

    public async Task<List<ComparisonMetricValue>> GetComparisonMetricValuesAsync(int comparisonMetricTypeId) =>
        await _comparisonMetricValueRepository.GetValuesForTypeAsync(comparisonMetricTypeId);

    public async Task<int> CreateComparisonMetricValueAsync(ComparisonMetricValue value) =>
        await _comparisonMetricValueRepository.InsertAsync(value);

    public async Task<int> UpdateComparisonMetricValueAsync(ComparisonMetricValue value) =>
        await _comparisonMetricValueRepository.UpdateAsync(value);

    public async Task DeleteComparisonMetricValueAsync(int id)
    {
        await ClearTagFromEntriesAsync(id);
        await _comparisonMetricValueRepository.DeleteByIdAsync(id);
    }

    private async Task ClearTagFromEntriesAsync(int comparisonMetricValueId)
    {
        // Untag rather than delete the entries themselves — losing a comparison tag shouldn't
        // wipe out someone's logged PR history.
        var taggedEntries = await _prEntryRepository.GetAsync(e => e.ComparisonMetricValueId == comparisonMetricValueId);
        foreach (var entry in taggedEntries)
        {
            entry.ComparisonMetricValueId = null;
            await _prEntryRepository.UpdateAsync(entry);
        }
    }

    public async Task<List<PREntry>> GetEntriesForTypeAsync(int prTypeId) =>
        await _prEntryRepository.GetEntriesForTypeAsync(prTypeId);

    public async Task<int> LogEntryAsync(PREntry entry)
    {
        entry.CreatedAt = DateTime.Now;
        return await _prEntryRepository.InsertAsync(entry);
    }

    public async Task DeleteEntryAsync(int entryId) => await _prEntryRepository.DeleteByIdAsync(entryId);

    public async Task<PREntry?> GetBestEntryAsync(int prTypeId)
    {
        var type = await _prTypeRepository.GetByIdAsync(prTypeId);
        var entries = await _prEntryRepository.GetEntriesForTypeAsync(prTypeId);
        if (entries.Count == 0) return null;

        return type is { LowerIsBetter: true }
            ? entries.OrderBy(e => e.Value).First()
            : entries.OrderByDescending(e => e.Value).First();
    }
}
