using System.IO;
using PhotoManager.Application.Catalog;
using PhotoManager.Application.Library;
using PhotoManager.Application.Transfer;
using PhotoManager.Infrastructure.Files;
using PhotoManager.Wpf.Views;

namespace PhotoManager.Tests;

/// <summary>Recortar/copiar/colar na Biblioteca (com área de transferência falsa: nunca toca a área real do Windows) e ordenação por nome.</summary>
[Collection("WpfUi")]
public sealed class LibraryClipboardTests : IDisposable
{
    private readonly TestEnvironment _env = new();
    private readonly FakeClipboard _clipboard = new();
    private readonly LibraryViewModel _library;

    public LibraryClipboardTests()
    {
        var organizer = new TransferOrganizer(_env.Repository, _env.Catalog, metadataReader: new PhotoManager.Infrastructure.Metadata.MetadataExtractorReader(), infoReader: (IPhotoInfoReader)_env.Thumbnails);
        _library = _env.CreateLibrary(organizer);
        _library.FileClipboard = _clipboard;
        _library.AskPasteConflict = (_, _, _) => ConflictPolicy.Skip;
    }

    public void Dispose() => _env.Dispose();

    [Fact]
    public async Task CopyCard_PutsTheFileAndItsSidecarOnTheClipboard()
    {
        var path = _env.CreatePng("src/a.png");
        var sidecar = Path.ChangeExtension(path, ".xmp");
        File.WriteAllText(sidecar, "<x:xmpmeta />");
        await _library.ImportFolderAsync(_env.Photos);
        var card = _library.Photos.Single();

        _library.CopyOrCutCards(card, cut: false);

        Assert.NotNull(_clipboard.Content);
        Assert.False(_clipboard.Content!.Value.Cut);
        Assert.Equal([card.Photo.CurrentPath, Path.GetFullPath(sidecar)], _clipboard.Content.Value.Paths);
    }

    [Fact]
    public async Task PasteCopy_IntoAnotherFolder_CreatesTheFile_AndCatalogsIt()
    {
        var source = _env.CreatePng("src/a.png");
        var destination = Directory.CreateDirectory(Path.Combine(_env.Photos, "dst")).FullName;
        await _library.ImportFolderAsync(_env.Photos);
        _library.CopyOrCutCards(_library.Photos.Single(), cut: false);

        await _library.PasteAsync(destination);

        var copy = Path.Combine(destination, "a.png");
        Assert.True(File.Exists(source), "a cópia não pode apagar o original");
        Assert.True(File.Exists(copy));
        Assert.NotNull(await _env.Repository.FindByPathAsync(copy));
        Assert.Equal(2, _library.Photos.Count);
        Assert.NotNull(_clipboard.Content);                            // copiar não limpa a área de transferência
    }

    [Fact]
    public async Task CutAndPaste_Move_KeepsThePhotoId_AndClearsTheClipboard()
    {
        var source = _env.CreatePng("src/m.png");
        var destination = Directory.CreateDirectory(Path.Combine(_env.Photos, "dst")).FullName;
        await _library.ImportFolderAsync(_env.Photos);
        var id = _library.Photos.Single().Photo.Id;
        _library.CopyOrCutCards(_library.Photos.Single(), cut: true);

        await _library.PasteAsync(destination);

        Assert.False(File.Exists(source));
        Assert.True(File.Exists(Path.Combine(destination, "m.png")));
        var moved = await _env.Repository.FindByPathAsync(Path.Combine(destination, "m.png"));
        Assert.NotNull(moved);
        Assert.Equal(id, moved!.Id);
        Assert.Null(_clipboard.Content);
    }

    [Fact]
    public async Task PasteFolder_CopiesTheWholeFolderIntoTheTarget_AndCatalogsIt()
    {
        var folder = Path.GetDirectoryName(_env.CreatePng("album/p.png"))!;
        var destination = Directory.CreateDirectory(Path.Combine(_env.Photos, "other")).FullName;
        await _library.ImportFolderAsync(_env.Photos);

        _library.CopyOrCutFolder(new FolderNode(folder, "album"), cut: false);
        await _library.PasteAsync(destination);

        var copy = Path.Combine(destination, "album", "p.png");
        Assert.True(File.Exists(copy));
        Assert.NotNull(await _env.Repository.FindByPathAsync(copy));
    }

    [Fact]
    public async Task PasteWithEmptyClipboard_SaysSo_AndChangesNothing()
    {
        var destination = Directory.CreateDirectory(Path.Combine(_env.Photos, "dst")).FullName;
        _env.CreatePng("src/a.png");
        await _library.ImportFolderAsync(_env.Photos);

        await _library.PasteAsync(destination);

        Assert.Contains("Não há", _library.StatusText);
        Assert.Empty(Directory.GetFiles(destination));
    }

    [Fact]
    public async Task SortByName_Ascending_IsCaseInsensitive()
    {
        _env.CreatePng("Beta.png");
        _env.CreatePng("alfa.png");
        _env.CreatePng("gama.png");
        await _library.ImportFolderAsync(_env.Photos);

        _library.SortOption = LibraryViewModel.SortChoices.First(c => c.Value == LibrarySort.Name);
        _library.SortDescending = false;

        Assert.Equal(["alfa.png", "Beta.png", "gama.png"], _library.Photos.Select(c => c.FileName));
    }

    [Fact]
    public async Task SortByName_Descending_ReversesTheSameOrder()
    {
        _env.CreatePng("Beta.png");
        _env.CreatePng("alfa.png");
        _env.CreatePng("gama.png");
        await _library.ImportFolderAsync(_env.Photos);

        _library.SortOption = LibraryViewModel.SortChoices.First(c => c.Value == LibrarySort.Name);
        _library.SortDescending = true;

        Assert.Equal(["gama.png", "Beta.png", "alfa.png"], _library.Photos.Select(c => c.FileName));
    }

    [Theory]
    [InlineData(LibrarySort.DateNewest, LibrarySort.Date, true)]     // formato antigo: mais recentes primeiro
    [InlineData(LibrarySort.DateOldest, LibrarySort.Date, false)]
    public void StoredDateSort_FromTheOldFormat_BecomesFieldPlusDirection(LibrarySort stored, LibrarySort field, bool descending)
    {
        var normalized = (LibraryPreferences.Default with { Sort = stored }).Normalized();
        Assert.Equal(field, normalized.Sort);
        Assert.Equal(descending, normalized.SortDescending);
    }

    [Fact]
    public void StoredNameSort_FromTheOldFormat_StaysAscending()
    {
        var normalized = (LibraryPreferences.Default with { Sort = LibrarySort.Name }).Normalized(legacyFormat: true);
        Assert.Equal(LibrarySort.Name, normalized.Sort);
        Assert.False(normalized.SortDescending);
    }
}
