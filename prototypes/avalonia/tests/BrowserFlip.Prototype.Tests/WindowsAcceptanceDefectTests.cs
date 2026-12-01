using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BrowserFlip.UI;
using BrowserFlip.UI.Localization;
using BrowserFlip.UI.ViewModels;
using BrowserFlip.UI.Views;

namespace BrowserFlip.Prototype.Tests;

/// <summary>
/// Regression tests for the Owner's Windows physical acceptance findings.
/// <list type="bullet">
///   <item><description>WIN-D01: the windows, taskbar and EXE showed Avalonia's logo, not the product's icon.</description></item>
///   <item><description>WIN-D02: the notification area showed a downscaled 64 px PNG, not the WPF product's icon.</description></item>
///   <item><description>WIN-D03: with six browsers the list had to be scrolled at the default window size.</description></item>
/// </list>
/// The headless platform has no shell, so what Windows finally draws is checked on the real
/// desktop; these pin the decisions that produce it.
/// </summary>
[Collection(SerialUiCulture.Name)]
public class WindowsAcceptanceDefectTests
{
    [Fact]
    public void Windows_takes_the_tray_icon_from_the_products_ico_and_other_platforms_keep_the_png()
    {
        Assert.Equal(App.WindowsProductIconUri, App.TrayIconAsset(isWindows: true));
        Assert.EndsWith(".ico", App.TrayIconAsset(isWindows: true).AbsolutePath, StringComparison.Ordinal);

        // macOS and Linux were accepted with the PNG; this change must not reach them.
        Assert.Equal(App.BitmapProductIconUri, App.TrayIconAsset(isWindows: false));
    }

    [AvaloniaFact]
    public void The_embedded_ico_is_byte_for_byte_the_one_the_WPF_product_ships()
    {
        using var embedded = AssetLoader.Open(App.WindowsProductIconUri);
        using var copy = new MemoryStream();
        embedded.CopyTo(copy);

        var shipped = File.ReadAllBytes(FindRepositoryFile("assets", "icon", "browserflip.ico"));
        Assert.Equal(shipped, copy.ToArray());

        // ICONDIR: reserved 0, type 1 (icon), and the small sizes the notification area uses.
        var bytes = copy.ToArray();
        Assert.Equal(0, BitConverter.ToUInt16(bytes, 0));
        Assert.Equal(1, BitConverter.ToUInt16(bytes, 2));
        var sizes = Enumerable.Range(0, BitConverter.ToUInt16(bytes, 4))
            .Select(i => bytes[6 + (16 * i)] is 0 ? 256 : bytes[6 + (16 * i)])
            .ToHashSet();
        Assert.Superset(new HashSet<int> { 16, 20, 24, 32, 48, 256 }, sizes);
    }

    [AvaloniaFact]
    public void Both_icon_assets_load_as_window_icons()
    {
        foreach (var asset in new[] { App.WindowsProductIconUri, App.BitmapProductIconUri })
        {
            using var stream = AssetLoader.Open(asset);
            Assert.NotNull(new WindowIcon(stream));
        }
    }

    [AvaloniaFact]
    public void The_window_icon_style_reaches_every_window_type_not_only_the_exact_Window()
    {
        using var stream = AssetLoader.Open(App.WindowsProductIconUri);
        var icon = new WindowIcon(stream);
        // The product's windows are all subclasses of Window: the style has to reach them, not
        // only a plain Window.
        Window[] windows = [new Window(), new DerivedWindow()];
        try
        {
            foreach (var window in windows)
            {
                // A style has one owner; the application adds exactly one to App.Styles.
                window.Styles.Add(App.WindowIconStyle(icon));
                window.Show();
                Assert.Same(icon, window.Icon);
            }
        }
        finally
        {
            foreach (var window in windows)
            {
                window.Close();
            }
        }
    }

    [Fact]
    public void Application_startup_installs_the_window_icon_style_before_the_first_window()
    {
        // The headless test app has no desktop lifetime, so OnFrameworkInitializationCompleted's
        // desktop branch never runs here. Pin the call and its order instead of trusting it.
        var source = File.ReadAllText(FindRepositoryFile(
            "prototypes", "avalonia", "src", "BrowserFlip.UI", "App.axaml.cs"));
        var call = source.IndexOf("ApplyWindowsProductIcon();", StringComparison.Ordinal);
        var firstWindow = source.IndexOf("new MainWindow()", StringComparison.Ordinal);
        Assert.True(call > 0, "ApplyWindowsProductIcon() is no longer called");
        Assert.True(call < firstWindow, "the icon style must be installed before the main window is created");
        Assert.Contains("LoadIcon(TrayIconAsset(OperatingSystem.IsWindows()))", source, StringComparison.Ordinal);
    }

    [Fact]
    public void The_Windows_EXE_embeds_the_products_icon()
    {
        var project = File.ReadAllText(FindRepositoryFile(
            "prototypes", "avalonia", "src", "BrowserFlip.Prototype.Desktop", "BrowserFlip.Prototype.Desktop.csproj"));
        Assert.Contains(@"<ApplicationIcon>..\..\..\..\assets\icon\browserflip.ico</ApplicationIcon>", project, StringComparison.Ordinal);
    }

