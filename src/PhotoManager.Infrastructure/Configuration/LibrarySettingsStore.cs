using System.Text.Json;
using System.Text.Json.Serialization;
using PhotoManager.Application.Library;

namespace PhotoManager.Infrastructure.Configuration;

/// <summary>Preferências da Biblioteca (ordenação, grade, tema, predefinições de exportação, IA, mapa) numa chave do settings.json.</summary>
public sealed class LibrarySettingsStore(LocalApplicationConfiguration configuration) : ILibrarySettings
{
    private const string Key = "library.preferences";
    private static readonly JsonSerializerOptions Options = new() { Converters = { new JsonStringEnumConverter() } };

    public LibraryPreferences Load()
    {
        try
        {
            if (configuration.Get(Key) is not { Length: > 0 } json) return LibraryPreferences.Default;
            var preferences = JsonSerializer.Deserialize<LibraryPreferences>(json, Options) ?? LibraryPreferences.Default;
            // Preferência gravada antes da direção existir (sem "SortDescending") ganha a direção que ela já tinha.
            return preferences.Normalized(legacyFormat: !json.Contains("\"SortDescending\"", StringComparison.Ordinal));
        }
        catch (JsonException) { return LibraryPreferences.Default; }
    }

    public void Save(LibraryPreferences preferences)
    {
        try { configuration.Set(Key, JsonSerializer.Serialize(preferences, Options)); }
        catch (IOException) { }
    }

    /// <summary>Chave separada das preferências: um dado corrompido aqui não zera as outras preferências da Biblioteca.</summary>
    private const string FolderKey = "library.folderExpansion";

    public IReadOnlyDictionary<string, bool> LoadFolderExpansion()
    {
        var result = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (configuration.Get(FolderKey) is not { Length: > 0 } json) return result;
            var stored = JsonSerializer.Deserialize<Dictionary<string, bool>>(json);
            if (stored is null) return result;
            foreach (var (path, expanded) in stored)
                if (!string.IsNullOrWhiteSpace(path)) result[path] = expanded;     // caminhos diferentes só por maiúsculas: fica um
        }
        catch (JsonException) { result.Clear(); }
        return result;
    }

    public void SaveFolderExpansion(IReadOnlyDictionary<string, bool> expansion)
    {
        try { configuration.Set(FolderKey, JsonSerializer.Serialize(expansion.ToDictionary(pair => pair.Key, pair => pair.Value))); }
        catch (IOException) { }
    }
}
