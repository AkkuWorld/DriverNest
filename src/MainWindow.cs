using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DriverNest
{
    /// <summary>
    /// Ventana principal (interfaz rehecha desde cero, 2026-12-22).
    ///
    /// Idioma en caliente: todos los textos visibles se registran en _loc
    /// como acciones que los reescriben en el idioma actual. Cambiar ES/EN
    /// solo ejecuta esas acciones sobre ESTA ventana: no se crea otra, no se
    /// cierra nada y se conserva todo el estado (drivers, selección, página,
    /// búsqueda). La versión anterior creaba una MainWindow nueva y cerraba
    /// la principal; con ShutdownMode.OnMainWindowClose eso apagaba la app.
    /// </summary>
    public class MainWindow : Window
    {
        private const string DonationUrl = "https://paypal.me/akkuworld";

        private readonly ObservableCollection<DriverInfo> _drivers = new ObservableCollection<DriverInfo>();
        private readonly ObservableCollection<DriverUpdate> _updates = new ObservableCollection<DriverUpdate>();
        private readonly ObservableCollection<DriverPackage> _packages = new ObservableCollection<DriverPackage>();
        private readonly List<VendorLink> _vendors = new List<VendorLink>();
        private readonly List<Action> _loc = new List<Action>();

        private int _page;
        private bool _busy;
        private bool _updating;
        private Button _updateButton;
        private TextBlock _updateIcon;
        private RotateTransform _updateSpin;
        private DispatcherTimer _updateTimer;
        private bool _updatesSearched;
        private bool _updatesError;
        private bool _suppressCategory;
        private string _computerLabel = "";
        private Func<string> _statusFn;
        private Func<string> _driversSummaryFn;
        private Func<string> _updatesSummaryFn;
        private Func<string> _packagesSummaryFn;
        private bool _packagesLoaded;
        private bool _packagesError;

        // Cabecera / navegación
        private readonly NavItem[] _nav = new NavItem[5];
        private TextBlock _pageTitle;
        private TextBlock _pageSubtitle;
        private LanguageToggle _langToggle;
        private readonly Grid[] _pages = new Grid[5];

        // Pie
        private TextBlock _statusText;
        private Border _statusDot;
        private ProgressBar _progress;

        // Página drivers
        private TextBlock _statTotal;
        private TextBlock _statSigned;
        private TextBlock _statCategories;
        private TextBlock _statComputer;
        private TextBlock _driversSummary;
        private TextBox _searchBox;
        private TextBlock _searchHint;
        private ComboBox _categoryBox;
        private DataGrid _driverGrid;
        private Border _driversEmpty;
        private TextBlock _driversEmptyTitle;
        private TextBlock _driversEmptyText;

        // Página actualizaciones
        private TextBlock _updatesSummary;
        private ModernButton _searchUpdatesButton;
        private ModernButton _installButton;
        private TextBlock _selectedCount;
        private ListBox _updateList;
        private Border _updatesEmpty;
        private TextBlock _updatesEmptyIcon;
        private TextBlock _updatesEmptyTitle;
        private TextBlock _updatesEmptyText;
        private ToggleSwitch _restoreToggle;
        private ToggleSwitch _backupToggle;

        // Página desinstalar
        private TextBlock _packagesSummary;
        private ModernButton _refreshPackagesButton;
        private ModernButton _uninstallButton;
        private TextBlock _packagesSelectedCount;
        private ListBox _packageList;
        private Border _packagesEmpty;
        private TextBlock _packagesEmptyTitle;
        private TextBlock _packagesEmptyText;
        private TextBox _packageSearchBox;
        private TextBlock _packageSearchHint;
        private ToggleSwitch _uninstallRestoreToggle;
        private ToggleSwitch _uninstallBackupToggle;
        private ToggleSwitch _forceToggle;

        // Fabricantes / historial
        private WrapPanel _vendorPanel;
        private Border _vendorsEmpty;
        private StackPanel _historyPanel;

        public MainWindow()
        {
            Title = "DriverNest — AkkuWorld";
            Width = 1180;
            Height = 790;
            MinWidth = 980;
            MinHeight = 620;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Palette.WindowBackground;
            // Nitidez a cualquier escala DPI: redondeo de layout a píxel
            // físico, ajuste a píxeles del dispositivo y texto en modo
            // Display (sin el suavizado borroso del modo Ideal).
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            FontFamily = Ui.FontBody;
            Foreground = Palette.TextPrimary;
            Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Ui.ScrollBarStyle);
            try { Icon = LoadImage("DriverNest.Resources.logo.png"); } catch { }
            BuildUi();
            ShowPage(0);
            Loaded += delegate { LoadDriversAsync(); };
        }

        private static BitmapImage LoadImage(string resource)
        {
            System.Reflection.Assembly asm = System.Reflection.Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resource))
            {
                if (s == null) return null;
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.StreamSource = s;
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
        }

        // ---------- Localización en caliente ----------

        /// <summary>TextBlock cuyo texto se reescribe al cambiar de idioma.</summary>
        private TextBlock T(string es, string en, double size, Brush fg, bool bold)
        {
            TextBlock tb = Ui.Text(L.T(es, en), size, fg, bold);
            _loc.Add(delegate { tb.Text = L.T(es, en); });
            return tb;
        }

        private void LocBtn(ModernButton button, string es, string en)
        {
            button.SetButtonText(L.T(es, en));
            _loc.Add(delegate { button.SetButtonText(L.T(es, en)); });
        }

        private void ApplyLanguage()
        {
            foreach (Action action in _loc) action();
            foreach (DriverInfo d in _drivers) d.RefreshLanguage();
            foreach (DriverUpdate u in _updates) u.RefreshLanguage();
            foreach (DriverPackage pkg in _packages) pkg.RefreshLanguage();
            if (_statusFn != null) _statusText.Text = _statusFn();
            if (_driversSummaryFn != null) _driversSummary.Text = _driversSummaryFn();
            if (_updatesSummaryFn != null) _updatesSummary.Text = _updatesSummaryFn();
            if (_packagesSummaryFn != null && _packagesSummary != null) _packagesSummary.Text = _packagesSummaryFn();
            RefreshVendors();
            RefreshHistory();
            RefreshCategoryFirstItem();
            UpdateInstallButton();
            UpdateUninstallButton();
            RefreshDriversEmpty();
            RefreshUpdatesEmpty();
            RefreshPackagesEmpty();
            ShowPage(_page);
            _langToggle.Refresh();
        }

        private void OnLanguageChanged(bool english)
        {
            if (english == L.English) return;
            L.SetEnglish(english);
            ApplyLanguage(); // misma ventana, mismo estado, sin reiniciar
        }

        // ---------- Estructura ----------

        private void BuildUi()
        {
            var root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(268) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Content = root;

            UIElement sidebar = BuildSidebar();
            Grid.SetColumn(sidebar, 0);
            root.Children.Add(sidebar);

            var main = new Grid();
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetColumn(main, 1);
            root.Children.Add(main);

            UIElement header = BuildHeader();
            Grid.SetRow(header, 0);
            main.Children.Add(header);

            var pagesHost = new Grid();
            pagesHost.Margin = new Thickness(28, 6, 28, 18);
            _pages[0] = BuildDriversPage();
            _pages[1] = BuildUpdatesPage();
            _pages[2] = BuildVendorsPage();
            _pages[3] = BuildUninstallPage();
            _pages[4] = BuildHistoryPage();
            foreach (Grid page in _pages) pagesHost.Children.Add(page);
            Grid.SetRow(pagesHost, 1);
            main.Children.Add(pagesHost);

            UIElement footer = BuildFooter();
            Grid.SetRow(footer, 2);
            main.Children.Add(footer);
        }

        private UIElement BuildSidebar()
        {
            var border = new Border();
            border.Background = Palette.Sidebar;
            border.BorderBrush = Palette.Border;
            border.BorderThickness = new Thickness(0, 0, 1, 0);

            var dock = new DockPanel();
            dock.Margin = new Thickness(20, 22, 20, 18);
            border.Child = dock;

            // Marca
            var brand = new StackPanel();
            brand.Orientation = Orientation.Horizontal;
            var logo = new Image();
            logo.Width = 48;
            logo.Height = 48;
            logo.VerticalAlignment = VerticalAlignment.Center;
            RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
            try { logo.Source = LoadImage("DriverNest.Resources.logo.png"); } catch { }
            brand.Children.Add(logo);
            var brandTexts = new StackPanel();
            brandTexts.Margin = new Thickness(13, 0, 0, 0);
            brandTexts.VerticalAlignment = VerticalAlignment.Center;
            var nameRow = new StackPanel();
            nameRow.Orientation = Orientation.Horizontal;
            var name = Ui.Text("DriverNest", 20, Palette.TextPrimary, true);
            name.FontFamily = Ui.FontDisplay;
            nameRow.Children.Add(name);
            var betaLabel = Ui.Text("BETA", 9.5, Palette.Amber, true);
            Border beta = Ui.Badge(betaLabel, Palette.AmberSoftBg, Palette.AmberSoftBorder);
            beta.Margin = new Thickness(9, 0, 0, 0);
            beta.Padding = new Thickness(7, 2, 7, 3);
            nameRow.Children.Add(beta);
            brandTexts.Children.Add(nameRow);
            brandTexts.Children.Add(T("por AkkuWorld 🪺", "by AkkuWorld 🪺", 12, Palette.TextMuted, false));
            brand.Children.Add(brandTexts);
            DockPanel.SetDock(brand, Dock.Top);
            dock.Children.Add(brand);

            // Donaciones + pie de la barra lateral
            var bottom = new StackPanel();
            var donateCard = new Border();
            donateCard.Background = Palette.EmeraldSoftBg;
            donateCard.BorderBrush = Palette.EmeraldSoftBorder;
            donateCard.BorderThickness = new Thickness(1);
            donateCard.CornerRadius = new CornerRadius(14);
            donateCard.Padding = new Thickness(16, 14, 16, 14);
            var donateTexts = new StackPanel();
            var donateTitle = T("Gratis, sin cuentas", "Free, no accounts", 13.5, Palette.TextPrimary, true);
            donateTexts.Children.Add(donateTitle);
            var donateText = T("Si te sirve, toda donación es bienvenida y nos ayuda a seguir creando apps útiles.",
                               "If it helps you, every donation is welcome and helps us keep making useful apps.",
                               12, Palette.TextSecondary, false);
            donateText.TextWrapping = TextWrapping.Wrap;
            donateText.Margin = new Thickness(0, 5, 0, 12);
            donateText.LineHeight = 17;
            donateTexts.Children.Add(donateText);
            var donate = new ModernButton("", "", ButtonKind.Tinted);
            donate.Height = 38;
            donate.FontSize = 13;
            LocBtn(donate, "Apoya DriverNest", "Support DriverNest");
            ToolTipService.SetToolTip(donate, "PayPal · paypal.me/akkuworld");
            donate.Click += delegate { BackupService.OpenUrl(DonationUrl); };
            donateTexts.Children.Add(donate);
            donateCard.Child = donateTexts;
            bottom.Children.Add(donateCard);

            bottom.Children.Add(BuildVersionRow());
            DockPanel.SetDock(bottom, Dock.Bottom);
            dock.Children.Add(bottom);

            // Navegación por pasos
            var nav = new StackPanel();
            nav.Margin = new Thickness(0, 30, 0, 0);
            _nav[0] = MakeNav("1", "Tus drivers", "Your drivers",
                "Lo que tienes instalado", "What you have installed", 0);
            _nav[1] = MakeNav("2", "Actualizaciones", "Updates",
                "Solo desde Windows Update", "Only from Windows Update", 1);
            _nav[2] = MakeNav("3", "Fabricantes", "Manufacturers",
                "Enlaces oficiales directos", "Direct official links", 2);
            _nav[3] = MakeNav("4", "Desinstalar", "Uninstall",
                "Limpia el almacén de drivers", "Clean the driver store", 3);
            _nav[4] = MakeNav("↺", "Historial", "History",
                "Y cómo deshacerlo todo", "And how to undo it all", 4);
            foreach (NavItem item in _nav) nav.Children.Add(item);

            var hint = T("Sin alarmismo: si tu equipo está bien, te lo decimos.",
                         "No scare tactics: if your computer is fine, we say so.",
                         12, Palette.TextMuted, false);
            hint.TextWrapping = TextWrapping.Wrap;
            hint.LineHeight = 17;
            hint.Margin = new Thickness(4, 18, 4, 0);
            nav.Children.Add(hint);
            dock.Children.Add(nav);

            return border;
        }


        // ---------- Auto-actualización desde GitHub ----------

        private UIElement BuildVersionRow()
        {
            var row = new StackPanel();
            row.Orientation = Orientation.Horizontal;
            row.HorizontalAlignment = HorizontalAlignment.Center;
            row.Margin = new Thickness(0, 14, 0, 0);

            _updateIcon = new TextBlock();
            _updateIcon.Text = "\u27F3";
            _updateIcon.FontFamily = new FontFamily("Segoe UI Symbol, Segoe UI");
            _updateIcon.FontSize = 15;
            _updateIcon.Foreground = Palette.EmeraldBright;
            _updateIcon.HorizontalAlignment = HorizontalAlignment.Center;
            _updateIcon.VerticalAlignment = VerticalAlignment.Center;
            _updateSpin = new RotateTransform(0);
            _updateIcon.RenderTransform = _updateSpin;
            _updateIcon.RenderTransformOrigin = new Point(0.5, 0.5);

            _updateButton = new Button();
            _updateButton.Width = 28;
            _updateButton.Height = 28;
            _updateButton.Padding = new Thickness(0);
            _updateButton.Background = Palette.Transparent;
            _updateButton.BorderBrush = Palette.Transparent;
            _updateButton.BorderThickness = new Thickness(1);
            _updateButton.Template = Ui.ButtonTemplate;
            _updateButton.Cursor = Cursors.Hand;
            _updateButton.FocusVisualStyle = null;
            _updateButton.VerticalAlignment = VerticalAlignment.Center;
            _updateButton.Content = _updateIcon;
            _loc.Add(delegate
            {
                ToolTipService.SetToolTip(_updateButton,
                    L.T("Buscar actualizaciones", "Check for updates"));
            });
            ToolTipService.SetToolTip(_updateButton,
                L.T("Buscar actualizaciones", "Check for updates"));
            _updateButton.MouseEnter += delegate
            {
                if (_updating) return;
                _updateButton.Background = Palette.EmeraldSoftBg;
                _updateButton.BorderBrush = Palette.EmeraldSoftBorder;
            };
            _updateButton.MouseLeave += delegate
            {
                _updateButton.Background = Palette.Transparent;
                _updateButton.BorderBrush = Palette.Transparent;
            };
            _updateButton.Click += delegate { CheckForUpdates(); };
            row.Children.Add(_updateButton);

            var version = Ui.Text("DriverNest 0.1.0 beta", 11, Palette.TextMuted, false);
            version.VerticalAlignment = VerticalAlignment.Center;
            version.Margin = new Thickness(7, 0, 0, 0);
            row.Children.Add(version);
            return row;
        }

        private void SetUpdateSpinning(bool spinning)
        {
            if (spinning)
            {
                if (_updateTimer == null)
                {
                    _updateTimer = new DispatcherTimer();
                    _updateTimer.Interval = TimeSpan.FromMilliseconds(30);
                    _updateTimer.Tick += delegate
                    {
                        _updateSpin.Angle = (_updateSpin.Angle + 12) % 360;
                    };
                }
                _updateTimer.Start();
            }
            else
            {
                if (_updateTimer != null) _updateTimer.Stop();
                if (_updateSpin != null) _updateSpin.Angle = 0;
            }
            if (_updateButton != null) _updateButton.IsEnabled = !spinning;
        }

        private void CheckForUpdates()
        {
            if (_updating) return;
            if (_busy)
            {
                MessageBox.Show(this,
                    L.T("Espera a que termine lo que está en curso y vuelve a intentarlo.",
                        "Wait for the current task to finish and try again."),
                    "DriverNest", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _updating = true;
            _busy = true;
            SetUpdateSpinning(true);
            Task.Factory.StartNew(delegate { return Updater.CheckForUpdate(); })
                .ContinueWith(delegate(Task<UpdateInfo> task)
                {
                    if (task.IsFaulted || task.Result == null)
                    {
                        FinishUpdateCheck();
                        MessageBox.Show(this,
                            L.T("No se pudo buscar actualizaciones. Revisa tu conexión a internet e inténtalo de nuevo.",
                                "Could not check for updates. Check your internet connection and try again."),
                            "DriverNest", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    UpdateInfo info = task.Result;
                    if (info.Status == UpdateCheckStatus.UpToDate)
                    {
                        FinishUpdateCheck();
                        MessageBox.Show(this,
                            L.T("Ya tienes la última versión (DriverNest " + info.CurrentVersion + " beta).",
                                "You already have the latest version (DriverNest " + info.CurrentVersion + " beta)."),
                            "DriverNest", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else if (info.Status == UpdateCheckStatus.NoReleases)
                    {
                        FinishUpdateCheck();
                        MessageBox.Show(this,
                            L.T("Aún no hay versiones publicadas en GitHub. Cuando publiquemos la primera, este botón te actualizará solo.",
                                "There are no published versions on GitHub yet. Once we publish the first one, this button will update you automatically."),
                            "DriverNest", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else if (info.Status == UpdateCheckStatus.Error)
                    {
                        FinishUpdateCheck();
                        MessageBox.Show(this,
                            L.T("No se pudo buscar actualizaciones. Revisa tu conexión a internet e inténtalo de nuevo.",
                                "Could not check for updates. Check your internet connection and try again.") +
                            (string.IsNullOrEmpty(info.ErrorMessage) ? "" : "\n\n" + info.ErrorMessage),
                            "DriverNest", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else
                    {
                        string notes = (info.Notes ?? "").Trim();
                        if (notes.Length > 600) notes = notes.Substring(0, 600) + "…";
                        string message = L.T(
                            "Hay una versión nueva: DriverNest " + info.LatestVersion + " beta" +
                            " (tienes la " + info.CurrentVersion + ").",
                            "A new version is available: DriverNest " + info.LatestVersion + " beta" +
                            " (you have " + info.CurrentVersion + ").");
                        if (notes.Length > 0) message += "\n\n" + notes;
                        message += L.T(
                            "\n\n¿Descargarla e instalarla ahora? La app se reiniciará sola y Windows puede pedir el aviso de administrador.",
                            "\n\nDownload and install it now? The app will restart by itself and Windows may show the administrator prompt.");
                        MessageBoxResult answer = MessageBox.Show(this, message, "DriverNest",
                            MessageBoxButton.YesNo, MessageBoxImage.Question);
                        if (answer != MessageBoxResult.Yes)
                        {
                            FinishUpdateCheck();
                            return;
                        }
                        DownloadAndApplyUpdate(info);
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void DownloadAndApplyUpdate(UpdateInfo info)
        {
            Task.Factory.StartNew(delegate { return Updater.DownloadUpdate(info); })
                .ContinueWith(delegate(Task<string> task)
                {
                    if (task.IsFaulted)
                    {
                        FinishUpdateCheck();
                        Exception ex = task.Exception == null ? null
                            : task.Exception.GetBaseException();
                        MessageBox.Show(this,
                            L.T("No se pudo descargar la actualización. Sigues con tu versión actual.",
                                "The update could not be downloaded. You are still on your current version.") +
                            (ex == null ? "" : "\n\n" + ex.Message),
                            "DriverNest", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    try
                    {
                        Updater.ApplyUpdateAndRelaunch(task.Result);
                    }
                    catch (Exception ex)
                    {
                        FinishUpdateCheck();
                        MessageBox.Show(this, ex.Message, "DriverNest",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    // La versión nueva ya arrancó: esta se cierra.
                    Close();
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void FinishUpdateCheck()
        {
            _updating = false;
            _busy = false;
            SetUpdateSpinning(false);
        }

        private NavItem MakeNav(string step, string titleEs, string titleEn,
                                string subEs, string subEn, int page)
        {
            var item = new NavItem(step, L.T(titleEs, titleEn), L.T(subEs, subEn));
            _loc.Add(delegate { item.SetTexts(L.T(titleEs, titleEn), L.T(subEs, subEn)); });
            item.Click += delegate { ShowPage(page); };
            return item;
        }

        private UIElement BuildHeader()
        {
            var grid = new Grid();
            grid.Margin = new Thickness(28, 24, 28, 14);
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titles = new StackPanel();
            _pageTitle = Ui.Text("", 25, Palette.TextPrimary, true);
            _pageTitle.FontFamily = Ui.FontDisplay;
            titles.Children.Add(_pageTitle);
            _pageSubtitle = Ui.Text("", 13, Palette.TextSecondary, false);
            _pageSubtitle.Margin = new Thickness(0, 3, 0, 0);
            titles.Children.Add(_pageSubtitle);
            Grid.SetColumn(titles, 0);
            grid.Children.Add(titles);

            if (Program.Simulate)
            {
                var simLabel = T("MODO SIMULACIÓN", "SIMULATION MODE", 11, Palette.Amber, true);
                Border sim = Ui.Badge(simLabel, Palette.AmberSoftBg, Palette.AmberSoftBorder);
                sim.Margin = new Thickness(0, 0, 14, 0);
                ToolTipService.SetToolTip(sim, L.T("Datos de ejemplo: no se instala nada real.",
                                                   "Sample data: nothing real is installed."));
                Grid.SetColumn(sim, 1);
                grid.Children.Add(sim);
            }

            _langToggle = new LanguageToggle();
            _langToggle.Changed += OnLanguageChanged;
            ToolTipService.SetToolTip(_langToggle, "Idioma / Language");
            Grid.SetColumn(_langToggle, 2);
            grid.Children.Add(_langToggle);

            return grid;
        }

        private UIElement BuildFooter()
        {
            var border = new Border();
            border.BorderBrush = Palette.Border;
            border.BorderThickness = new Thickness(0, 1, 0, 0);
            border.Background = Palette.Sidebar;
            border.Padding = new Thickness(28, 11, 28, 11);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            border.Child = grid;

            _statusDot = new Border();
            _statusDot.Width = 9;
            _statusDot.Height = 9;
            _statusDot.CornerRadius = new CornerRadius(5);
            _statusDot.Background = Palette.Emerald;
            _statusDot.VerticalAlignment = VerticalAlignment.Center;
            _statusDot.Margin = new Thickness(0, 0, 10, 0);
            Grid.SetColumn(_statusDot, 0);
            grid.Children.Add(_statusDot);

            _statusText = Ui.Text("", 12.5, Palette.TextSecondary, false);
            _statusText.TextTrimming = TextTrimming.CharacterEllipsis;
            Grid.SetColumn(_statusText, 1);
            grid.Children.Add(_statusText);
            SetStatus(delegate { return L.T("Listo.", "Ready."); });

            _progress = new ProgressBar();
            _progress.Width = 240;
            _progress.Height = 6;
            _progress.Margin = new Thickness(18, 0, 0, 0);
            _progress.Minimum = 0;
            _progress.Maximum = 100;
            _progress.Visibility = Visibility.Collapsed;
            _progress.Background = Palette.Solid("#1A2522");
            _progress.Foreground = Palette.Emerald;
            _progress.BorderThickness = new Thickness(0);
            Grid.SetColumn(_progress, 2);
            grid.Children.Add(_progress);

            return border;
        }

        private void ShowPage(int page)
        {
            _page = page;
            for (int i = 0; i < _pages.Length; i++)
                _pages[i].Visibility = i == page ? Visibility.Visible : Visibility.Collapsed;
            for (int i = 0; i < _nav.Length; i++)
                _nav[i].SetActive(i == page);

            string[] titleEs = { "Tus drivers", "Actualizaciones", "Fabricantes", "Desinstalar", "Historial" };
            string[] titleEn = { "Your drivers", "Updates", "Manufacturers", "Uninstall", "History" };
            string[] subEs = {
                "Todo lo instalado en este equipo, de un vistazo.",
                "Drivers nuevos solo desde la fuente oficial de Microsoft.",
                "Para GPU y equipo, el fabricante oficial es lo más seguro.",
                "Quita paquetes viejos del almacén. Los que están en uso están protegidos.",
                "Lo hecho con DriverNest y cómo revertirlo." };
            string[] subEn = {
                "Everything installed on this computer, at a glance.",
                "New drivers only from Microsoft's official source.",
                "For GPU and computer hardware, the official manufacturer is safest.",
                "Remove old packages from the store. Ones in use are protected.",
                "What DriverNest did and how to roll it back." };
            if (page == 3 && !_packagesLoaded && !_busy) LoadPackagesAsync();
            _pageTitle.Text = L.T(titleEs[page], titleEn[page]);
            _pageSubtitle.Text = L.T(subEs[page], subEn[page]);
        }

        // ---------- Página 1: drivers instalados ----------

        private Grid BuildDriversPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Tarjetas de resumen
            var stats = new UniformGrid();
            stats.Columns = 4;
            stats.Margin = new Thickness(-6, 0, -6, 14);
            _statTotal = AddStat(stats, "—", "Drivers instalados", "Drivers installed");
            _statSigned = AddStat(stats, "—", "Firmados", "Signed");
            _statCategories = AddStat(stats, "—", "Categorías", "Categories");
            _statComputer = AddStat(stats, "—", "Equipo", "Computer");
            _statComputer.FontSize = 15;
            Grid.SetRow(stats, 0);
            page.Children.Add(stats);

            // Barra de herramientas
            var toolbar = new Grid();
            toolbar.Margin = new Thickness(0, 0, 0, 12);
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _driversSummary = Ui.Text("", 13, Palette.TextSecondary, false);
            _driversSummary.TextWrapping = TextWrapping.Wrap;
            Grid.SetColumn(_driversSummary, 0);
            toolbar.Children.Add(_driversSummary);
            SetDriversSummary(delegate { return L.T("Leyendo tus drivers…", "Reading your drivers…"); });

            // Buscador con pista
            var searchHost = new Grid();
            searchHost.Width = 260;
            searchHost.Height = 38;
            searchHost.Margin = new Thickness(14, 0, 10, 0);
            _searchBox = new TextBox();
            _searchBox.FontSize = 13;
            _searchBox.FontFamily = Ui.FontBody;
            _searchBox.Padding = new Thickness(34, 0, 10, 0);
            _searchBox.VerticalContentAlignment = VerticalAlignment.Center;
            _searchBox.Background = Palette.Input;
            _searchBox.Foreground = Palette.TextPrimary;
            _searchBox.CaretBrush = Palette.EmeraldBright;
            _searchBox.BorderBrush = Palette.BorderStrong;
            _searchBox.BorderThickness = new Thickness(1);
            _searchBox.TextChanged += delegate
            {
                _searchHint.Visibility = string.IsNullOrEmpty(_searchBox.Text)
                    ? Visibility.Visible : Visibility.Collapsed;
                ApplyDriverFilter();
            };
            searchHost.Children.Add(_searchBox);
            var searchIcon = Ui.Icon("", 14, Palette.TextMuted);
            searchIcon.HorizontalAlignment = HorizontalAlignment.Left;
            searchIcon.Margin = new Thickness(12, 0, 0, 0);
            searchIcon.IsHitTestVisible = false;
            searchHost.Children.Add(searchIcon);
            _searchHint = T("Buscar dispositivo o proveedor…", "Search device or provider…",
                            13, Palette.TextMuted, false);
            _searchHint.Margin = new Thickness(34, 0, 0, 0);
            _searchHint.IsHitTestVisible = false;
            searchHost.Children.Add(_searchHint);
            Grid.SetColumn(searchHost, 1);
            toolbar.Children.Add(searchHost);

            _categoryBox = Ui.Combo(200, 38);
            _categoryBox.Margin = new Thickness(0, 0, 10, 0);
            _categoryBox.Items.Add(L.T("Todas las categorías", "All categories"));
            _categoryBox.SelectedIndex = 0;
            _categoryBox.SelectionChanged += delegate
            {
                if (!_suppressCategory) ApplyDriverFilter();
            };
            Grid.SetColumn(_categoryBox, 2);
            toolbar.Children.Add(_categoryBox);

            var refresh = new ModernButton("", "", ButtonKind.Secondary);
            refresh.Height = 38;
            refresh.Padding = new Thickness(15, 0, 15, 0);
            refresh.FontSize = 13;
            LocBtn(refresh, "Actualizar", "Refresh");
            refresh.Click += delegate { if (!_busy) LoadDriversAsync(); };
            Grid.SetColumn(refresh, 3);
            toolbar.Children.Add(refresh);

            Grid.SetRow(toolbar, 1);
            page.Children.Add(toolbar);

            // Tabla dentro de tarjeta
            var tableCard = new Border();
            tableCard.Background = Palette.Surface;
            tableCard.BorderBrush = Palette.Border;
            tableCard.BorderThickness = new Thickness(1);
            tableCard.CornerRadius = new CornerRadius(14);
            tableCard.Effect = Palette.SoftShadow;

            var tableHost = new Grid();
            _driverGrid = new DataGrid();
            _driverGrid.AutoGenerateColumns = false;
            _driverGrid.IsReadOnly = true;
            _driverGrid.CanUserAddRows = false;
            _driverGrid.CanUserDeleteRows = false;
            _driverGrid.CanUserResizeRows = false;
            _driverGrid.SelectionMode = DataGridSelectionMode.Single;
            _driverGrid.Background = Palette.Transparent;
            _driverGrid.Foreground = Palette.TextPrimary;
            _driverGrid.BorderThickness = new Thickness(0);
            _driverGrid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
            _driverGrid.HorizontalGridLinesBrush = Palette.Divider;
            _driverGrid.RowBackground = Palette.Transparent;
            _driverGrid.AlternatingRowBackground = Palette.SurfaceAlt;
            _driverGrid.HeadersVisibility = DataGridHeadersVisibility.Column;
            _driverGrid.ColumnHeaderStyle = Ui.GridHeaderStyle;
            _driverGrid.CellStyle = Ui.GridCellStyle;
            _driverGrid.RowStyle = Ui.GridRowStyle;
            _driverGrid.FontSize = 13;
            _driverGrid.FontFamily = Ui.FontBody;
            _driverGrid.ItemsSource = _drivers;
            AddColumn("Dispositivo", "Device", "DeviceName", 2.3);
            AddColumn("Proveedor", "Provider", "Provider", 1.4);
            AddColumn("Versión", "Version", "Version", 1.1);
            AddColumn("Fecha", "Date", "DateText", 0.8);
            AddColumn("Categoría", "Category", "DeviceClass", 0.95);
            AddColumn("Firma", "Signature", "SignedText", 1.45);
            tableHost.Children.Add(_driverGrid);

            _driversEmpty = BuildEmptyState("", out _driversEmptyTitle, out _driversEmptyText);
            _driversEmpty.Visibility = Visibility.Collapsed;
            tableHost.Children.Add(_driversEmpty);

            tableCard.Child = tableHost;
            Grid.SetRow(tableCard, 2);
            page.Children.Add(tableCard);
            return page;
        }

        private TextBlock AddStat(UniformGrid host, string value, string labelEs, string labelEn)
        {
            var stack = new StackPanel();
            var valueText = Ui.Text(value, 24, Palette.TextPrimary, true);
            valueText.FontFamily = Ui.FontDisplay;
            stack.Children.Add(valueText);
            var label = T(labelEs, labelEn, 11.5, Palette.TextMuted, true);
            label.Margin = new Thickness(0, 3, 0, 0);
            stack.Children.Add(label);
            Border card = Ui.Card(stack, 16);
            card.Margin = new Thickness(6, 0, 6, 0);
            card.Padding = new Thickness(18, 14, 18, 14);
            host.Children.Add(card);
            return valueText;
        }

        private void AddColumn(string headerEs, string headerEn, string binding, double star)
        {
            var col = new DataGridTextColumn();
            col.Header = L.T(headerEs, headerEn);
            col.Binding = new Binding(binding);
            col.Width = new DataGridLength(star, DataGridLengthUnitType.Star);
            _driverGrid.Columns.Add(col);
            _loc.Add(delegate { col.Header = L.T(headerEs, headerEn); });
        }

        private Border BuildEmptyState(string glyph, out TextBlock title, out TextBlock text)
        {
            var stack = new StackPanel();
            stack.HorizontalAlignment = HorizontalAlignment.Center;
            stack.VerticalAlignment = VerticalAlignment.Center;
            stack.MaxWidth = 440;
            Border circle = Ui.IconCircle(glyph, 64, Palette.EmeraldSoftBg,
                                          Palette.EmeraldSoftBorder, Palette.EmeraldBright);
            circle.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(circle);
            title = Ui.Text("", 17, Palette.TextPrimary, true);
            title.FontFamily = Ui.FontDisplay;
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.TextAlignment = TextAlignment.Center;
            title.Margin = new Thickness(0, 16, 0, 0);
            stack.Children.Add(title);
            text = Ui.Text("", 13, Palette.TextSecondary, false);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            text.TextAlignment = TextAlignment.Center;
            text.TextWrapping = TextWrapping.Wrap;
            text.LineHeight = 19;
            text.Margin = new Thickness(0, 7, 0, 0);
            stack.Children.Add(text);

            var host = new Border();
            host.Background = Palette.Transparent;
            host.Padding = new Thickness(30);
            host.Child = stack;
            return host;
        }

        private void RefreshCategoryFirstItem()
        {
            if (_categoryBox == null || _categoryBox.Items.Count == 0) return;
            int index = _categoryBox.SelectedIndex;
            _suppressCategory = true;
            _categoryBox.Items[0] = L.T("Todas las categorías", "All categories");
            _categoryBox.SelectedIndex = index;
            _suppressCategory = false;
        }

        private void ApplyDriverFilter()
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(_drivers);
            if (view == null) return;
            string query = (_searchBox.Text ?? "").Trim();
            string category = _categoryBox.SelectedIndex <= 0
                ? "" : Convert.ToString(_categoryBox.SelectedItem);
            view.Filter = delegate(object item)
            {
                var d = item as DriverInfo;
                if (d == null) return false;
                if (category.Length > 0 &&
                    !string.Equals(d.DeviceClass ?? "", category, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (query.Length == 0) return true;
                return Contains(d.DeviceName, query) || Contains(d.Provider, query) ||
                       Contains(d.DeviceClass, query) || Contains(d.InfName, query);
            };
            view.Refresh();
            RefreshDriversEmpty();
        }

        private static bool Contains(string text, string query)
        {
            return text != null && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void RefreshDriversEmpty()
        {
            if (_driversEmpty == null) return;
            ICollectionView view = CollectionViewSource.GetDefaultView(_drivers);
            int visible = 0;
            if (view != null) foreach (object item in view) visible++;
            bool empty = visible == 0;
            _driversEmpty.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            _driverGrid.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            if (!empty) return;
            if (_drivers.Count == 0)
            {
                _driversEmptyTitle.Text = L.T("Leyendo tus drivers…", "Reading your drivers…");
                _driversEmptyText.Text = L.T("Un momento, estamos inventariando el equipo.",
                                             "One moment, we are inventorying this computer.");
            }
            else
            {
                _driversEmptyTitle.Text = L.T("Sin resultados", "No results");
                _driversEmptyText.Text = L.T("Ningún driver coincide con la búsqueda o la categoría elegida.",
                                             "No driver matches the search or the selected category.");
            }
        }

        // ---------- Página 2: actualizaciones ----------

        private Grid BuildUpdatesPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Tarjeta principal
            var hero = new Border();
            hero.Background = Palette.HeroBackground;
            hero.BorderBrush = Palette.EmeraldSoftBorder;
            hero.BorderThickness = new Thickness(1);
            hero.CornerRadius = new CornerRadius(16);
            hero.Padding = new Thickness(24, 20, 24, 20);
            hero.Effect = Palette.CardShadow;
            hero.Margin = new Thickness(0, 0, 0, 14);

            var heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            hero.Child = heroGrid;

            Border heroIcon = Ui.IconCircle("", 58, Palette.EmeraldSoftBg,
                                            Palette.EmeraldSoftBorder, Palette.EmeraldBright);
            heroIcon.VerticalAlignment = VerticalAlignment.Center;
            heroIcon.Margin = new Thickness(0, 0, 18, 0);
            Grid.SetColumn(heroIcon, 0);
            heroGrid.Children.Add(heroIcon);

            var heroTexts = new StackPanel();
            heroTexts.VerticalAlignment = VerticalAlignment.Center;
            var heroTitle = T("Drivers nuevos, solo oficiales",
                              "New drivers, official only",
                              18, Palette.TextPrimary, true);
            heroTitle.FontFamily = Ui.FontDisplay;
            heroTexts.Children.Add(heroTitle);
            _updatesSummary = Ui.Text("", 13, Palette.TextSecondary, false);
            _updatesSummary.TextWrapping = TextWrapping.Wrap;
            _updatesSummary.LineHeight = 19;
            _updatesSummary.Margin = new Thickness(0, 5, 18, 0);
            heroTexts.Children.Add(_updatesSummary);
            SetUpdatesSummary(delegate
            {
                return L.T("Buscamos solo en Windows Update, la fuente oficial de Microsoft. Nada de bases de datos raras ni sustos.",
                           "We search only Windows Update, Microsoft's official source. No sketchy databases, no scare tactics.");
            });
            Grid.SetColumn(heroTexts, 1);
            heroGrid.Children.Add(heroTexts);

            var heroButtons = new StackPanel();
            heroButtons.VerticalAlignment = VerticalAlignment.Center;
            _searchUpdatesButton = new ModernButton("", "", ButtonKind.Primary);
            _searchUpdatesButton.Height = 44;
            _searchUpdatesButton.Padding = new Thickness(20, 0, 20, 0);
            _searchUpdatesButton.FontSize = 14;
            LocBtn(_searchUpdatesButton, "Buscar actualizaciones", "Check for updates");
            _searchUpdatesButton.Click += delegate { SearchUpdatesAsync(); };
            heroButtons.Children.Add(_searchUpdatesButton);

            _installButton = new ModernButton("", "", ButtonKind.Secondary);
            _installButton.Height = 40;
            _installButton.Padding = new Thickness(18, 0, 18, 0);
            _installButton.FontSize = 13.5;
            _installButton.Margin = new Thickness(0, 10, 0, 0);
            _installButton.IsEnabled = false;
            _installButton.Click += delegate { InstallSelectedAsync(); };
            heroButtons.Children.Add(_installButton);
            UpdateInstallButton();

            Grid.SetColumn(heroButtons, 2);
            heroGrid.Children.Add(heroButtons);

            Grid.SetRow(hero, 0);
            page.Children.Add(hero);

            // Franja de seguridad + selección
            var strip = new Grid();
            strip.Margin = new Thickness(2, 0, 2, 12);
            strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var safety = new StackPanel();
            safety.Orientation = Orientation.Horizontal;
            safety.VerticalAlignment = VerticalAlignment.Center;
            _restoreToggle = AddSafetyToggle(safety, "",
                "Punto de restauración", "Restore point",
                "Crear un punto de restauración antes de instalar (recomendado)",
                "Create a restore point before installing (recommended)");
            _backupToggle = AddSafetyToggle(safety, "",
                "Copia de tus drivers", "Backup of your drivers",
                "Guardar una copia de tus drivers antes de instalar (recomendado)",
                "Save a backup of your drivers before installing (recommended)");
            _restoreToggle.Toggled += delegate(bool on)
            { if (_uninstallRestoreToggle != null) _uninstallRestoreToggle.IsOn = on; };
            _backupToggle.Toggled += delegate(bool on)
            { if (_uninstallBackupToggle != null) _uninstallBackupToggle.IsOn = on; };
            AddSafetyItem(safety, "", "Una a una, solo lo marcado", "One at a time, only selected");
            Grid.SetColumn(safety, 0);
            strip.Children.Add(safety);

            var selectRow = new StackPanel();
            selectRow.Orientation = Orientation.Horizontal;
            selectRow.VerticalAlignment = VerticalAlignment.Center;
            _selectedCount = Ui.Text("", 12.5, Palette.TextMuted, false);
            _selectedCount.Margin = new Thickness(0, 0, 8, 0);
            selectRow.Children.Add(_selectedCount);
            var selectAll = new ModernButton("", "", ButtonKind.Ghost);
            selectAll.Height = 32;
            selectAll.Padding = new Thickness(10, 0, 10, 0);
            selectAll.FontSize = 12.5;
            LocBtn(selectAll, "Marcar todas", "Select all");
            selectAll.Click += delegate { SetAllSelected(true); };
            selectRow.Children.Add(selectAll);
            var selectNone = new ModernButton("", "", ButtonKind.Ghost);
            selectNone.Height = 32;
            selectNone.Padding = new Thickness(10, 0, 10, 0);
            selectNone.FontSize = 12.5;
            LocBtn(selectNone, "Ninguna", "None");
            selectNone.Click += delegate { SetAllSelected(false); };
            selectRow.Children.Add(selectNone);
            Grid.SetColumn(selectRow, 1);
            strip.Children.Add(selectRow);

            Grid.SetRow(strip, 1);
            page.Children.Add(strip);

            // Lista / estado vacío
            var listHost = new Grid();
            _updateList = new ListBox();
            _updateList.Background = Palette.Transparent;
            _updateList.BorderThickness = new Thickness(0);
            _updateList.Foreground = Palette.TextPrimary;
            _updateList.ItemsSource = _updates;
            _updateList.ItemTemplate = BuildUpdateTemplate();
            _updateList.ItemContainerStyle = Ui.ListItemStyle;
            _updateList.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            ScrollViewer.SetHorizontalScrollBarVisibility(_updateList, ScrollBarVisibility.Disabled);
            listHost.Children.Add(_updateList);

            _updatesEmpty = BuildEmptyState("", out _updatesEmptyTitle, out _updatesEmptyText);
            // Icono del estado vacío para poder cambiarlo según el caso.
            var emptyStack = (StackPanel)_updatesEmpty.Child;
            var emptyCircle = (Border)emptyStack.Children[0];
            _updatesEmptyIcon = (TextBlock)emptyCircle.Child;
            var emptyCard = new Border();
            emptyCard.Background = Palette.Surface;
            emptyCard.BorderBrush = Palette.Border;
            emptyCard.BorderThickness = new Thickness(1);
            emptyCard.CornerRadius = new CornerRadius(14);
            emptyCard.Child = _updatesEmpty;
            listHost.Children.Add(emptyCard);
            _updatesEmpty = emptyCard;

            Grid.SetRow(listHost, 2);
            page.Children.Add(listHost);
            RefreshUpdatesEmpty();
            return page;
        }

        private void AddSafetyItem(StackPanel host, string glyph, string es, string en)
        {
            var item = new StackPanel();
            item.Orientation = Orientation.Horizontal;
            item.Margin = new Thickness(0, 0, 22, 0);
            var icon = Ui.Icon(glyph, 14, Palette.EmeraldBright);
            icon.Margin = new Thickness(0, 0, 7, 0);
            item.Children.Add(icon);
            item.Children.Add(T(es, en, 12.5, Palette.TextSecondary, false));
            host.Children.Add(item);
        }

        /// <summary>
        /// Elemento de seguridad con interruptor: activado por defecto,
        /// desactivable. El estado vive en el control, así que cambiar de
        /// idioma (que solo reescribe textos) lo conserva.
        /// </summary>
        private ToggleSwitch AddSafetyToggle(StackPanel host, string glyph,
                                             string es, string en, string tipEs, string tipEn)
        {
            var item = new StackPanel();
            item.Orientation = Orientation.Horizontal;
            item.Margin = new Thickness(0, 0, 22, 0);
            var toggle = new ToggleSwitch();
            toggle.IsOn = true;
            toggle.VerticalAlignment = VerticalAlignment.Center;
            toggle.Margin = new Thickness(0, 0, 9, 0);
            ToolTipService.SetToolTip(toggle, L.T(tipEs, tipEn));
            _loc.Add(delegate { ToolTipService.SetToolTip(toggle, L.T(tipEs, tipEn)); });
            item.Children.Add(toggle);
            var icon = Ui.Icon(glyph, 14, Palette.EmeraldBright);
            icon.Margin = new Thickness(0, 0, 7, 0);
            item.Children.Add(icon);
            TextBlock label = T(es, en, 12.5, Palette.TextSecondary, false);
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Cursor = Cursors.Hand;
            label.MouseLeftButtonUp += delegate
            {
                if (toggle.IsEnabled) toggle.IsOn = !toggle.IsOn;
            };
            item.Children.Add(label);
            host.Children.Add(item);
            return toggle;
        }

        private void SetAllSelected(bool selected)
        {
            if (_busy) return;
            foreach (DriverUpdate u in _updates) u.Selected = selected;
            UpdateInstallButton();
        }

        private DataTemplate BuildUpdateTemplate()
        {
            var template = new DataTemplate();
            var card = new FrameworkElementFactory(typeof(Border));
            card.SetValue(Border.BackgroundProperty, Palette.Surface);
            card.SetValue(Border.BorderBrushProperty, Palette.Border);
            card.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            card.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
            card.SetValue(Border.PaddingProperty, new Thickness(18, 15, 18, 15));
            card.SetValue(Border.EffectProperty, Palette.SoftShadow);

            var row = new FrameworkElementFactory(typeof(Grid));
            var colCheck = new FrameworkElementFactory(typeof(ColumnDefinition));
            colCheck.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            var colMain = new FrameworkElementFactory(typeof(ColumnDefinition));
            colMain.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            var colMeta = new FrameworkElementFactory(typeof(ColumnDefinition));
            colMeta.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            row.AppendChild(colCheck);
            row.AppendChild(colMain);
            row.AppendChild(colMeta);

            var check = new FrameworkElementFactory(typeof(CheckBox));
            check.SetValue(Grid.ColumnProperty, 0);
            check.SetValue(CheckBox.TemplateProperty, Ui.CheckBoxTemplate);
            check.SetValue(FrameworkElement.WidthProperty, 26.0);
            check.SetValue(FrameworkElement.HeightProperty, 26.0);
            check.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 1, 14, 0));
            check.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
            check.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
            check.SetBinding(CheckBox.IsCheckedProperty,
                new Binding("Selected") { Mode = BindingMode.TwoWay });
            row.AppendChild(check);

            var stack = new FrameworkElementFactory(typeof(StackPanel));
            stack.SetValue(Grid.ColumnProperty, 1);

            var title = new FrameworkElementFactory(typeof(TextBlock));
            title.SetBinding(TextBlock.TextProperty, new Binding("Title"));
            title.SetValue(TextBlock.FontSizeProperty, 14.5);
            title.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            title.SetValue(TextBlock.ForegroundProperty, Palette.TextPrimary);
            title.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
            stack.AppendChild(title);

            var desc = new FrameworkElementFactory(typeof(TextBlock));
            desc.SetBinding(TextBlock.TextProperty, new Binding("Description"));
            desc.SetValue(TextBlock.FontSizeProperty, 12.5);
            desc.SetValue(TextBlock.ForegroundProperty, Palette.TextSecondary);
            desc.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
            desc.SetValue(TextBlock.LineHeightProperty, 18.0);
            desc.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 4, 0, 0));
            stack.AppendChild(desc);

            var status = new FrameworkElementFactory(typeof(TextBlock));
            status.SetBinding(TextBlock.TextProperty, new Binding("Status"));
            status.SetValue(TextBlock.FontSizeProperty, 12.5);
            status.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            status.SetValue(TextBlock.ForegroundProperty, Palette.EmeraldBright);
            status.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 6, 0, 0));
            stack.AppendChild(status);

            row.AppendChild(stack);

            var meta = new FrameworkElementFactory(typeof(StackPanel));
            meta.SetValue(Grid.ColumnProperty, 2);
            meta.SetValue(FrameworkElement.MarginProperty, new Thickness(16, 0, 0, 0));
            meta.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);

            var badge = new FrameworkElementFactory(typeof(Border));
            badge.SetValue(Border.CornerRadiusProperty, new CornerRadius(999));
            badge.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            badge.SetValue(Border.PaddingProperty, new Thickness(10, 3, 10, 4));
            badge.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            badge.SetBinding(Border.BackgroundProperty,
                new Binding("Kind") { Converter = new KindBrushConverter(true) });
            badge.SetBinding(Border.BorderBrushProperty,
                new Binding("Kind") { Converter = new KindBrushConverter(false) });
            var kindText = new FrameworkElementFactory(typeof(TextBlock));
            kindText.SetBinding(TextBlock.TextProperty, new Binding("KindText"));
            kindText.SetValue(TextBlock.FontSizeProperty, 11.5);
            kindText.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            kindText.SetBinding(TextBlock.ForegroundProperty,
                new Binding("Kind") { Converter = new KindBrushConverter(null) });
            badge.AppendChild(kindText);
            meta.AppendChild(badge);

            var size = new FrameworkElementFactory(typeof(TextBlock));
            size.SetBinding(TextBlock.TextProperty, new Binding("SizeText"));
            size.SetValue(TextBlock.FontSizeProperty, 12.0);
            size.SetValue(TextBlock.ForegroundProperty, Palette.TextMuted);
            size.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Right);
            size.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 7, 2, 0));
            meta.AppendChild(size);

            row.AppendChild(meta);
            card.AppendChild(row);
            template.VisualTree = card;
            return template;
        }

        private void RefreshUpdatesEmpty()
        {
            if (_updatesEmpty == null) return;
            bool show = _updates.Count == 0;
            _updatesEmpty.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            _updateList.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
            if (!show) return;

            if (_updatesError)
            {
                _updatesEmptyIcon.Text = "";
                _updatesEmptyIcon.Foreground = Palette.Rose;
                _updatesEmptyTitle.Text = L.T("La búsqueda no salió", "The search did not work");
                _updatesEmptyText.Text = L.T(
                    "Windows Update no respondió. Tu equipo sigue como estaba; inténtalo de nuevo cuando quieras.",
                    "Windows Update did not respond. Your computer is unchanged; try again whenever you like.");
            }
            else if (_updatesSearched)
            {
                _updatesEmptyIcon.Text = "";
                _updatesEmptyIcon.Foreground = Palette.EmeraldBright;
                _updatesEmptyTitle.Text = L.T("💚 Tu equipo está bien", "💚 Your computer is fine");
                _updatesEmptyText.Text = L.T(
                    "Windows Update no ofrece drivers nuevos para este equipo. Nada que instalar, y eso es buena noticia.",
                    "Windows Update offers no new drivers for this computer. Nothing to install, and that is good news.");
            }
            else
            {
                _updatesEmptyIcon.Text = "";
                _updatesEmptyIcon.Foreground = Palette.EmeraldBright;
                _updatesEmptyTitle.Text = L.T("Todavía no hemos buscado", "We have not searched yet");
                _updatesEmptyText.Text = L.T(
                    "Pulsa «Buscar actualizaciones» y preguntamos a Windows Update. Buscar no instala nada.",
                    "Press \"Check for updates\" and we will ask Windows Update. Searching installs nothing.");
            }
        }

        // ---------- Página 3: fabricantes ----------

        private Grid BuildVendorsPage()
        {
            var page = new Grid();
            var scroll = new ScrollViewer();
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;

            var panel = new StackPanel();
            var introCard = new Border();
            introCard.Background = Palette.HeroBackground;
            introCard.BorderBrush = Palette.EmeraldSoftBorder;
            introCard.BorderThickness = new Thickness(1);
            introCard.CornerRadius = new CornerRadius(16);
            introCard.Padding = new Thickness(24, 18, 24, 18);
            introCard.Margin = new Thickness(0, 0, 0, 16);
            var introRow = new StackPanel();
            introRow.Orientation = Orientation.Horizontal;
            Border introIcon = Ui.IconCircle("", 50, Palette.EmeraldSoftBg,
                                             Palette.EmeraldSoftBorder, Palette.EmeraldBright);
            introIcon.Margin = new Thickness(0, 0, 16, 0);
            introRow.Children.Add(introIcon);
            var introTexts = new StackPanel();
            introTexts.VerticalAlignment = VerticalAlignment.Center;
            var introTitle = T("Directo al fabricante, sin intermediarios",
                               "Straight to the manufacturer, no middlemen",
                               17, Palette.TextPrimary, true);
            introTitle.FontFamily = Ui.FontDisplay;
            introTexts.Children.Add(introTitle);
            var intro = T("Detectamos tu hardware y te dejamos los enlaces oficiales. Ahí siempre estará el driver correcto para tu equipo.",
                          "We detect your hardware and give you the official links. The right driver for your computer will always be there.",
                          13, Palette.TextSecondary, false);
            intro.TextWrapping = TextWrapping.Wrap;
            intro.LineHeight = 19;
            intro.Margin = new Thickness(0, 4, 0, 0);
            introTexts.Children.Add(intro);
            introRow.Children.Add(introTexts);
            introCard.Child = introRow;
            panel.Children.Add(introCard);

            _vendorPanel = new WrapPanel();
            _vendorPanel.Margin = new Thickness(-6, 0, -6, 0);
            panel.Children.Add(_vendorPanel);

            TextBlock emptyTitle, emptyText;
            Border empty = BuildEmptyState("", out emptyTitle, out emptyText);
            _loc.Add(delegate
            {
                emptyTitle.Text = L.T("Detectando tu hardware…", "Detecting your hardware…");
                emptyText.Text = L.T("En cuanto termine el inventario, aquí aparecerán los enlaces oficiales.",
                                     "As soon as the inventory finishes, the official links will appear here.");
            });
            emptyTitle.Text = L.T("Detectando tu hardware…", "Detecting your hardware…");
            emptyText.Text = L.T("En cuanto termine el inventario, aquí aparecerán los enlaces oficiales.",
                                 "As soon as the inventory finishes, the official links will appear here.");
            _vendorsEmpty = new Border();
            _vendorsEmpty.Background = Palette.Surface;
            _vendorsEmpty.BorderBrush = Palette.Border;
            _vendorsEmpty.BorderThickness = new Thickness(1);
            _vendorsEmpty.CornerRadius = new CornerRadius(14);
            _vendorsEmpty.Child = empty;
            panel.Children.Add(_vendorsEmpty);

            scroll.Content = panel;
            page.Children.Add(scroll);
            return page;
        }

        private void RefreshVendors()
        {
            if (_vendorPanel == null) return;
            _vendorPanel.Children.Clear();
            _vendorsEmpty.Visibility = _vendors.Count == 0
                ? Visibility.Visible : Visibility.Collapsed;

            foreach (VendorLink link in _vendors)
            {
                VendorLink captured = link;
                var stack = new StackPanel();

                var top = new StackPanel();
                top.Orientation = Orientation.Horizontal;
                string initial = captured.Name.Length > 0
                    ? captured.Name.Substring(0, 1).ToUpperInvariant() : "?";
                Border avatar = Ui.IconCircle(initial, 44, Palette.EmeraldSoftBg,
                                              Palette.EmeraldSoftBorder, Palette.EmeraldBright);
                // La inicial va en la fuente normal, no en la de iconos.
                ((TextBlock)avatar.Child).FontFamily = Ui.FontDisplay;
                ((TextBlock)avatar.Child).FontWeight = FontWeights.Bold;
                avatar.Margin = new Thickness(0, 0, 13, 0);
                top.Children.Add(avatar);
                var names = new StackPanel();
                names.VerticalAlignment = VerticalAlignment.Center;
                names.Children.Add(Ui.Text(captured.Name, 15.5, Palette.TextPrimary, true));
                var reason = Ui.Text(captured.Reason, 12.5, Palette.TextSecondary, false);
                reason.Margin = new Thickness(0, 2, 0, 0);
                names.Children.Add(reason);
                top.Children.Add(names);
                stack.Children.Add(top);

                var bottom = new Grid();
                bottom.Margin = new Thickness(0, 15, 0, 0);
                bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var host = Ui.Text(HostOf(captured.Url), 11.5, Palette.TextMuted, false);
                host.TextTrimming = TextTrimming.CharacterEllipsis;
                Grid.SetColumn(host, 0);
                bottom.Children.Add(host);
                var open = new ModernButton("", "", ButtonKind.Tinted);
                open.Height = 36;
                open.Padding = new Thickness(16, 0, 16, 0);
                open.FontSize = 13;
                open.SetButtonText(L.T("Abrir oficial", "Open official"));
                open.Click += delegate { BackupService.OpenUrl(captured.Url); };
                Grid.SetColumn(open, 1);
                bottom.Children.Add(open);
                stack.Children.Add(bottom);

                Border card = Ui.Card(stack, 18);
                card.Width = 400;
                card.Margin = new Thickness(6, 0, 6, 12);
                _vendorPanel.Children.Add(card);
            }
        }

        private static string HostOf(string url)
        {
            try
            {
                if (url.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase))
                    return "Windows · Configuración";
                return new Uri(url).Host;
            }
            catch { return url; }
        }

        // ---------- Página 4: historial y reversión ----------

        private Grid BuildHistoryPage()
        {
            var page = new Grid();
            var scroll = new ScrollViewer();
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;

            var panel = new StackPanel();

            // Guía de reversión
            var guideCard = new Border();
            guideCard.Background = Palette.HeroBackground;
            guideCard.BorderBrush = Palette.EmeraldSoftBorder;
            guideCard.BorderThickness = new Thickness(1);
            guideCard.CornerRadius = new CornerRadius(16);
            guideCard.Padding = new Thickness(24, 18, 24, 18);
            guideCard.Margin = new Thickness(0, 0, 0, 16);
            var guideStack = new StackPanel();
            var guideTitle = T("Si algo va mal, se deshace", "If anything goes wrong, undo it",
                               17, Palette.TextPrimary, true);
            guideTitle.FontFamily = Ui.FontDisplay;
            guideStack.Children.Add(guideTitle);
            var guide = T("Si dejaste activados el punto de restauración y la copia de drivers, se crean antes de instalar. Para revertir uno: Administrador de dispositivos → clic derecho en el dispositivo → Propiedades → Controlador → Revertir al controlador anterior. Si el equipo no arranca bien, usa Restaurar sistema con el punto que creamos.",
                          "If you left the restore point and driver backup switched on, they are created before installing. To roll one back: Device Manager → right-click the device → Properties → Driver → Roll Back Driver. If the computer does not start well, use System Restore with the point we created.",
                          13, Palette.TextSecondary, false);
            guide.TextWrapping = TextWrapping.Wrap;
            guide.LineHeight = 19;
            guide.Margin = new Thickness(0, 6, 0, 0);
            guideStack.Children.Add(guide);

            var buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.Margin = new Thickness(0, 16, 0, 0);
            buttons.Children.Add(HistoryButton("", "Administrador de dispositivos", "Device Manager",
                delegate { BackupService.OpenDeviceManager(); }));
            buttons.Children.Add(HistoryButton("", "Restaurar sistema", "System Restore",
                delegate { BackupService.OpenSystemRestore(); }));
            buttons.Children.Add(HistoryButton("", "Carpeta de copias", "Backups folder",
                delegate { BackupService.OpenFolder(""); }));
            guideStack.Children.Add(buttons);
            guideCard.Child = guideStack;
            panel.Children.Add(guideCard);

            var historyTitle = T("Instalado con DriverNest", "Installed with DriverNest",
                                 15, Palette.TextPrimary, true);
            historyTitle.FontFamily = Ui.FontDisplay;
            historyTitle.Margin = new Thickness(2, 4, 0, 12);
            panel.Children.Add(historyTitle);

            _historyPanel = new StackPanel();
            panel.Children.Add(_historyPanel);

            scroll.Content = panel;
            page.Children.Add(scroll);
            RefreshHistory();
            return page;
        }

        private ModernButton HistoryButton(string glyph, string es, string en, Action onClick)
        {
            var button = new ModernButton("", glyph, ButtonKind.Secondary);
            button.Height = 40;
            button.Padding = new Thickness(16, 0, 16, 0);
            button.FontSize = 13;
            button.Margin = new Thickness(0, 0, 12, 0);
            LocBtn(button, es, en);
            button.Click += delegate { onClick(); };
            return button;
        }

        private void RefreshHistory()
        {
            if (_historyPanel == null) return;
            _historyPanel.Children.Clear();
            List<HistoryEntry> history = BackupService.LoadHistory();
            if (history.Count == 0)
            {
                TextBlock title, text;
                Border empty = BuildEmptyState("", out title, out text);
                title.Text = L.T("Nada instalado todavía", "Nothing installed yet");
                text.Text = L.T("Todavía no se ha instalado nada con DriverNest. Y eso está bien.",
                                "Nothing has been installed with DriverNest yet. And that is fine.");
                var card = new Border();
                card.Background = Palette.Surface;
                card.BorderBrush = Palette.Border;
                card.BorderThickness = new Thickness(1);
                card.CornerRadius = new CornerRadius(14);
                card.Child = empty;
                _historyPanel.Children.Add(card);
                return;
            }
            foreach (HistoryEntry entry in history)
            {
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Border icon = Ui.IconCircle("", 40, Palette.EmeraldSoftBg,
                                            Palette.EmeraldSoftBorder, Palette.EmeraldBright);
                icon.Margin = new Thickness(0, 0, 14, 0);
                icon.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(icon, 0);
                row.Children.Add(icon);

                var texts = new StackPanel();
                texts.VerticalAlignment = VerticalAlignment.Center;
                var entryTitle = Ui.Text(entry.Title, 14, Palette.TextPrimary, true);
                entryTitle.TextWrapping = TextWrapping.Wrap;
                texts.Children.Add(entryTitle);
                var entryWhen = Ui.Text(entry.When.ToString("yyyy-MM-dd HH:mm"),
                                        12, Palette.TextMuted, false);
                entryWhen.Margin = new Thickness(0, 3, 0, 0);
                texts.Children.Add(entryWhen);
                Grid.SetColumn(texts, 1);
                row.Children.Add(texts);

                var resultLabel = Ui.Text(entry.Result, 12, Palette.EmeraldBright, true);
                Border resultBadge = Ui.Badge(resultLabel, Palette.EmeraldSoftBg,
                                              Palette.EmeraldSoftBorder);
                resultBadge.Margin = new Thickness(14, 0, 0, 0);
                Grid.SetColumn(resultBadge, 2);
                row.Children.Add(resultBadge);

                Border card = Ui.Card(row, 16);
                card.Margin = new Thickness(0, 0, 0, 10);
                _historyPanel.Children.Add(card);
            }
        }

        // ---------- Página 4: desinstalar (almacén de drivers) ----------

        private Grid BuildUninstallPage()
        {
            var page = new Grid();
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Aviso visible de riesgo
            var warning = new Border();
            warning.Background = Palette.AmberSoftBg;
            warning.BorderBrush = Palette.AmberSoftBorder;
            warning.BorderThickness = new Thickness(1);
            warning.CornerRadius = new CornerRadius(12);
            warning.Padding = new Thickness(16, 11, 16, 11);
            warning.Margin = new Thickness(0, 0, 0, 12);
            var warningRow = new StackPanel();
            warningRow.Orientation = Orientation.Horizontal;
            var warningIcon = Ui.Icon("", 16, Palette.Amber);
            warningIcon.Margin = new Thickness(0, 0, 10, 0);
            warningRow.Children.Add(warningIcon);
            var warningText = T("⚠️ Desinstala bajo tu propio riesgo. Los drivers en uso están protegidos y no se pueden quitar; aun así, revisa bien antes de confirmar.",
                                "⚠️ Uninstall at your own risk. Drivers in use are protected and cannot be removed; still, double-check before confirming.",
                                13, Palette.TextPrimary, true);
            warningText.TextWrapping = TextWrapping.Wrap;
            warningRow.Children.Add(warningText);
            warning.Child = warningRow;
            Grid.SetRow(warning, 0);
            page.Children.Add(warning);

            // Tarjeta principal
            var hero = new Border();
            hero.Background = Palette.HeroBackground;
            hero.BorderBrush = Palette.EmeraldSoftBorder;
            hero.BorderThickness = new Thickness(1);
            hero.CornerRadius = new CornerRadius(16);
            hero.Padding = new Thickness(24, 20, 24, 20);
            hero.Effect = Palette.CardShadow;
            hero.Margin = new Thickness(0, 0, 0, 14);

            var heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            hero.Child = heroGrid;

            Border heroIcon = Ui.IconCircle("", 58, Palette.EmeraldSoftBg,
                                            Palette.EmeraldSoftBorder, Palette.EmeraldBright);
            heroIcon.VerticalAlignment = VerticalAlignment.Center;
            heroIcon.Margin = new Thickness(0, 0, 18, 0);
            Grid.SetColumn(heroIcon, 0);
            heroGrid.Children.Add(heroIcon);

            var heroTexts = new StackPanel();
            heroTexts.VerticalAlignment = VerticalAlignment.Center;
            var heroTitle = T("Limpia el almacén de drivers",
                              "Clean the driver store",
                              18, Palette.TextPrimary, true);
            heroTitle.FontFamily = Ui.FontDisplay;
            heroTexts.Children.Add(heroTitle);
            _packagesSummary = Ui.Text("", 13, Palette.TextSecondary, false);
            _packagesSummary.TextWrapping = TextWrapping.Wrap;
            _packagesSummary.LineHeight = 19;
            _packagesSummary.Margin = new Thickness(0, 5, 18, 0);
            heroTexts.Children.Add(_packagesSummary);
            SetPackagesSummary(delegate
            {
                return L.T("Paquetes guardados en Windows (oemXX.inf), como en DriverStore Explorer. Marca uno, varios o todos los seguros.",
                           "Packages stored in Windows (oemXX.inf), like in DriverStore Explorer. Select one, several, or all the safe ones.");
            });
            Grid.SetColumn(heroTexts, 1);
            heroGrid.Children.Add(heroTexts);

            var heroButtons = new StackPanel();
            heroButtons.VerticalAlignment = VerticalAlignment.Center;
            _refreshPackagesButton = new ModernButton("", "", ButtonKind.Primary);
            _refreshPackagesButton.Height = 44;
            _refreshPackagesButton.Padding = new Thickness(20, 0, 20, 0);
            _refreshPackagesButton.FontSize = 14;
            LocBtn(_refreshPackagesButton, "Leer almacén", "Read store");
            _refreshPackagesButton.Click += delegate { LoadPackagesAsync(); };
            heroButtons.Children.Add(_refreshPackagesButton);

            _uninstallButton = new ModernButton("", "", ButtonKind.Secondary);
            _uninstallButton.Height = 40;
            _uninstallButton.Padding = new Thickness(18, 0, 18, 0);
            _uninstallButton.FontSize = 13.5;
            _uninstallButton.Margin = new Thickness(0, 10, 0, 0);
            _uninstallButton.IsEnabled = false;
            _uninstallButton.Click += delegate { UninstallSelectedAsync(); };
            heroButtons.Children.Add(_uninstallButton);
            UpdateUninstallButton();

            Grid.SetColumn(heroButtons, 2);
            heroGrid.Children.Add(heroButtons);

            Grid.SetRow(hero, 1);
            page.Children.Add(hero);

            // Franja de seguridad + selección
            var strip = new Grid();
            strip.Margin = new Thickness(2, 0, 2, 12);
            strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var safety = new StackPanel();
            safety.Orientation = Orientation.Horizontal;
            safety.VerticalAlignment = VerticalAlignment.Center;
            _uninstallRestoreToggle = AddSafetyToggle(safety, "",
                "Punto de restauración", "Restore point",
                "Crear un punto de restauración antes de desinstalar (recomendado)",
                "Create a restore point before uninstalling (recommended)");
            _uninstallBackupToggle = AddSafetyToggle(safety, "",
                "Copia de tus drivers", "Backup of your drivers",
                "Exportar los paquetes a desinstalar para poder reinstalarlos (recomendado)",
                "Export the packages to uninstall so they can be reinstalled (recommended)");
            _forceToggle = AddSafetyToggle(safety, "",
                "Forzar", "Force",
                "Usar /force de pnputil. Solo si Windows se niega; nunca sobre drivers en uso.",
                "Use pnputil /force. Only if Windows refuses; never on drivers in use.");
            _forceToggle.IsOn = false;
            // Los interruptores de seguridad se comparten con Actualizaciones.
            _uninstallRestoreToggle.Toggled += delegate(bool on)
            { if (_restoreToggle != null) _restoreToggle.IsOn = on; };
            _uninstallBackupToggle.Toggled += delegate(bool on)
            { if (_backupToggle != null) _backupToggle.IsOn = on; };
            Grid.SetColumn(safety, 0);
            strip.Children.Add(safety);

            var selectRow = new StackPanel();
            selectRow.Orientation = Orientation.Horizontal;
            selectRow.VerticalAlignment = VerticalAlignment.Center;
            _packagesSelectedCount = Ui.Text("", 12.5, Palette.TextMuted, false);
            _packagesSelectedCount.Margin = new Thickness(0, 0, 8, 0);
            selectRow.Children.Add(_packagesSelectedCount);
            selectRow.Children.Add(PackageSelectButton("Antiguos", "Old ones",
                delegate { SelectPackages(delegate(DriverPackage pkg) { return pkg.IsOldDuplicate; }); }));
            selectRow.Children.Add(PackageSelectButton("No usados", "Unused",
                delegate { SelectPackages(delegate(DriverPackage pkg) { return !pkg.InUse; }); }));
            selectRow.Children.Add(PackageSelectButton("Todos los seguros", "All safe ones",
                delegate { SelectPackages(delegate(DriverPackage pkg) { return pkg.CanSelect; }); }));
            selectRow.Children.Add(PackageSelectButton("Ninguno", "None",
                delegate { SelectPackages(delegate(DriverPackage pkg) { return false; }); }));
            Grid.SetColumn(selectRow, 1);
            strip.Children.Add(selectRow);

            Grid.SetRow(strip, 2);
            page.Children.Add(strip);

            // Buscador + lista / estado vacío
            var listArea = new Grid();
            listArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            listArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var searchHost = new Grid();
            searchHost.Height = 38;
            searchHost.Margin = new Thickness(0, 0, 0, 12);
            _packageSearchBox = new TextBox();
            _packageSearchBox.FontSize = 13;
            _packageSearchBox.FontFamily = Ui.FontBody;
            _packageSearchBox.Padding = new Thickness(34, 0, 10, 0);
            _packageSearchBox.VerticalContentAlignment = VerticalAlignment.Center;
            _packageSearchBox.Background = Palette.Input;
            _packageSearchBox.Foreground = Palette.TextPrimary;
            _packageSearchBox.CaretBrush = Palette.EmeraldBright;
            _packageSearchBox.BorderBrush = Palette.BorderStrong;
            _packageSearchBox.BorderThickness = new Thickness(1);
            _packageSearchBox.TextChanged += delegate
            {
                _packageSearchHint.Visibility = string.IsNullOrEmpty(_packageSearchBox.Text)
                    ? Visibility.Visible : Visibility.Collapsed;
                ApplyPackageFilter();
            };
            searchHost.Children.Add(_packageSearchBox);
            var searchIcon = Ui.Icon("", 14, Palette.TextMuted);
            searchIcon.HorizontalAlignment = HorizontalAlignment.Left;
            searchIcon.Margin = new Thickness(12, 0, 0, 0);
            searchIcon.IsHitTestVisible = false;
            searchHost.Children.Add(searchIcon);
            _packageSearchHint = T("Buscar paquete, proveedor o clase…",
                                   "Search package, provider or class…",
                                   13, Palette.TextMuted, false);
            _packageSearchHint.Margin = new Thickness(34, 0, 0, 0);
            _packageSearchHint.IsHitTestVisible = false;
            searchHost.Children.Add(_packageSearchHint);
            Grid.SetRow(searchHost, 0);
            listArea.Children.Add(searchHost);

            var listHost = new Grid();
            _packageList = new ListBox();
            _packageList.Background = Palette.Transparent;
            _packageList.BorderThickness = new Thickness(0);
            _packageList.Foreground = Palette.TextPrimary;
            _packageList.ItemsSource = _packages;
            _packageList.ItemTemplate = BuildPackageTemplate();
            _packageList.ItemContainerStyle = Ui.ListItemStyle;
            _packageList.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            ScrollViewer.SetHorizontalScrollBarVisibility(_packageList, ScrollBarVisibility.Disabled);
            listHost.Children.Add(_packageList);

            Border emptyInner = BuildEmptyState("", out _packagesEmptyTitle, out _packagesEmptyText);
            var emptyCard = new Border();
            emptyCard.Background = Palette.Surface;
            emptyCard.BorderBrush = Palette.Border;
            emptyCard.BorderThickness = new Thickness(1);
            emptyCard.CornerRadius = new CornerRadius(14);
            emptyCard.Child = emptyInner;
            listHost.Children.Add(emptyCard);
            _packagesEmpty = emptyCard;

            Grid.SetRow(listHost, 1);
            listArea.Children.Add(listHost);

            Grid.SetRow(listArea, 3);
            page.Children.Add(listArea);
            RefreshPackagesEmpty();
            return page;
        }

        private ModernButton PackageSelectButton(string es, string en, Action onClick)
        {
            var button = new ModernButton("", "", ButtonKind.Ghost);
            button.Height = 32;
            button.Padding = new Thickness(10, 0, 10, 0);
            button.FontSize = 12.5;
            LocBtn(button, es, en);
            button.Click += delegate { onClick(); };
            return button;
        }

        private void SelectPackages(Func<DriverPackage, bool> predicate)
        {
            if (_busy) return;
            foreach (DriverPackage pkg in _packages)
                pkg.Selected = predicate(pkg); // los protegidos nunca se marcan
            UpdateUninstallButton();
        }

        private DataTemplate BuildPackageTemplate()
        {
            var template = new DataTemplate();
            var card = new FrameworkElementFactory(typeof(Border));
            card.SetValue(Border.BackgroundProperty, Palette.Surface);
            card.SetValue(Border.BorderBrushProperty, Palette.Border);
            card.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            card.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
            card.SetValue(Border.PaddingProperty, new Thickness(18, 13, 18, 13));
            card.SetValue(Border.EffectProperty, Palette.SoftShadow);

            var row = new FrameworkElementFactory(typeof(Grid));
            var colCheck = new FrameworkElementFactory(typeof(ColumnDefinition));
            colCheck.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            var colMain = new FrameworkElementFactory(typeof(ColumnDefinition));
            colMain.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            var colMeta = new FrameworkElementFactory(typeof(ColumnDefinition));
            colMeta.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            row.AppendChild(colCheck);
            row.AppendChild(colMain);
            row.AppendChild(colMeta);

            var check = new FrameworkElementFactory(typeof(CheckBox));
            check.SetValue(Grid.ColumnProperty, 0);
            check.SetValue(CheckBox.TemplateProperty, Ui.CheckBoxTemplate);
            check.SetValue(FrameworkElement.WidthProperty, 26.0);
            check.SetValue(FrameworkElement.HeightProperty, 26.0);
            check.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 1, 14, 0));
            check.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
            check.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
            check.SetBinding(CheckBox.IsCheckedProperty,
                new Binding("Selected") { Mode = BindingMode.TwoWay });
            check.SetBinding(UIElement.IsEnabledProperty, new Binding("CanSelect"));
            row.AppendChild(check);

            var stack = new FrameworkElementFactory(typeof(StackPanel));
            stack.SetValue(Grid.ColumnProperty, 1);

            var title = new FrameworkElementFactory(typeof(TextBlock));
            title.SetBinding(TextBlock.TextProperty, new Binding("Title"));
            title.SetValue(TextBlock.FontSizeProperty, 14.5);
            title.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            title.SetValue(TextBlock.ForegroundProperty, Palette.TextPrimary);
            title.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
            stack.AppendChild(title);

            var meta = new FrameworkElementFactory(typeof(TextBlock));
            meta.SetBinding(TextBlock.TextProperty, new Binding("MetaText"));
            meta.SetValue(TextBlock.FontSizeProperty, 12.5);
            meta.SetValue(TextBlock.ForegroundProperty, Palette.TextSecondary);
            meta.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
            meta.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 3, 0, 0));
            stack.AppendChild(meta);

            var state = new FrameworkElementFactory(typeof(TextBlock));
            state.SetBinding(TextBlock.TextProperty, new Binding("StateText"));
            state.SetValue(TextBlock.FontSizeProperty, 12.5);
            state.SetBinding(TextBlock.ForegroundProperty,
                new Binding("IsProtected") { Converter = new ProtectedBrushConverter() });
            state.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
            state.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 3, 0, 0));
            stack.AppendChild(state);

            var status = new FrameworkElementFactory(typeof(TextBlock));
            status.SetBinding(TextBlock.TextProperty, new Binding("Status"));
            status.SetValue(TextBlock.FontSizeProperty, 12.5);
            status.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            status.SetValue(TextBlock.ForegroundProperty, Palette.EmeraldBright);
            status.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 5, 0, 0));
            stack.AppendChild(status);

            row.AppendChild(stack);

            var badgeHost = new FrameworkElementFactory(typeof(StackPanel));
            badgeHost.SetValue(Grid.ColumnProperty, 2);
            badgeHost.SetValue(FrameworkElement.MarginProperty, new Thickness(16, 0, 0, 0));
            var badge = new FrameworkElementFactory(typeof(Border));
            badge.SetValue(Border.CornerRadiusProperty, new CornerRadius(999));
            badge.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            badge.SetValue(Border.PaddingProperty, new Thickness(10, 3, 10, 4));
            badge.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            badge.SetBinding(Border.BackgroundProperty,
                new Binding("BadgeText") { Converter = new PackageBadgeConverter(true) });
            badge.SetBinding(Border.BorderBrushProperty,
                new Binding("BadgeText") { Converter = new PackageBadgeConverter(false) });
            var badgeText = new FrameworkElementFactory(typeof(TextBlock));
            badgeText.SetBinding(TextBlock.TextProperty, new Binding("BadgeText"));
            badgeText.SetValue(TextBlock.FontSizeProperty, 11.5);
            badgeText.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            badgeText.SetBinding(TextBlock.ForegroundProperty,
                new Binding("BadgeText") { Converter = new PackageBadgeConverter(null) });
            badge.AppendChild(badgeText);
            badgeHost.AppendChild(badge);
            row.AppendChild(badgeHost);

            card.AppendChild(row);
            template.VisualTree = card;
            return template;
        }

        private void ApplyPackageFilter()
        {
            ICollectionView view = CollectionViewSource.GetDefaultView(_packages);
            if (view == null) return;
            string query = (_packageSearchBox.Text ?? "").Trim();
            view.Filter = delegate(object item)
            {
                var pkg = item as DriverPackage;
                if (pkg == null) return false;
                if (query.Length == 0) return true;
                return Contains(pkg.PublishedName, query) || Contains(pkg.OriginalName, query) ||
                       Contains(pkg.Provider, query) || Contains(pkg.ClassName, query) ||
                       Contains(pkg.UsedBy, query);
            };
            view.Refresh();
            RefreshPackagesEmpty();
        }

        private void RefreshPackagesEmpty()
        {
            if (_packagesEmpty == null) return;
            ICollectionView view = CollectionViewSource.GetDefaultView(_packages);
            int visible = 0;
            if (view != null) foreach (object item in view) visible++;
            bool show = visible == 0;
            _packagesEmpty.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            _packageList.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
            if (!show) return;
            if (_packagesError)
            {
                _packagesEmptyTitle.Text = L.T("No se pudo leer el almacén", "Could not read the store");
                _packagesEmptyText.Text = L.T("pnputil no respondió. Tu equipo sigue como estaba.",
                                              "pnputil did not respond. Your computer is unchanged.");
            }
            else if (!_packagesLoaded)
            {
                _packagesEmptyTitle.Text = L.T("Leyendo el almacén…", "Reading the store…");
                _packagesEmptyText.Text = L.T("Un momento, estamos listando los paquetes oemXX.inf.",
                                              "One moment, we are listing the oemXX.inf packages.");
            }
            else if (_packages.Count == 0)
            {
                _packagesEmptyTitle.Text = L.T("Almacén limpio", "Store is clean");
                _packagesEmptyText.Text = L.T("No hay paquetes de terceros guardados. Nada que desinstalar.",
                                              "No third-party packages stored. Nothing to uninstall.");
            }
            else
            {
                _packagesEmptyTitle.Text = L.T("Sin resultados", "No results");
                _packagesEmptyText.Text = L.T("Ningún paquete coincide con la búsqueda.",
                                              "No package matches the search.");
            }
        }

        private void SetPackagesSummary(Func<string> text)
        {
            _packagesSummaryFn = text;
            if (_packagesSummary != null) _packagesSummary.Text = text();
        }

        private int SelectedPackagesCount()
        {
            int n = 0;
            foreach (DriverPackage pkg in _packages) if (pkg.Selected) n++;
            return n;
        }

        private void UpdateUninstallButton()
        {
            if (_uninstallButton == null) return;
            int n = SelectedPackagesCount();
            string text = L.T("Desinstalar seleccionados", "Uninstall selected");
            if (n > 0) text += " (" + n + ")";
            _uninstallButton.SetButtonText(text);
            _uninstallButton.IsEnabled = !_busy && n > 0;
            if (_packagesSelectedCount != null)
            {
                int safe = 0;
                foreach (DriverPackage pkg in _packages) if (pkg.CanSelect) safe++;
                _packagesSelectedCount.Text = _packages.Count == 0 ? "" :
                    n + L.T(" de ", " of ") + safe + L.T(" seguro(s)", " safe");
            }
        }

        private void LoadPackagesAsync()
        {
            if (_busy) return;
            SetBusy(true);
            _progress.IsIndeterminate = true;
            SetStatus(delegate
            {
                return L.T("Leyendo el almacén de drivers…", "Reading the driver store…");
            });
            Task.Factory.StartNew(delegate { return DriverStoreService.ListPackages(); })
                .ContinueWith(delegate(Task<DriverStoreService.ListOutcome> task)
                {
                    _progress.IsIndeterminate = false;
                    DriverStoreService.ListOutcome outcome = task.Result;
                    _packages.Clear();
                    foreach (DriverPackage pkg in outcome.Packages)
                    {
                        pkg.PropertyChanged += delegate(object sender, PropertyChangedEventArgs e)
                        {
                            if (e.PropertyName == "Selected") UpdateUninstallButton();
                        };
                        _packages.Add(pkg);
                    }
                    _packagesLoaded = true;
                    _packagesError = outcome.Error.Length > 0;

                    int total = _packages.Count, inUse = 0, old = 0;
                    long freeBytes = 0;
                    foreach (DriverPackage pkg in _packages)
                    {
                        if (pkg.InUse) inUse++;
                        if (pkg.IsOldDuplicate) old++;
                        if (!pkg.InUse) freeBytes += pkg.SizeBytes;
                    }
                    int freeCount = total - inUse;
                    string freeSize = freeBytes > 0
                        ? "  ·  " + (freeBytes / 1048576.0).ToString("0") + " MB" : "";
                    if (_packagesError)
                    {
                        string error = outcome.Error;
                        SetPackagesSummary(delegate
                        {
                            return L.T("No se pudo leer el almacén: ", "Could not read the store: ") + error;
                        });
                    }
                    else
                    {
                        SetPackagesSummary(delegate
                        {
                            return total + L.T(" paquete(s): ", " package(s): ") + inUse +
                                L.T(" en uso (protegidos), ", " in use (protected), ") + freeCount +
                                L.T(" desinstalable(s), ", " removable, ") + old +
                                L.T(" antiguo(s)", " old") + freeSize + ".";
                        });
                    }
                    SetStatus(delegate { return L.T("Almacén leído.", "Store read."); });
                    SetBusy(false);
                    ApplyPackageFilter();
                    UpdateUninstallButton();
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void UninstallSelectedAsync()
        {
            if (_busy) return;
            var selected = new List<DriverPackage>();
            foreach (DriverPackage pkg in _packages)
                if (pkg.Selected && pkg.CanSelect) selected.Add(pkg);
            if (selected.Count == 0) return;

            bool wantRestore = _uninstallRestoreToggle == null || _uninstallRestoreToggle.IsOn;
            bool wantBackup = _uninstallBackupToggle == null || _uninstallBackupToggle.IsOn;
            bool force = _forceToggle != null && _forceToggle.IsOn;

            var lines = new System.Text.StringBuilder();
            int shown = Math.Min(selected.Count, 12);
            for (int i = 0; i < shown; i++)
                lines.AppendLine("• " + selected[i].Title + "  (" + selected[i].Provider + ")");
            if (selected.Count > shown)
                lines.AppendLine(L.T("…y ", "…and ") + (selected.Count - shown) + L.T(" más.", " more."));

            string safety = wantRestore && wantBackup
                ? L.T("Antes se creará un punto de restauración y se exportarán los paquetes a la carpeta de copias, para poder reinstalarlos.",
                      "First a restore point will be created and the packages exported to the backups folder, so they can be reinstalled.")
                : wantRestore
                    ? L.T("Antes se creará un punto de restauración (sin exportar los paquetes).",
                          "First a restore point will be created (packages will not be exported).")
                    : wantBackup
                        ? L.T("Antes se exportarán los paquetes a la carpeta de copias (sin punto de restauración).",
                              "First the packages will be exported to the backups folder (no restore point).")
                        : L.T("Sin punto de restauración ni copia previa.",
                              "No restore point and no backup first.");
            string confirm = L.T("⚠️ Desinstala bajo tu propio riesgo.\n\n",
                                 "⚠️ Uninstall at your own risk.\n\n") +
                (Program.Simulate
                    ? L.T("Modo simulación: no se desinstalará nada real.\n\n",
                          "Simulation mode: nothing real will be uninstalled.\n\n")
                    : "") +
                L.T("Se desinstalarán ", "These ") + selected.Count +
                L.T(" paquete(s), uno a uno:\n", " package(s) will be uninstalled, one at a time:\n") +
                lines.ToString() + "\n" + safety + "\n" +
                L.T("Los drivers en uso están protegidos y no se tocan. ¿Seguir?",
                    "Drivers in use are protected and will not be touched. Continue?");
            if (MessageBox.Show(confirm, "DriverNest", MessageBoxButton.YesNo,
                                MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            if (force && MessageBox.Show(
                    L.T("⚠️ Desinstala bajo tu propio riesgo.\n\nHas activado FORZAR (/force). Windows quitará los paquetes aunque se resista. Nunca se forzará un driver en uso, pero un paquete forzado puede dejar un dispositivo sin driver al conectarlo. ¿Forzar de verdad?",
                        "⚠️ Uninstall at your own risk.\n\nYou switched FORCE (/force) on. Windows will remove the packages even if it resists. A driver in use will never be forced, but a forced package may leave a device without a driver when connected. Really force it?"),
                    "DriverNest", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            SetBusy(true);
            _progress.IsIndeterminate = false;
            _progress.Value = 0;

            Task.Factory.StartNew(delegate
            {
                string restoreMessage = "";
                if (wantRestore)
                {
                    ReportStatus(L.T("Creando punto de restauración…", "Creating restore point…"));
                    restoreMessage = BackupService.CreateRestorePoint();
                }
                string backupFolder = "";
                if (wantBackup)
                {
                    backupFolder = System.IO.Path.Combine(BackupService.BackupRoot,
                        "desinstalados-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                }
                if (restoreMessage.Length > 0) ReportStatus(restoreMessage);

                int done = 0;
                var removed = new List<DriverPackage>();
                foreach (DriverPackage pkg in selected)
                {
                    DriverPackage current = pkg;
                    Dispatcher.Invoke(new Action(delegate
                    {
                        current.Status = L.T("En curso…", "In progress…");
                    }));
                    if (wantBackup)
                    {
                        ReportStatus(L.T("Exportando copia de ", "Exporting backup of ") +
                                     current.PublishedName + "…");
                        DriverStoreService.ExportOne(current, backupFolder);
                    }
                    ReportStatus(L.T("Desinstalando ", "Uninstalling ") + current.Title + "…");
                    string result;
                    try { result = DriverStoreService.DeleteOne(current, force); }
                    catch (Exception ex) { result = L.T("Error: ", "Error: ") + ex.Message; }
                    bool ok = result.Contains("✓");
                    Dispatcher.Invoke(new Action(delegate
                    {
                        current.Status = result;
                        _progress.Value = (done + 1.0) / selected.Count * 100.0;
                    }));
                    BackupService.AddHistory(
                        L.T("Desinstalar ", "Uninstall ") + current.Title, result, backupFolder);
                    if (ok) removed.Add(current);
                    done++;
                }
                Dispatcher.Invoke(new Action(delegate
                {
                    foreach (DriverPackage pkg in removed) _packages.Remove(pkg);
                    ApplyPackageFilter();
                }));
            }).ContinueWith(delegate(Task task)
            {
                RefreshHistory();
                SetBusy(false);
                UpdateUninstallButton();
                SetStatus(delegate
                {
                    return L.T("Terminado. Si algo va mal, en Historial tienes la copia y cómo recuperarlo.",
                               "Done. If anything goes wrong, History has the backup and how to recover.");
                });
                if (task.IsFaulted && task.Exception != null)
                {
                    MessageBox.Show(task.Exception.GetBaseException().Message, "DriverNest",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        // ---------- Estado / lógica ----------

        private void SetStatus(Func<string> text)
        {
            _statusFn = text;
            if (_statusText != null) _statusText.Text = text();
        }

        private void SetDriversSummary(Func<string> text)
        {
            _driversSummaryFn = text;
            if (_driversSummary != null) _driversSummary.Text = text();
        }

        private void SetUpdatesSummary(Func<string> text)
        {
            _updatesSummaryFn = text;
            if (_updatesSummary != null) _updatesSummary.Text = text();
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _searchUpdatesButton.IsEnabled = !busy;
            if (_restoreToggle != null) _restoreToggle.IsEnabled = !busy;
            if (_backupToggle != null) _backupToggle.IsEnabled = !busy;
            if (_refreshPackagesButton != null) _refreshPackagesButton.IsEnabled = !busy;
            if (_uninstallRestoreToggle != null) _uninstallRestoreToggle.IsEnabled = !busy;
            if (_uninstallBackupToggle != null) _uninstallBackupToggle.IsEnabled = !busy;
            if (_forceToggle != null) _forceToggle.IsEnabled = !busy;
            UpdateUninstallButton();
            _statusDot.Background = busy ? Palette.Amber : Palette.Emerald;
            _progress.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            if (!busy) _progress.Value = 0;
            UpdateInstallButton();
        }

        private int SelectedCount()
        {
            int n = 0;
            foreach (DriverUpdate u in _updates) if (u.Selected) n++;
            return n;
        }

        private void UpdateInstallButton()
        {
            if (_installButton == null) return;
            int n = SelectedCount();
            string text = L.T("Instalar seleccionadas", "Install selected");
            if (n > 0) text += " (" + n + ")";
            _installButton.SetButtonText(text);
            _installButton.IsEnabled = !_busy && _updatesSearched && n > 0;
            if (_selectedCount != null)
            {
                _selectedCount.Text = _updates.Count == 0 ? "" :
                    n + L.T(" de ", " of ") + _updates.Count +
                    L.T(" seleccionada(s)", " selected");
            }
        }

        private void LoadDriversAsync()
        {
            SetStatus(delegate { return L.T("Leyendo tus drivers…", "Reading your drivers…"); });
            Task.Factory.StartNew(delegate { return DriverScanner.Scan(); })
                .ContinueWith(delegate(Task<ScanResult> task)
                {
                    ScanResult result = task.Result;
                    _drivers.Clear();
                    foreach (DriverInfo d in result.Drivers) _drivers.Add(d);

                    var categories = new List<string>();
                    int signed = 0;
                    foreach (DriverInfo d in result.Drivers)
                    {
                        string c = d.DeviceClass ?? "";
                        if (c.Length > 0 && !categories.Contains(c)) categories.Add(c);
                        if (d.Signed) signed++;
                    }
                    categories.Sort();

                    string keep = _categoryBox.SelectedIndex > 0
                        ? Convert.ToString(_categoryBox.SelectedItem) : "";
                    _suppressCategory = true;
                    _categoryBox.Items.Clear();
                    _categoryBox.Items.Add(L.T("Todas las categorías", "All categories"));
                    foreach (string c in categories) _categoryBox.Items.Add(c);
                    _categoryBox.SelectedIndex = keep.Length > 0 && categories.Contains(keep)
                        ? categories.IndexOf(keep) + 1 : 0;
                    _suppressCategory = false;

                    _vendors.Clear();
                    _vendors.AddRange(result.Vendors);
                    RefreshVendors();

                    _computerLabel = (result.ComputerMaker + " " + result.ComputerModel).Trim();
                    _statTotal.Text = result.Drivers.Count.ToString();
                    _statSigned.Text = signed.ToString();
                    _statCategories.Text = categories.Count.ToString();
                    _statComputer.Text = _computerLabel.Length > 0 ? _computerLabel : "—";
                    _statComputer.ToolTip = _computerLabel;

                    if (result.Error.Length > 0)
                    {
                        string error = result.Error;
                        SetDriversSummary(delegate
                        {
                            return L.T("No se pudieron leer los drivers: ", "Could not read drivers: ") + error;
                        });
                        SetStatus(delegate
                        {
                            return L.T("Hubo un problema leyendo los drivers.",
                                       "There was a problem reading drivers.");
                        });
                    }
                    else
                    {
                        int total = result.Drivers.Count;
                        SetDriversSummary(delegate
                        {
                            return total + L.T(" drivers instalados", " drivers installed") +
                                (_computerLabel.Length > 0 ? "  ·  " + _computerLabel : "");
                        });
                        SetStatus(delegate
                        {
                            return L.T("Listo. Cuando quieras, busca actualizaciones en el paso 2.",
                                       "Ready. Whenever you like, check for updates in step 2.");
                        });
                    }
                    ApplyDriverFilter();
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void SearchUpdatesAsync()
        {
            if (_busy) return;
            SetBusy(true);
            _progress.IsIndeterminate = true;
            _updatesError = false;
            SetStatus(delegate
            {
                return L.T("Buscando drivers en Windows Update… puede tardar un poco.",
                           "Searching Windows Update for drivers… this may take a while.");
            });
            SetUpdatesSummary(delegate { return L.T("Buscando…", "Searching…"); });

            Task.Factory.StartNew(delegate { return WindowsUpdateService.SearchDrivers(); })
                .ContinueWith(delegate(Task<WindowsUpdateService.SearchOutcome> task)
                {
                    _progress.IsIndeterminate = false;
                    WindowsUpdateService.SearchOutcome outcome = task.Result;
                    _updates.Clear();
                    foreach (DriverUpdate u in outcome.Updates)
                    {
                        u.PropertyChanged += delegate(object sender, PropertyChangedEventArgs e)
                        {
                            if (e.PropertyName == "Selected") UpdateInstallButton();
                        };
                        _updates.Add(u);
                    }
                    _updatesSearched = true;
                    _updatesError = outcome.Error.Length > 0;

                    if (_updatesError)
                    {
                        string error = outcome.Error;
                        SetUpdatesSummary(delegate
                        {
                            return L.T("No se pudo buscar: ", "Search failed: ") + error;
                        });
                        SetStatus(delegate
                        {
                            return L.T("La búsqueda falló. Tu equipo sigue como estaba.",
                                       "Search failed. Your computer is unchanged.");
                        });
                    }
                    else if (_updates.Count == 0)
                    {
                        SetUpdatesSummary(delegate
                        {
                            return L.T("💚 Tu equipo está bien. Windows Update no ofrece drivers nuevos para este equipo.",
                                       "💚 Your computer is fine. Windows Update offers no new drivers for it.");
                        });
                        SetStatus(delegate
                        {
                            return L.T("Sin actualizaciones. Nada que hacer, y eso es buena noticia.",
                                       "No updates. Nothing to do, and that is good news.");
                        });
                    }
                    else
                    {
                        int recommended = 0, optional = 0;
                        foreach (DriverUpdate u in _updates)
                        {
                            if (u.Kind == UpdateKind.Recommended) recommended++;
                            else optional++;
                        }
                        int rec = recommended, opt = optional;
                        SetUpdatesSummary(delegate
                        {
                            return rec + L.T(" recomendada(s) y ", " recommended and ") + opt +
                                L.T(" opcional(es). Marca solo las que quieras; las opcionales no son obligatorias.",
                                    " optional. Select only what you want; optional ones are not required.");
                        });
                        SetStatus(delegate { return L.T("Búsqueda terminada.", "Search finished."); });
                    }
                    SetBusy(false);
                    RefreshUpdatesEmpty();
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void InstallSelectedAsync()
        {
            if (_busy) return;
            var selected = new List<DriverUpdate>();
            foreach (DriverUpdate u in _updates)
                if (u.Selected) selected.Add(u);
            if (selected.Count == 0) return;

            bool wantRestore = _restoreToggle == null || _restoreToggle.IsOn;
            bool wantBackup = _backupToggle == null || _backupToggle.IsOn;
            string safetyEs = wantRestore && wantBackup
                ? "Se creará un punto de restauración y una copia de tus drivers, y luego se instalarán "
                : wantRestore
                    ? "Se creará un punto de restauración (sin copia de drivers), y luego se instalarán "
                    : wantBackup
                        ? "Se guardará una copia de tus drivers (sin punto de restauración), y luego se instalarán "
                        : "Sin punto de restauración ni copia de drivers, se instalarán ";
            string safetyEn = wantRestore && wantBackup
                ? "A restore point and a driver backup will be created, then "
                : wantRestore
                    ? "A restore point will be created (no driver backup), then "
                    : wantBackup
                        ? "A driver backup will be saved (no restore point), then "
                        : "With no restore point and no driver backup, ";
            string confirm = Program.Simulate
                ? L.T("Modo simulación: se recorrerá el proceso sin instalar nada real. ¿Seguir?",
                      "Simulation mode: the process will run without installing anything real. Continue?")
                : L.T(safetyEs + selected.Count + " actualización(es), una a una. ¿Seguir?",
                      safetyEn + selected.Count + " update(s) will be installed, one at a time. Continue?");
            if (MessageBox.Show(confirm, "DriverNest", MessageBoxButton.YesNo,
                                MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            SetBusy(true);
            _progress.IsIndeterminate = false;
            _progress.Value = 0;

            Task.Factory.StartNew(delegate
            {
                string restoreMessage = "";
                if (wantRestore)
                {
                    ReportStatus(L.T("Creando punto de restauración…", "Creating restore point…"));
                    restoreMessage = BackupService.CreateRestorePoint();
                }
                string exportMessage = "";
                string backupFolder = "";
                if (wantBackup)
                {
                    ReportStatus((restoreMessage.Length > 0 ? restoreMessage + "  ·  " : "") +
                                 L.T("Exportando copia de drivers…", "Exporting driver backup…"));
                    backupFolder = BackupService.ExportDrivers(out exportMessage);
                }
                string safetyStatus = restoreMessage.Length > 0 && exportMessage.Length > 0
                    ? restoreMessage + "  ·  " + exportMessage
                    : restoreMessage + exportMessage;
                if (safetyStatus.Length > 0) ReportStatus(safetyStatus);

                int done = 0;
                foreach (DriverUpdate update in selected)
                {
                    DriverUpdate current = update;
                    Dispatcher.Invoke(new Action(delegate
                    {
                        current.Status = L.T("En curso…", "In progress…");
                    }));
                    string result;
                    try
                    {
                        result = WindowsUpdateService.InstallOne(current,
                            delegate(int percent, string phase)
                            {
                                Dispatcher.Invoke(new Action(delegate
                                {
                                    _progress.Value = (done + percent / 100.0) / selected.Count * 100.0;
                                    SetStatus(delegate { return current.Title + " — " + phase; });
                                }));
                            });
                    }
                    catch (Exception ex)
                    {
                        result = L.T("Error: ", "Error: ") + ex.Message;
                    }
                    Dispatcher.Invoke(new Action(delegate { current.Status = result; }));
                    BackupService.AddHistory(current.Title, result, backupFolder);
                    done++;
                }
            }).ContinueWith(delegate(Task task)
            {
                RefreshHistory();
                SetBusy(false);
                SetStatus(delegate
                {
                    return L.T("Terminado. Si algo va mal, en Historial tienes cómo revertirlo.",
                               "Done. If anything goes wrong, History shows how to undo it.");
                });
                if (task.IsFaulted && task.Exception != null)
                {
                    MessageBox.Show(task.Exception.GetBaseException().Message, "DriverNest",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void ReportStatus(string text)
        {
            Dispatcher.Invoke(new Action(delegate
            {
                SetStatus(delegate { return text; });
            }));
        }
    }

    /// <summary>Colores de la pastilla Recomendada (esmeralda) / Opcional (cielo).</summary>
    public class KindBrushConverter : IValueConverter
    {
        private readonly bool? _background; // true=fondo, false=borde, null=texto

        public KindBrushConverter(bool? background)
        {
            _background = background;
        }

        public object Convert(object value, Type targetType, object parameter,
                              System.Globalization.CultureInfo culture)
        {
            bool recommended = value is UpdateKind && (UpdateKind)value == UpdateKind.Recommended;
            if (_background == true)
                return recommended ? Palette.EmeraldSoftBg : Palette.SkySoftBg;
            if (_background == false)
                return recommended ? Palette.EmeraldSoftBorder : Palette.SkySoftBorder;
            return recommended ? Palette.EmeraldBright : Palette.Sky;
        }

        public object ConvertBack(object value, Type targetType, object parameter,
                                  System.Globalization.CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>Texto de estado: protegido en ámbar, libre en esmeralda.</summary>
    public class ProtectedBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter,
                              System.Globalization.CultureInfo culture)
        {
            return value is bool && (bool)value ? Palette.Amber : Palette.EmeraldBright;
        }
        public object ConvertBack(object value, Type targetType, object parameter,
                                  System.Globalization.CultureInfo culture)
        { throw new NotSupportedException(); }
    }

    /// <summary>Pastilla del paquete: Protegido ámbar, Antiguo cielo, Crítico rosa, Libre esmeralda.</summary>
    public class PackageBadgeConverter : IValueConverter
    {
        private readonly bool? _background;
        public PackageBadgeConverter(bool? background) { _background = background; }
        public object Convert(object value, Type targetType, object parameter,
                              System.Globalization.CultureInfo culture)
        {
            string badge = value as string ?? "";
            bool prot = badge == "Protegido" || badge == "Protected";
            bool old = badge == "Antiguo" || badge == "Old";
            bool crit = badge == "Crítico" || badge == "Critical";
            if (_background == true)
                return prot ? Palette.AmberSoftBg : old ? Palette.SkySoftBg
                     : crit ? Palette.Solid("#2B1218") : Palette.EmeraldSoftBg;
            if (_background == false)
                return prot ? Palette.AmberSoftBorder : old ? Palette.SkySoftBorder
                     : crit ? Palette.Solid("#4A1E2A") : Palette.EmeraldSoftBorder;
            return prot ? Palette.Amber : old ? Palette.Sky
                 : crit ? Palette.Rose : Palette.EmeraldBright;
        }
        public object ConvertBack(object value, Type targetType, object parameter,
                                  System.Globalization.CultureInfo culture)
        { throw new NotSupportedException(); }
    }
}
