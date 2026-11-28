using System.IO;
using PhotoManager.Application.Library;
using PhotoManager.Infrastructure.Configuration;
using PhotoManager.Infrastructure.Files;
using PhotoManager.Wpf.Views;

namespace PhotoManager.Tests;

/// <summary>Configurações em memória que contam as gravações (para provar que expandir/recolher tudo grava uma vez só).</summary>
internal sealed class CountingLibrarySettings : ILibrarySettings
{
    public LibraryPreferences Preferences { get; private set; } = LibraryPreferences.Default;
    public Dictionary<string, bool> Folders { get; } = new(StringComparer.OrdinalIgnoreCase);
    public int FolderSaves { get; private set; }
    public LibraryPreferences Load() => Preferences;
    public void Save(LibraryPreferences preferences) => Preferences = preferences;
    public IReadOnlyDictionary<string, bool> LoadFolderExpansion() => new Dictionary<string, bool>(Folders, StringComparer.OrdinalIgnoreCase);
    public void SaveFolderExpansion(IReadOnlyDictionary<string, bool> expansion)
    {
        FolderSaves++;
        Folders.Clear();
        foreach (var pair in expansion) Folders[pair.Key] = pair.Value;
    }
}

/// <summary>Memória da árvore de pastas (sobrevive a recargas e a outra instância da Biblioteca) e "Copiar caminho" (texto puro, sem tocar na área real).</summary>
[Collection("WpfUi")]
public sealed class LibraryFolderMemoryAndPathTests : IDisposable
{
    private readonly TestEnvironment _env = new();
    public void Dispose() => _env.Dispose();

