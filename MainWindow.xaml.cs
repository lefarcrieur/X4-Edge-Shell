using System.ComponentModel;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using WinForms = System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace X4EdgeShell;

public partial class MainWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private readonly Settings _settings;
    private readonly DispatcherTimer _gameWatch;
    private IntPtr _hwndSelf = IntPtr.Zero;
    private bool _initialised;
    private bool _reallyClosing;
    private bool _exitArmed;
    private DateTime _exitArmedAt = DateTime.MinValue;
    private bool _isFullscreen;
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_EXIT = 1;
    private const int HOTKEY_HIDE = 2;
    private const int HOTKEY_RELOAD = 3;
    private const int HOTKEY_FULL = 4;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_NOREPEAT = 0x4000;

    public MainWindow()
    {
        InitializeComponent();
        _settings = Settings.Load();

        _gameWatch = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(Math.Max(100, _settings.PollIntervalMs))
        };
        _gameWatch.Tick += OnGameWatchTick;

        Loaded += OnLoaded;
        Closing += OnClosing;

        // Le placement doit se faire AVANT la creation du handle de fenetre :
        // Windows choisit l'ecran a ce moment-la et ne revient plus dessus pour
        // une fenetre qui n'est jamais activee (WS_EX_NOACTIVATE).
        // Place en dernier pour que tous les champs soient deja initialises.
        PositionOnTargetMonitor();
    }

    // --- Cycle de vie ------------------------------------------------------

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Reapplique le placement : certains pilotes recadrent la fenetre a l'affichage.
        PositionOnTargetMonitor();

        if (!_settings.ShowOnStart)
            HideWindow();

        _gameWatch.Start();
        _ = InitialiseAsync();


        // Raccourcis : RegisterHotKey capte la combinaison quelle que soit la
        // fenetre active. PreviewKeyDown ne conviendrait pas, la fenetre ne
        // recevant jamais le focus clavier (WS_EX_NOACTIVATE).
        RegisterHotkeys();

    }

    /// <summary>
    /// Enregistre les combinaisons au niveau de Windows. Elles fonctionnent
    /// meme quand la fenetre n'a pas le focus, ce qui est toujours le cas ici.
    /// </summary>
    private void RegisterHotkeys()
    {
        if (_hwndSelf == IntPtr.Zero) return;

        // Ctrl+Maj+Q : fermer l'application et le serveur
        RegisterHotKey(_hwndSelf, HOTKEY_EXIT, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, 0x51);
        // Ctrl+Maj+H : masquer / afficher le cockpit
        RegisterHotKey(_hwndSelf, HOTKEY_HIDE, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, 0x48);
        // Ctrl+Maj+R : recharger la page du cockpit
        RegisterHotKey(_hwndSelf, HOTKEY_RELOAD, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, 0x52);
        // Ctrl+Maj+F : plein ecran / fenetre
        RegisterHotKey(_hwndSelf, HOTKEY_FULL, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, 0x46);
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!_reallyClosing)
        {
            // La fenetre n'a pas de bordure et ne peut pas etre activee : Alt+F4 ne doit
            // pas la fermer par accident en pleine partie. On masque, on ne ferme pas.
            e.Cancel = true;
            HideWindow();
        }
    }

    /// <summary>Fermeture reelle : l'application, puis le serveur du mod.</summary>
    public void RequestClose()
    {
        _reallyClosing = true;
        _gameWatch.Stop();

        if (_hwndSelf != IntPtr.Zero)
        {
            UnregisterHotKey(_hwndSelf, HOTKEY_EXIT);
            UnregisterHotKey(_hwndSelf, HOTKEY_HIDE);
            UnregisterHotKey(_hwndSelf, HOTKEY_RELOAD);
            UnregisterHotKey(_hwndSelf, HOTKEY_FULL);
        }

        if (_settings.StopServerOnExit)
            StopServer();

        Close();
    }

    /// <summary>
    /// Deux appuis : le premier demande confirmation (le cockpit se manipule au
    /// doigt), le second ferme. L'armement retombe apres 4 secondes.
    /// </summary>
    private void AskClose()
    {
        if (_exitArmed && (DateTime.UtcNow - _exitArmedAt).TotalSeconds < 4)
        {
            RequestClose();
            return;
        }

        _exitArmed = true;
        _exitArmedAt = DateTime.UtcNow;
        

        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            _exitArmed = false;
            
        };
        t.Start();
    }

    /// <summary>
    /// Arrete X4Telemetry_Server.exe. Le serveur du mod ne se ferme que sur sa
    /// propre fenetre de console : on lui envoie WM_CLOSE, puis on tue s'il resiste.
    /// </summary>
    private void StopServer()
    {
        try
        {
            var procs = Process.GetProcessesByName("X4Telemetry_Server");
            if (procs.Length == 0)
            {
                // Repli : par le nom de fichier, au cas ou le processus serait nomme autrement.
                procs = Process.GetProcesses()
                    .Where(p =>
                    {
                        try { return p.MainModule?.FileName?.EndsWith("X4Telemetry_Server.exe",
                                StringComparison.OrdinalIgnoreCase) == true; }
                        catch { return false; }
                    })
                    .ToArray();
            }

            foreach (var p in procs)
            {
                try
                {
                    p.CloseMainWindow();          // fermeture propre, comme un clic sur la croix
                    if (!p.WaitForExit(1500))
                        p.Kill(true);             // il insiste : on force
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[X4EdgeShell] Serveur : {ex.Message}");
                }
                finally
                {
                    p.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[X4EdgeShell] Arret du serveur impossible : {ex.Message}");
        }
    }

    /// <summary>Plein ecran / fenetre.</summary>
    public void ToggleFullscreen()
    {
        _isFullscreen = !_isFullscreen;
        WindowState = _isFullscreen ? WindowState.Maximized : WindowState.Normal;

        if (!_isFullscreen)
        {
            // Retour a la taille de l'ecran cible.
            PositionOnTargetMonitor();
        }
    }

    // --- WebView2 ---------------------------------------------------------

    private async Task InitialiseAsync()
    {
        try
        {
            var userData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "X4EdgeShell", "WebView2");
            Directory.CreateDirectory(userData);

            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await Cockpit.EnsureCoreWebView2Async(env);

            var core = Cockpit.CoreWebView2;

            // Pas de menu contextuel, pas de zoom accidentel, pas de barre de statut.
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;

            core.WebMessageReceived += OnWebMessage;
            core.NewWindowRequested += (_, args) => args.Handled = true;

            // Les commandes MOD_* ne sont pas connues du serveur du mod : on les
            // intercepte ici, dans les trames que la page envoie. Le bouton de
            // fermeture du cockpit devient ainsi actif.
            await core.AddScriptToExecuteOnDocumentCreatedAsync(InterceptScript);

            core.NavigationCompleted += (_, args) =>
            {
                Splash.Visibility = Visibility.Collapsed;
                if (!args.IsSuccess)
                {
                    Splash.Visibility = Visibility.Visible;
                    SplashText.Text =
                        "Cockpit injoignable.\n\n" +
                        "Verifiez que X4Telemetry_Server.exe est lance et que\n" +
                        "l'adresse dans X4EdgeShell.json est la bonne.";
                }
            };

            Cockpit.CoreWebView2InitializationCompleted += (_, args) =>
            {
                if (!args.IsSuccess)
                {
                    SplashText.Text = "Le moteur de rendu n'a pas pu demarrer.";
                }
            };

            Navigate();
            _initialised = true;
        }
        catch (Exception ex)
        {
            SplashText.Text =
                "WebView2 Runtime introuvable.\n\n" +
                "Installez le runtime Evergreen de Microsoft, puis relancez.\n\n" +
                ex.Message;
        }
    }


    /// <summary>
    /// Script injecte dans la page avant son chargement. Il enveloppe WebSocket.send
    /// pour inspecter chaque trame sortante : les commandes MOD_* sont traitees par
    /// l'application, les autres partent normalement vers le serveur du mod.
    /// </summary>
    private const string InterceptScript = @"
(function () {
  if (window.__x4edgePatched) return;
  window.__x4edgePatched = true;

  const Native = window.WebSocket;
  function Patched(url, protocols) {
    const ws = protocols === undefined ? new Native(url) : new Native(url, protocols);
    const nativeSend = ws.send.bind(ws);

    ws.send = function (data) {
      try {
        if (typeof data === 'string' && data.indexOf('MOD_') !== -1) {
          const msg = JSON.parse(data);
          const id = msg && (msg.id || msg.action);
          if (id && id.indexOf('MOD_') === 0) {
            // On previent l'application et on n'envoie RIEN au serveur.
            window.chrome.webview.postMessage({ x4edge: id });
            return;
          }
        }
      } catch (e) { /* trame non-JSON : on la laisse passer */ }
      return nativeSend(data);
    };

    // Le moteur pose des ecouteurs sur l'objet : on les relaie.
    ws.addEventListener = ws.addEventListener.bind(ws);
    return ws;
  }
  Patched.prototype = Native.prototype;
  window.WebSocket = Patched;
})();
";

    /// <summary>Message recu depuis la page : traite les commandes MOD_*.</summary>
    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string cmd;
        try { cmd = e.TryGetWebMessageAsString(); }
        catch { return; }

        switch (cmd)
        {
            case "MOD_EXIT":
                AskClose();
                break;
        }
    }

    private void Navigate()
    {
        if (!_initialised && Cockpit.CoreWebView2 is null) return;
        try
        {
            Cockpit.CoreWebView2.Navigate(_settings.ServerUrl);
        }
        catch (Exception ex)
        {
            SplashText.Text = "Adresse invalide dans X4EdgeShell.json : " + ex.Message;
        }
    }

    public void Reload()
    {
        Splash.Visibility = Visibility.Visible;
        Navigate();
    }

    // --- Positionnement ---------------------------------------------------

    private void PositionOnTargetMonitor()
    {
        var screens = WinForms.Screen.AllScreens;
        if (screens.Length == 0) return;

        WinForms.Screen? target = null;

        // Priorite 1 : une resolution cible (le Xeneon Edge est le seul en 2560x720).
        if (_settings.TargetWidth > 0 && _settings.TargetHeight > 0)
        {
            target = screens.FirstOrDefault(sc =>
                sc.Bounds.Width == _settings.TargetWidth &&
                sc.Bounds.Height == _settings.TargetHeight);
        }

        // Priorite 2 : le numero d'ecran.
        if (target is null
            && _settings.MonitorIndex >= 0
            && _settings.MonitorIndex < screens.Length)
        {
            target = screens[_settings.MonitorIndex];
        }

        if (target is null)
        {
            // Fenetre de selection : le compositeur Windows place la fenetre.
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            return;
        }

        var b = target.Bounds;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = b.Left;
        Top = b.Top;
        Width = b.Width;
        Height = b.Height;
    }

    // --- WS_EX_NOACTIVATE --------------------------------------------------

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwndSelf = new WindowInteropHelper(this).Handle;

        // Style etendu : la fenetre ne devient jamais active. C'est ce qui garantit
        // que X4 garde le focus quand on clique dans le cockpit.
        var ex = GetWindowLongPtr(_hwndSelf, GWL_EXSTYLE);
        SetWindowLongPtr(_hwndSelf, GWL_EXSTYLE, (IntPtr)(ex.ToInt64() | WS_EX_NOACTIVATE));

        var source = HwndSource.FromHwnd(_hwndSelf);
        source?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_SYSCOMMAND = 0x0112;
        const int WM_MOUSEACTIVATE = 0x0021;
        const int MA_NOACTIVATE = 3;
        const int SC_KEYMENU = 0xF100;

        switch (msg)
        {
            // Combinaisons systeme : elles arrivent ici sans que la fenetre
            // soit active, ce qui est exactement ce qu'on veut.
            case WM_HOTKEY:
                switch ((int)wParam)
                {
                    case HOTKEY_EXIT:   RequestClose();     break;
                    case HOTKEY_HIDE:   ToggleWindow();     break;
                    case HOTKEY_RELOAD: Reload();           break;
                    case HOTKEY_FULL:   ToggleFullscreen(); break;
                }
                handled = true;
                return IntPtr.Zero;

            // Un clic dans la fenetre ne l'active pas et ne fait pas perdre le focus a X4.
            case WM_MOUSEACTIVATE:
                handled = true;
                return (IntPtr)MA_NOACTIVATE;

            // Alt seul ne doit pas ouvrir de menu systeme.
            case WM_SYSCOMMAND when ((int)wParam & 0xFFF0) == SC_KEYMENU:
                handled = true;
                return IntPtr.Zero;
        }

        return IntPtr.Zero;
    }

    private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8
            ? GetWindowLongPtr64(hWnd, nIndex)
            : (IntPtr)GetWindowLong32(hWnd, nIndex);

    private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
        IntPtr.Size == 8
            ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong)
            : (IntPtr)SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32());

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    // --- Visibilite -------------------------------------------------------

    public void ToggleWindow()
    {
        if (IsVisible) HideWindow();
        else ShowWindow();
    }

    public void ShowWindow()
    {
        Show();
        Topmost = true;    // au-dessus de la barre des taches, sans jamais prendre le focus
    }

    public void HideWindow() => Hide();

    // --- Surveillance du jeu ----------------------------------------------

    private void OnGameWatchTick(object? sender, EventArgs e)
    {
        if (!_settings.HideWhenGameFocused) return;

        bool gameFocused = GameIsForeground();
        if (gameFocused && IsVisible) HideWindow();
        else if (!gameFocused && !IsVisible && _settings.ShowOnStart) ShowWindow();
    }

    private bool GameIsForeground()
    {
        var hwnd = KeyRelay.FindGameWindow(_settings.TargetProcessName);
        if (hwnd == IntPtr.Zero) return false;
        return GetForegroundWindow() == hwnd;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    // --- Raccourcis --------------------------------------------------------

    public Settings CurrentSettings => _settings;
}
