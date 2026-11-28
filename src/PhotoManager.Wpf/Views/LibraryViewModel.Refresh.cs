using PhotoManager.Wpf.Commands;

namespace PhotoManager.Wpf.Views;

/// <summary>Atualização de pastas em segundo plano: estado do aviso (com Cancelar), botão "Atualizar ▾" e o bloqueio das operações que mexem no disco.</summary>
public sealed partial class LibraryViewModel
{
    private bool _isRefreshing;
    private string _refreshText = string.Empty;
    private string _refreshFolderName = string.Empty;
    private CancellationTokenSource? _refreshCts;

    /// <summary>Uma atualização roda em segundo plano: dá para navegar, mas as operações em arquivos esperam.</summary>
    public bool IsRefreshing
    {
        get => _isRefreshing;
        private set
        {
            if (_isRefreshing == value) return;
            _isRefreshing = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanRefreshFolders));
            RefreshFolderCommand?.RaiseCanExecuteChanged();
            RefreshFoldersCommand?.RaiseCanExecuteChanged();
            RefreshCurrentFolderCommand?.RaiseCanExecuteChanged();
            CancelRefreshCommand?.RaiseCanExecuteChanged();
        }
    }

    /// <summary>Os botões de atualizar ficam desligados enquanto a atualização roda.</summary>
    public bool CanRefreshFolders => !IsRefreshing;

    /// <summary>Texto do aviso: "Atualizando… N arquivos, M novos".</summary>
    public string RefreshText { get => _refreshText; private set { if (_refreshText == value) return; _refreshText = value; OnPropertyChanged(); } }

    /// <summary>Pasta (ou "todas as pastas") que o aviso mostra ao lado do texto.</summary>
    public string RefreshFolderName { get => _refreshFolderName; private set { if (_refreshFolderName == value) return; _refreshFolderName = value; OnPropertyChanged(); } }

    public bool HasFolderFilter => !string.IsNullOrEmpty(_folderFilter);
    public RelayCommand RefreshCurrentFolderCommand { get; private set; } = null!;
    public RelayCommand CancelRefreshCommand { get; private set; } = null!;

    private void InitRefreshCommands()
    {
        RefreshCurrentFolderCommand = new RelayCommand(_ => _ = RefreshFolderAsync(_folderFilter), _ => !IsRefreshing && HasFolderFilter);
        CancelRefreshCommand = new RelayCommand(_ => _refreshCts?.Cancel(), _ => IsRefreshing);
    }

    /// <summary>Operação que mexe em arquivos ou pastas não roda durante a atualização: a lista ainda está sendo conferida com o disco.</summary>
    private bool RefuseWhileRefreshing()
    {
        if (!IsRefreshing) return false;
        StatusText = "Aguarde a atualização terminar (ou clique em Cancelar no aviso) antes de mexer nos arquivos.";
        return true;
    }
}