    private static IEnumerable<FolderNode> AllFolders(LibraryViewModel library) => library.Folders.SelectMany(f => f.SelfAndDescendants());
    private FolderNode Folder(LibraryViewModel library, string relative)
    {
        var path = Path.Combine(_env.Photos, relative.Replace('/', Path.DirectorySeparatorChar));
        return AllFolders(library).Single(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<(LibraryViewModel Library, CountingLibrarySettings Settings)> LibraryWithFoldersAsync()
    {
        _env.CreatePng("A/B/deep.png");
        _env.CreatePng("A/x.png");
        _env.CreatePng("Z/y.png");
        var settings = new CountingLibrarySettings();
        var library = _env.CreateLibrary();
        library.Pro = new LibraryProServices(_env.Repository, settings, Export: new ExportService(), Backup: new BackupVerifier());
        await library.ImportFolderAsync(_env.Photos);
        await TestEnvironment.WaitUntilAsync(() => library.Photos.Count == 3);
        return (library, settings);
    }

    [Fact]
    public async Task FolderChoices_SurviveATreeRebuild_AndUntouchedFoldersKeepTheDefault()
    {
        var (library, settings) = await LibraryWithFoldersAsync();
        Assert.False(Folder(library, "A/B").IsExpanded);           // padrão: a partir do 3º nível começa recolhido
        Assert.True(Folder(library, "A").IsExpanded);              // padrão: 1º nível começa expandido

        Folder(library, "A/B").IsExpanded = true;                  // escolha do usuário
        Folder(library, "Z").IsExpanded = false;

        await library.ImportFolderAsync(_env.Photos);              // reconstrói a árvore
        await TestEnvironment.WaitUntilAsync(() => library.Folders.Count > 0);

        Assert.True(Folder(library, "A/B").IsExpanded);
        Assert.False(Folder(library, "Z").IsExpanded);
        Assert.True(Folder(library, "A").IsExpanded);              // nunca mexida: continua no padrão
        Assert.True(settings.Folders[Path.Combine(_env.Photos, "A", "B")]);
        Assert.False(settings.Folders[Path.Combine(_env.Photos, "Z")]);
    }

    [Fact]
    public async Task FolderChoices_SurviveANewLibraryInstance_UsingTheSameSettings()
    {
        var (first, settings) = await LibraryWithFoldersAsync();
        Folder(first, "A/B").IsExpanded = true;
        Folder(first, "Z").IsExpanded = false;

        var second = _env.CreateLibrary();
        second.Pro = new LibraryProServices(_env.Repository, settings, Export: new ExportService(), Backup: new BackupVerifier());
        await TestEnvironment.WaitUntilAsync(() => second.Photos.Count == 3 && second.Folders.Count > 0);

        Assert.True(Folder(second, "A/B").IsExpanded);
        Assert.False(Folder(second, "Z").IsExpanded);
    }

    [Fact]
    public async Task ExpandAndCollapseAll_AreSavedOnce_NotOncePerFolder()
    {
        var (library, settings) = await LibraryWithFoldersAsync();
        var root = library.Folders.First();
        var before = settings.FolderSaves;

        library.SetExpandedRecursive(root, false);
        Assert.Equal(before + 1, settings.FolderSaves);
        Assert.All(AllFolders(library), f => Assert.False(f.IsExpanded));
        Assert.NotEmpty(settings.Folders);
        Assert.All(settings.Folders.Values, expanded => Assert.False(expanded));

        library.SetExpandedRecursive(root, true);
        Assert.Equal(before + 2, settings.FolderSaves);
        Assert.All(AllFolders(library), f => Assert.True(f.IsExpanded));
        Assert.All(settings.Folders.Values, expanded => Assert.True(expanded));
    }

    [Fact]
    public async Task CopyPath_OfOneCard_PutsThePlainPathOnTheTextClipboard()
    {
        var path = _env.CreatePng("solo.png");
        await _env.Catalog.ImportPathsAsync([Path.GetFullPath(path)]);
        var library = _env.CreateLibrary();
        await TestEnvironment.WaitUntilAsync(() => library.Photos.Count == 1);
        string? text = null;
        library.SetClipboardText = value => text = value;

        library.CopyPathsOfCards(library.Photos.Single());

        Assert.Equal(library.Photos.Single().Photo.CurrentPath, text);
        Assert.Contains("Caminho copiado", library.StatusText);
    }

    [Fact]
    public async Task CopyPath_OfASelection_IsOneLinePerPhoto_InGridOrder()
    {
        _env.CreatePng("a.png");
        _env.CreatePng("b.png");
        var library = _env.CreateLibrary();
        await library.ImportFolderAsync(_env.Photos);
        await TestEnvironment.WaitUntilAsync(() => library.Photos.Count == 2);
        string? text = null;
        library.SetClipboardText = value => text = value;
        var first = library.Photos[0];
        var second = library.Photos[1];

        library.UpdateSelection([second, first]);                  // seleção em ordem inversa à da grade
        library.CopyPathsOfCards(first);

        Assert.Equal(string.Join(Environment.NewLine, first.Photo.CurrentPath, second.Photo.CurrentPath), text);
        Assert.Contains("2 caminhos copiados", library.StatusText);
    }

    [Fact]
    public async Task CopyPath_OfAMissingFile_StillCopiesThePath()
    {
        var path = _env.CreatePng("sumiu.png");
        await _env.Catalog.ImportPathsAsync([Path.GetFullPath(path)]);
        var library = _env.CreateLibrary();
        await TestEnvironment.WaitUntilAsync(() => library.Photos.Count == 1);
        File.Delete(path);
        string? text = null;
        library.SetClipboardText = value => text = value;

        library.CopyPathsOfCards(library.Photos.Single());

        Assert.Equal(Path.GetFullPath(path), text);
    }

    [Fact]
    public void CopyPath_OfAFolder_CopiesTheFolderPath()
    {
        var library = _env.CreateLibrary();
        string? text = null;
        library.SetClipboardText = value => text = value;
        var folder = Path.Combine(_env.Photos, "Viagem");

        library.CopyPathOfFolder(new FolderNode(folder, "Viagem"));

        Assert.Equal(folder, text);
    }

    [Fact]
    public void CopyPath_WhenTheWindowsClipboardIsBusy_ShowsAMessageInsteadOfThrowing()
    {
        var library = _env.CreateLibrary();
        library.SetClipboardText = _ => throw new System.Runtime.InteropServices.ExternalException("ocupada");

        library.CopyPathOfFolder(new FolderNode(_env.Photos, "photos"));

        Assert.Contains("ocupada", library.StatusText);
    }

    [Fact]
    public void FolderMemory_CorruptStoredData_IsIgnored_AndTheOtherPreferencesSurvive()
    {
        var previous = Environment.GetEnvironmentVariable("PHOTOMANAGER_ROOT");
        Environment.SetEnvironmentVariable("PHOTOMANAGER_ROOT", Path.Combine(_env.Root, "appdata"));
        try
        {
            var paths = new ApplicationPaths();
            Directory.CreateDirectory(paths.Data);
            File.WriteAllText(Path.Combine(paths.Data, "settings.json"), System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["library.preferences"] = "{\"Sort\":\"Name\",\"SortDescending\":true}",
                ["library.folderExpansion"] = "{ isto não é json",
            }));
            var store = new LibrarySettingsStore(new LocalApplicationConfiguration(paths));

            Assert.Empty(store.LoadFolderExpansion());
            Assert.Equal(LibrarySort.Name, store.Load().Sort);                    // as outras preferências não foram zeradas
            Assert.True(store.Load().SortDescending);

            store.SaveFolderExpansion(new Dictionary<string, bool> { [@"C:\Fotos\Viagem"] = false });
            Assert.False(store.LoadFolderExpansion()[@"c:\fotos\viagem"]);       // o caminho não diferencia maiúsculas
        }
        finally { Environment.SetEnvironmentVariable("PHOTOMANAGER_ROOT", previous); }
    }
}
