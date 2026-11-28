using System.IO;
using PhotoManager.Application.Catalog;
using PhotoManager.Application.Transfer;
using PhotoManager.Wpf.Commands;

namespace PhotoManager.Wpf.Views;

/// <summary>Recortar, copiar e colar ARQUIVOS e PASTAS (Ctrl+X/C/V): a mesma área de transferência do Explorer, nos dois sentidos.</summary>
public sealed partial class LibraryViewModel
{
    private bool _canPaste;
    private bool _pasteInProgress;

    /// <summary>Área de transferência de arquivos (formato do Explorer). Substituível nos testes.</summary>
    public IFileClipboard FileClipboard { get; set; } = new WpfFileClipboard();

    /// <summary>Nomes repetidos no destino: a regra escolhida vale para todos. Nulo = cancelar. Substituível nos testes.</summary>
    public Func<int, string, bool, ConflictPolicy?> AskPasteConflict { get; set; } = (count, example, move) => ConflictDialog.Ask(WpfTransferDialogs.Owner(), count, example, move);

    /// <summary>Há algo copiado/recortado (aqui ou no Explorer) e o serviço de transferência está disponível. Atualizado ao abrir um menu.</summary>
    public bool CanPaste
    {
        get => _canPaste;
        private set
        {
            if (_canPaste == value) return;
            _canPaste = value;
            OnPropertyChanged();
            PasteCardCommand?.RaiseCanExecuteChanged();
            PasteFolderCommand?.RaiseCanExecuteChanged();
        }
    }

    public RelayCommand CutCardCommand { get; private set; } = null!;
    public RelayCommand CopyCardCommand { get; private set; } = null!;
    public RelayCommand PasteCardCommand { get; private set; } = null!;
    public RelayCommand CutFolderCommand { get; private set; } = null!;
    public RelayCommand CopyFolderCommand { get; private set; } = null!;
    public RelayCommand PasteFolderCommand { get; private set; } = null!;
    public RelayCommand CopyPathCardCommand { get; private set; } = null!;
    public RelayCommand CopyPathFolderCommand { get; private set; } = null!;

    /// <summary>Texto da área de transferência (caminhos, sem aspas). Substituível nos testes: testes nunca tocam a área real.</summary>
    public Action<string> SetClipboardText { get; set; } = text => System.Windows.Clipboard.SetText(text);

    private void InitClipboardCommands()
    {
        CopyPathCardCommand = new RelayCommand(parameter => { if (parameter is PhotoCardViewModel card) CopyPathsOfCards(card); });
        CopyPathFolderCommand = new RelayCommand(parameter => { if (parameter is FolderNode node) CopyPathOfFolder(node); });
        CutCardCommand = new RelayCommand(parameter => { if (parameter is PhotoCardViewModel card) CopyOrCutCards(card, cut: true); });
        CopyCardCommand = new RelayCommand(parameter => { if (parameter is PhotoCardViewModel card) CopyOrCutCards(card, cut: false); });
        PasteCardCommand = new RelayCommand(parameter => { if (parameter is PhotoCardViewModel card) _ = PasteAsync(card.FolderPath); }, _ => CanPaste);
        CutFolderCommand = new RelayCommand(parameter => { if (parameter is FolderNode node) CopyOrCutFolder(node, cut: true); });
        CopyFolderCommand = new RelayCommand(parameter => { if (parameter is FolderNode node) CopyOrCutFolder(node, cut: false); });
        PasteFolderCommand = new RelayCommand(parameter => { if (parameter is FolderNode node) _ = PasteAsync(node.Path); }, _ => CanPaste);
    }

    /// <summary>Atualiza "Colar" dos menus: chamado quando o menu de uma miniatura ou de uma pasta é aberto.</summary>
    public void UpdatePasteAvailability() => CanPaste = _organizer is not null && FileClipboard.GetFiles() is not null;

    /// <summary>Botão direito numa miniatura: a seleção inteira se ela faz parte dela. Ausentes ficam de fora.</summary>
    public void CopyOrCutCards(PhotoCardViewModel card, bool cut) => CopyOrCutFiles(ContextTargets(card), cut);

