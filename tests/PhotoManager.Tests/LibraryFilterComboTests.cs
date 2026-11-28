using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PhotoManager.Application.Library;
using PhotoManager.Infrastructure.Files;
using PhotoManager.Wpf.Views;

namespace PhotoManager.Tests;

/// <summary>
/// Regressão: as caixas Categoria, Tag e Coleção da barra de filtros precisam MOSTRAR o texto ("Todas"/"Qualquer") depois de
/// recargas, seleção de foto, troca de pasta e limpeza de filtros. Confere o que a caixa fechada exibe (SelectionBoxItem), na tela real.
/// </summary>
[Collection("WpfUi")]
public sealed class LibraryFilterComboTests : IDisposable
{
    private readonly TestEnvironment _env = new();
    public void Dispose() => _env.Dispose();

    [Fact]
    public async Task FilterCombos_ShowTheirText_AfterReloadSelectionFolderAndClear()
    {
        _env.CreatePng("Viagem/a.png");
        _env.CreatePng("Viagem/b.png");
        _env.CreatePng("raiz.png");
        var library = _env.CreateLibrary();
        library.Pro = new LibraryProServices(_env.Repository, new CountingLibrarySettings(), Export: new ExportService(), Backup: new BackupVerifier());
        await library.ImportFolderAsync(_env.Photos);
        await TestEnvironment.WaitUntilAsync(() => library.Photos.Count == 3);
        var root = _env.Photos;
        var report = "";

        RunSta(() =>
        {
            EnsureResources();
            var view = new LibraryView { DataContext = library };
            var window = new Window { Content = view, Width = 1100, Height = 800 };
            window.Show();
            Pump(500);

            void Check(string step)
            {
                window.UpdateLayout();
                var combos = Combos(view, library);
                report += $"{step}: categoria={combos["Categoria"].SelectionBoxItem ?? "NULL"} tag={combos["Tag"].SelectionBoxItem ?? "NULL"} colecao={combos["Coleção"].SelectionBoxItem ?? "NULL"}\n";
                foreach (var (name, combo) in combos)
                    report += $"   {name}: selected={combo.SelectedItem ?? "NULL"} index={combo.SelectedIndex} items={combo.Items.Count} vm=[{string.Join(",", ItemsOf(combo))}]\n";
                report += $"   vm: categoryChoice={library.CategoryChoice} tagChoice={library.TagChoice} collectionChoice={library.CollectionChoice}\n";
            }

            Check("inicio");
            library.UpdateSelection([library.Photos[0]]);
            Pump(300);
            Check("foto-selecionada");
            Run(library.ImportFolderAsync(root));
            Check("recarga");
            library.SelectFolderCommand.Execute(library.Folders.First());
            Pump(300);
            Check("pasta");
            library.ClearFiltersCommand.Execute(null);
            Pump(300);
            Check("limpou-filtros");
            window.Close();

            void Run(Task task)
            {
                var guard = 0;
                while (!task.IsCompleted && guard++ < 200) Pump(50);
            }
        });

        var summary = report.Split('\n').Where(line => line.Length > 0 && !line.StartsWith(' ')).ToList();
        Assert.Equal(
            ["inicio: categoria=Todas tag=Todas colecao=Qualquer", "foto-selecionada: categoria=Todas tag=Todas colecao=Qualquer",
             "recarga: categoria=Todas tag=Todas colecao=Qualquer", "pasta: categoria=Todas tag=Todas colecao=Qualquer", "limpou-filtros: categoria=Todas tag=Todas colecao=Qualquer"],
            summary);
    }

    /// <summary>As três caixas da barra de filtros, achadas pelo ItemsSource (a ligação com a ViewModel).</summary>
    private static Dictionary<string, ComboBox> Combos(LibraryView view, LibraryViewModel library)
    {
        var all = Descendants<ComboBox>(view).ToList();
        ComboBox Find(object source) => all.Single(c => ReferenceEquals(c.ItemsSource, source));
        return new()
        {
            ["Categoria"] = Find(library.CategoryChoices),
            ["Tag"] = Find(library.TagChoices),
            ["Coleção"] = Find(library.CollectionChoices),
        };
    }

    private static IEnumerable<string> ItemsOf(ComboBox combo) => combo.Items.Cast<object>().Select(item => $"'{item}'");

    private static void RunSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            try { action(); } catch (Exception ex) { failure = ex; } finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null) throw new InvalidOperationException(failure.ToString(), failure);
    }

    private static void Pump(int ms)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }

    private static void EnsureResources()
    {
        var app = System.Windows.Application.Current ?? new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        if (app.Resources.MergedDictionaries.Count == 0)
            foreach (var name in new[] { "Colors", "Typography", "Buttons", "Inputs", "Cards", "Tabs", "Tree" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"pack://application:,,,/PhotoManager;component/Themes/{name}.xaml") });
        if (!app.Resources.Contains("BooleanToVisibilityConverter")) app.Resources.Add("BooleanToVisibilityConverter", new BooleanToVisibilityConverter());
    }
}
