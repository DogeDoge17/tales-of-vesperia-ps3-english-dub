using System; using System.IO; using System.Linq; using System.Threading.Tasks;
using Avalonia; using Avalonia.Controls; using Avalonia.Controls.ApplicationLifetimes; using Avalonia.Input; using Avalonia.Interactivity; using Avalonia.Markup.Xaml; using Avalonia.Media; using Avalonia.Platform.Storage; using Avalonia.Threading;

namespace VesperiaDub;

public partial class App : Application {
    public override void Initialize() { AvaloniaXamlLoader.Load(this); }
    public override void OnFrameworkInitializationCompleted() { if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d) d.MainWindow = new MainWindow(); base.OnFrameworkInitializationCompleted(); }

    [STAThread] static int Main(string[] a) {
        if (a.Length == 4 && a[0] == "/install" || a.Length == 3 && a[0] == "/restore") {      // no window: /install <PS3 game> <Data64> <log.txt>, /restore <PS3 game> <log.txt>
            using var w = new StreamWriter(a[^1]);
            try { var p = new Parche(w.WriteLine, delegate { }); if (a[0] == "/install") p.Instalar(a[1], a[2]); else p.Restaurar(a[1]); return 0; } catch (Exception e) { w.WriteLine("ERROR: " + e.Message); return 1; }
        }
        return AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(a);
    }
}

public partial class MainWindow : Window {
    bool busy;
    public MainWindow() {
        InitializeComponent();
        var v = typeof(App).Assembly.GetName().Version!.ToString(2); Title = "Tales of Vesperia PS3 - English Dub v" + v; VersionText.Text = "Version " + v;
        foreach (var box in new[] { Folder, Steam }) { DragDrop.SetAllowDrop(box, true); box.AddHandler(DragDrop.DropEvent, (_, e) => { if (e.DataTransfer.TryGetFiles()?.FirstOrDefault()?.TryGetLocalPath() is { } f) { box.Text = f; e.Handled = true; } }); }
        Closing += (_, e) => { if (busy) { e.Cancel = true; Say("Please wait until it finishes.", false); } };
    }
    void Say(string s, bool error) { Status.Text = s; Status.Foreground = error ? Brushes.LightSalmon : Brushes.White; }
    void Add(string s) { Dispatcher.UIThread.Post(() => { Log.Text += s + "\n"; Log.CaretIndex = Log.Text.Length; }); }
    async Task Pick(TextBox box, string title) { var d = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title }); if (d.FirstOrDefault()?.TryGetLocalPath() is { } p) box.Text = p; }
    async void OnBrowse(object? s, RoutedEventArgs e) { await Pick(Folder, "Choose the folder that contains PS3_GAME"); }
    async void OnBrowseSteam(object? s, RoutedEventArgs e) { await Pick(Steam, "Choose the Data64 folder of the Definitive Edition"); }
    void OnInstall(object? s, RoutedEventArgs e) { Run(true); }
    void OnRemove(object? s, RoutedEventArgs e) { Run(false); }
    async void Run(bool install) {
        string folder = Folder.Text ?? "", steam = Steam.Text ?? "";
        if (folder.Trim() == "") { Say("Choose the PS3 game folder first.", true); return; }
        if (install && steam.Trim() == "") { Say("Choose the Data64 folder first.", true); return; }
        Log.Text = ""; Bar.Value = 0; Busy(true); Say("Working...", false); string? error = null;
        try { var p = new Parche(Add, v => Dispatcher.UIThread.Post(() => Bar.Value = v)); await Task.Run(() => { if (install) p.Instalar(folder, steam); else p.Restaurar(folder); }); }
        catch (Exception x) { error = x.Message; Add("\nERROR: " + error); }
        Busy(false); Say(error != null ? "It did not work. See the message above." : install ? "The English dub is installed." : "The game is back to how it was.", error != null);
    }
    void Busy(bool b) { busy = b; Folder.IsEnabled = Browse.IsEnabled = Steam.IsEnabled = BrowseSteam.IsEnabled = Install.IsEnabled = Remove.IsEnabled = !b; }
}