    /// <summary>
    /// "Copiar caminho" do menu da miniatura: caminho completo em texto, uma linha por foto, na ordem da grade.
    /// Vale para a seleção quando a miniatura faz parte dela. Ausentes entram (o caminho continua útil).
    /// </summary>
    public void CopyPathsOfCards(PhotoCardViewModel card)
    {
        var paths = ContextTargets(card).OrderBy(c => Photos.IndexOf(c)).Select(c => c.Photo.CurrentPath).ToList();
        CopyPathText(paths);
    }

    /// <summary>"Copiar caminho" do menu da pasta.</summary>
    public void CopyPathOfFolder(FolderNode node) => CopyPathText([node.Path]);

    private void CopyPathText(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0) return;
        try
        {
            SetClipboardText(string.Join(Environment.NewLine, paths));
            StatusText = paths.Count == 1 ? "Caminho copiado para a área de transferência." : $"{paths.Count} caminhos copiados para a área de transferência.";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            StatusText = "Não foi possível copiar o caminho: a área de transferência está ocupada por outro programa. Tente de novo.";
        }
    }

    /// <summary>Ctrl+C / Ctrl+X na grade: a seleção (ou a foto aberta, se não há seleção).</summary>
    public void CopyOrCutSelection(bool cut)
    {
        if (SelectedCards.Count > 0) CopyOrCutFiles(SelectedCards, cut);
        else if (SelectedPhoto is { } photo) CopyOrCutFiles([photo], cut);
    }

    private void CopyOrCutFiles(IEnumerable<PhotoCardViewModel> cards, bool cut)
    {
        var files = cards.Where(c => !c.IsMissing).ToList();
        if (files.Count == 0) { StatusText = cut ? "Nenhum arquivo disponível para recortar." : "Nenhum arquivo disponível para copiar."; return; }
        FileClipboard.SetFiles(PathsWithSidecars(files), cut);
        UpdatePasteAvailability();
        StatusText = $"{files.Count} arquivo(s) {(cut ? "recortado(s)" : "copiado(s)")}. Ctrl+V cola numa pasta aqui ou no Explorer.";
    }

    /// <summary>Recortar/copiar uma pasta do menu ou do teclado (Ctrl+X/C com a pasta selecionada na árvore).</summary>
    public void CopyOrCutFolder(FolderNode node, bool cut)
    {
        if (!DirectoryExists(node.Path)) { StatusText = "A pasta não existe mais. Use “Atualizar” para marcar os arquivos como ausentes."; return; }
        FileClipboard.SetFiles([node.Path], cut);
        UpdatePasteAvailability();
        StatusText = $"Pasta “{node.Label}” {(cut ? "recortada" : "copiada")}. Use Ctrl+V ou Colar numa pasta.";
    }

    /// <summary>Ctrl+V na grade: cola na pasta do filtro atual; sem filtro de pasta, na pasta da foto selecionada.</summary>
    public Task PasteIntoCurrentFolderAsync()
    {
        if (!string.IsNullOrEmpty(_folderFilter)) return PasteAsync(_folderFilter);
        if (SelectedPhoto is { } photo) return PasteAsync(photo.FolderPath);
        StatusText = "Escolha uma pasta ou uma foto para colar.";
        return Task.CompletedTask;
    }

    /// <summary>
    /// Cola na pasta indicada o que foi copiado ou recortado (aqui ou no Explorer). Colar na mesma pasta cria cópias numeradas;
    /// recortar só limpa a área de transferência quando tudo deu certo.
    /// </summary>
    public async Task PasteAsync(string destinationFolder)
    {
        if (_organizer is null) { StatusText = "Colar indisponível: o serviço de transferência não foi carregado."; return; }
        if (IsRefreshing) { StatusText = "Aguarde a atualização terminar antes de colar."; return; }
        if (IsBusy) { StatusText = "Aguarde a operação atual terminar antes de colar."; return; }
        if (FileClipboard.GetFiles() is not { } clip) { StatusText = "Não há arquivos ou pastas copiados para colar."; UpdatePasteAvailability(); return; }
        if (!DirectoryExists(destinationFolder)) { StatusText = "A pasta de destino não existe mais."; return; }

        var sources = TransferConflicts.Normalize(clip.Paths, destinationFolder, clip.Cut)
            .Where(s => File.Exists(s) || Directory.Exists(s)).ToList();
        if (sources.Count == 0) { StatusText = clip.Cut ? "Nada a mover: os itens já estão nesta pasta." : "Nada a colar: não dá para colar uma pasta dentro dela mesma, ou os itens não existem mais."; return; }

        // Conflitos: perguntados uma única vez (copiar para a própria pasta não é conflito: vira cópia numerada).
        var conflicts = TransferConflicts.Find(sources.Where(s => !IsDirectChildOf(s, destinationFolder)), destinationFolder, p => File.Exists(p) || Directory.Exists(p));
        var policy = ConflictPolicy.Skip;
        if (conflicts.Count > 0)
        {
            if (AskPasteConflict(conflicts.Count, Path.GetFileName(conflicts[0]), clip.Cut) is not { } chosen) { StatusText = "Colagem cancelada."; return; }
            policy = chosen;
        }

        _pasteInProgress = true;
        IsBusy = true;
        SuspendVideoPlayback();
        var verb = clip.Cut ? "Movendo" : "Copiando";
        var progress = new Progress<TransferProgress>(p => StatusText = $"{verb} {p.FilesDone} de {p.FilesTotal} · {Path.GetFileName(p.CurrentFile)}");
        string message;
        try
        {
            var result = await _organizer.TransferAsync(new TransferRequest(sources, destinationFolder, clip.Cut, policy), progress);
            // Cataloga o que chegou à pasta nova (o que já estava no catálogo é pulado pelo próprio importador).
            var arrived = result.Created.Concat(result.Moves.Select(m => m.To)).Where(p => File.Exists(p) || Directory.Exists(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var imported = arrived.Count > 0 ? await Task.Run(() => _catalog.ImportPathsAsync(arrived)) : null;
            await ReloadAsync();

            message = $"{result.Files} arquivo(s) {(clip.Cut ? "movido(s)" : "copiado(s)")}"
                + (result.Skipped > 0 ? $", {result.Skipped} já existiam (mantidos)" : string.Empty)
                + (result.Failed.Count > 0 ? $", {result.Failed.Count} com erro ({result.Failed[0].Error})" : string.Empty)
                + (result.Cancelled ? " — cancelado" : string.Empty) + ".";
            if (imported is { Imported: > 0 }) message += $" {imported.Imported} novo(s) no catálogo.";
            if (clip.Cut && !result.Cancelled && result.Failed.Count == 0 && result.Skipped == 0) FileClipboard.Clear();
            UpdatePasteAvailability();
        }
        catch (OperationCanceledException) { await TryReloadAsync(); message = "Colagem cancelada."; }
        catch (Exception ex) { await TryReloadAsync(); message = $"Não foi possível colar: {ex.Message}"; }
        finally
        {
            _pasteInProgress = false;
            IsBusy = false;
            ResumeVideoPlayback();
        }
        StatusText = message;
    }

    /// <summary>Caminhos dos cartões + o .xmp de cada um (quando existe): o sidecar vai junto, como na transferência.</summary>
    private static List<string> PathsWithSidecars(IEnumerable<PhotoCardViewModel> cards)
    {
        var paths = new List<string>();
        foreach (var card in cards)
        {
            var path = card.Photo.CurrentPath;
            paths.Add(path);
            if (XmpSidecar.UsesSidecar(path) && File.Exists(XmpSidecar.PathFor(path))) paths.Add(XmpSidecar.PathFor(path));
        }
        return paths;
    }

    private static bool IsDirectChildOf(string path, string folder) =>
        string.Equals(Path.GetDirectoryName(path)?.TrimEnd('\\'), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
}
