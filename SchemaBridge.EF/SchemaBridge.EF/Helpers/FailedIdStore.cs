using System.Text.Json;
using SchemaBridge.EF.Helpers.Models;

namespace SchemaBridge.EF.Helpers;

/// <summary>
/// Stores failed record identifiers and related errors in a JSON file.
/// </summary>
public class FailedIdStore<TId>
{
    /// <summary>
    /// Returns all failed items with their error messages.
    /// </summary>
    public IReadOnlyList<FailedItem<TId>> GetAll() => _items;

    /// <summary>
    /// Returns the identifiers of all failed records.
    /// </summary>
    public TId[] GetIds() => _items.Select(i => i.Id).ToArray();

    private readonly string _filePath;
    private readonly List<FailedItem<TId>> _items;

    /// <summary>
    /// Initializes the store and loads previously saved failure data from a file if it exists.
    /// </summary>
    public FailedIdStore(string fileName)
    {
        var basePath = AppContext.BaseDirectory;
        _filePath = Path.Combine(basePath, fileName);
        _items = File.Exists(_filePath)
            ? LoadFromFile(_filePath)
            : new List<FailedItem<TId>>();
    }

    /// <summary>
    /// Adds a failed record with the given error message.
    /// </summary>
    public void Add(TId id, string error)
    {
        _items.Add(new FailedItem<TId> { Id = id, Error = error });
        SaveToFile();
    }

    /// <summary>
    /// Adds multiple failed record identifiers for a single error message.
    /// </summary>
    public void AddRange(IEnumerable<TId> failedIds, string error)
    {
        var failedItems = failedIds.Select(id => new FailedItem<TId>
        {
            Id = id,
            Error = error
        });
        _items.AddRange(failedItems);
        SaveToFile();
    }

    /// <summary>
    /// Removes all stored failures.
    /// </summary>
    public void Clear()
    {
        _items.Clear();
        SaveToFile();
    }

    private void SaveToFile()
    {
        var json = JsonSerializer.Serialize(_items, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }

    private static List<FailedItem<TId>> LoadFromFile(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<FailedItem<TId>>>(json) ?? new List<FailedItem<TId>>();
        }
        catch
        {
            return new List<FailedItem<TId>>();
        }
    }
}