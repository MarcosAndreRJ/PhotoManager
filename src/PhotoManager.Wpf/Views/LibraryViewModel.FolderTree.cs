using PhotoManager.Application.Library;

namespace PhotoManager.Wpf.Views;

/// <summary>
/// Memória da árvore de pastas: o que o usuário expandiu ou recolheu fica guardado pelo caminho completo (e sobrevive a recargas, filtros e reinícios).
/// Pastas nunca mexidas seguem o padrão. Expansão automática (ex.: arrastar sobre uma pasta) não é gravada como escolha.
/// </summary>
public sealed partial class LibraryViewModel
{
    private bool _batchingFolderSave;

    /// <summary>Carrega as escolhas salvas (chamado ao ligar os serviços "pró", antes de montar a árvore).</summary>
    private void LoadFolderExpansionFrom(ILibrarySettings settings)
    {
        _folderExpansion.Clear();
        foreach (var (path, expanded) in settings.LoadFolderExpansion()) _folderExpansion[path] = expanded;
    }

    /// <summary>Chamado quando o usuário (ou o código, fora da expansão automática) muda uma pasta.</summary>
    private void RememberFolderExpansion(FolderNode node)
    {
        _folderExpansion[node.Path] = node.IsExpanded;
        if (!_batchingFolderSave) SaveFolderExpansion();
    }

    private void SaveFolderExpansion()
    {
        if (_pro?.Settings is not { } settings) return;
        settings.SaveFolderExpansion(new Dictionary<string, bool>(_folderExpansion, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Expandir/recolher tudo: muda a árvore inteira e grava uma única vez (não uma por pasta).</summary>
    private void SetFolderExpandedRecursive(FolderNode root, bool expanded)
    {
        _batchingFolderSave = true;
        try { foreach (var item in root.SelfAndDescendants()) item.IsExpanded = expanded; }
        finally { _batchingFolderSave = false; }
        SaveFolderExpansion();
    }
}