    [AvaloniaTheory]
    [InlineData("en")]
    [InlineData("ja")]
    [InlineData("zh-CN")]
    public async Task Six_browsers_fit_without_scrolling_at_the_default_size(string language)
    {
        MainWindow? window = null;
        try
        {
            // Real-world footer, not the easy one: a Windows-length settings path, and a status
            // message already showing - it appears after the first "set default" and stays.
            var model = SixBrowserModel();
            model.Language = language;
            await model.SetDefaultAsync(
                model.Browsers.Single(b => b.DisplayName == "Mozilla Firefox"), TestContext.Current.CancellationToken);
            Assert.False(string.IsNullOrEmpty(model.StatusMessage));
            window = new MainWindow { DataContext = model };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var list = window.FindControl<ItemsControl>("BrowserList")!;
            Assert.Equal(6, list.ItemCount);
            var scroller = list.FindAncestorOfType<ScrollViewer>()!;

            // The fix is compaction, not a taller window: the laid-out client area must stay at
            // the original default (a later SizeToContent would change this, not Window.Height).
            Assert.True(window.ClientSize.Height <= 620, $"default height grew to {window.ClientSize.Height}");

            var fits = scroller.Extent.Height <= scroller.Viewport.Height;
            var measured = $"{language}: the list needs {scroller.Extent.Height:F0} px but has {scroller.Viewport.Height:F0} px";

            // WIN-D03 is a Windows requirement, and the layout is measured with the host's fonts.
            // macOS's Japanese fallback font (Hiragino) has taller lines, so there "ja" can still
            // need to scroll (CI, 2026-12-01: 336 px vs 301 px). That is a macOS residual recorded
            // in docs/r3-r4-outcome.md §11.6, not a pass: it is reported as SKIPPED with the
            // measurement instead of being asserted away.
            if (!fits && OperatingSystem.IsMacOS())
            {
                Assert.Skip($"macOS residual (not WIN-D03): {measured}");
            }

            Assert.True(fits, measured);
        }
        finally
        {
            window?.Close();
            Strings.UseLanguage(null);
        }
    }

    [Fact]
    public async Task Every_main_window_text_follows_a_runtime_language_change()
    {
        try
        {
            var model = SixBrowserModel();
            model.Language = "ja";
            await model.SetDefaultAsync(
                model.Browsers.Single(b => b.DisplayName == "Mozilla Firefox"), TestContext.Current.CancellationToken);
            Assert.False(string.IsNullOrEmpty(model.StatusMessage));
            var japanese = model.MechanismDescription;
            var raised = new List<string?>();
            model.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

            model.Language = "zh-CN";

            // Computed texts are always current; the binding only re-reads them when told, so
            // every localized property MainWindow.axaml binds must be re-raised. The Owner saw a
            // stale binding (MechanismDescription), not a stale property.
            Assert.NotEqual(japanese, model.MechanismDescription);
            string[] bound =
            [
                nameof(MainViewModel.Title), nameof(MainViewModel.CurrentDefaultText),
                nameof(MainViewModel.MechanismDescription), nameof(MainViewModel.LabelBrowsers),
                nameof(MainViewModel.LabelEmpty), nameof(MainViewModel.LabelLanguage),
                nameof(MainViewModel.LabelRefresh), nameof(MainViewModel.LabelSettings),
                nameof(MainViewModel.LabelTopmost), nameof(MainViewModel.LabelShowToolbar),
                nameof(MainViewModel.LabelSettingsFile),
            ];
            Assert.Empty(bound.Except(raised));

            // The status line is stored text in the language it was written in: it is cleared,
            // not left behind in Japanese.
            Assert.Equal(string.Empty, model.StatusMessage);
        }
        finally
        {
            Strings.UseLanguage(null);
        }
    }

    [AvaloniaFact]
    public void Many_browsers_still_scroll_rather_than_grow_the_window()
    {
        var model = SixBrowserModel(count: 12);
        var window = new MainWindow { DataContext = model };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            var scroller = window.FindControl<ItemsControl>("BrowserList")!.FindAncestorOfType<ScrollViewer>()!;
            Assert.True(scroller.Extent.Height > scroller.Viewport.Height);
        }
        finally
        {
            window.Close();
        }
    }

    private static MainViewModel SixBrowserModel(int count = 6)
    {
        string[] names = ["Brave", "Google Chrome", "Microsoft Edge", "Mozilla Firefox", "Opera Stable", "Vivaldi"];
        var catalog = new FakeCatalog();
        for (var i = 0; i < count; i++)
        {
            catalog.Add(Browsers.Mac($"org.example.browser{i}", names[i % names.Length]));
        }

        var associations = new FakeAssociations().With("http", "org.example.browser5").With("https", "org.example.browser5");
        var model = new MainViewModel(
            catalog, _ => new FakeSwitcher(associations), new FakeIcons(),
            new WindowsLengthSettingsStore(), new BrowserFlip.Core.Defaults.DefaultBrowserService(associations),
            new BrowserFlip.UI.Platform.FullCapabilities("test platform", osConfirms: true));
        model.Initialize();
        return model;
    }

    private sealed class DerivedWindow : Window
    {
    }

    /// <summary>A store whose path is as long as a real Windows one, so the footer wraps as it does there.</summary>
    private sealed class WindowsLengthSettingsStore : BrowserFlip.UI.Platform.ISettingsStore
    {
        private readonly InMemorySettingsStore _inner = new();

        public string Location => @"C:\Users\a-long-user-name\AppData\Roaming\BrowserFlip\prototype-settings.json";

        public BrowserFlip.UI.Platform.PrototypeSettings Load() => _inner.Load();

        public bool Save(BrowserFlip.UI.Platform.PrototypeSettings settings) => _inner.Save(settings);
    }

    private static string FindRepositoryFile(params string[] parts)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine([dir.FullName, .. parts]);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
