using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace X4EdgeShell;

/// <summary>
/// Poste des touches directement a la fenetre du jeu, sans jamais lui prendre le focus.
///
/// Le principe : PostMessage depose le message dans la file de la fenetre ciblee.
/// La fenetre le traite quand elle y arrive, qu'elle soit active ou non. Rien n'est
/// envoye a la file globale du clavier, donc aucune autre application ne le recoit,
/// et la fenetre de l'interface ne devient jamais active.
/// </summary>
public static class KeyRelay
{
    // --- Win32 -------------------------------------------------------------

    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    private const uint MAPVK_VK_TO_VSC = 0;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);

    // --- Recherche de la fenetre du jeu ------------------------------------

    private static IntPtr _cachedHwnd = IntPtr.Zero;
    private static string _cachedProcess = "";

    /// <summary>
    /// Handle de la fenetre principale du jeu, ou IntPtr.Zero si le jeu n'est pas lance.
    /// Le resultat est mis en cache et revalide a chaque appel.
    /// </summary>
    public static IntPtr FindGameWindow(string processNamePrefix)
    {
        if (_cachedHwnd != IntPtr.Zero
            && _cachedProcess == processNamePrefix
            && IsWindowVisible(_cachedHwnd))
        {
            return _cachedHwnd;
        }

        _cachedHwnd = IntPtr.Zero;
        _cachedProcess = processNamePrefix;

        IntPtr best = IntPtr.Zero;
        int bestArea = 0;

        EnumWindows((hWnd, _) =>
        {
            if (!IsWindowVisible(hWnd)) return true;
            if (GetWindowTextLength(hWnd) == 0) return true;

            GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == 0) return true;

            string procName;
            try
            {
                using var p = Process.GetProcessById((int)pid);
                procName = p.ProcessName;
            }
            catch
            {
                return true;   // processus disparu pendant l'enumeration
            }

            if (!procName.StartsWith(processNamePrefix, StringComparison.OrdinalIgnoreCase))
                return true;

            // La plus grande fenetre visible du processus : sa fenetre de rendu.
            if (TryGetClientArea(hWnd, out int area) && area > bestArea)
            {
                bestArea = area;
                best = hWnd;
            }
            return true;
        }, IntPtr.Zero);

        _cachedHwnd = best;
        return best;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

    private static bool TryGetClientArea(IntPtr hWnd, out int area)
    {
        area = 0;
        if (!GetClientRect(hWnd, out var r)) return false;
        area = (r.Right - r.Left) * (r.Bottom - r.Top);
        return area > 0;
    }

    // --- Envoi ------------------------------------------------------------

    /// <summary>
    /// Poste un appui suivi d'un relachement a la fenetre du jeu.
    /// <paramref name="lParam"/> haut : bit 30 = touche deja enfoncee au moment du message.
    /// </summary>
    public static bool SendKey(IntPtr hwnd, int virtualKey, bool extended = false, int holdMs = 60)
    {
        if (hwnd == IntPtr.Zero) return false;

        uint scan = MapVirtualKey((uint)virtualKey, MAPVK_VK_TO_VSC);

        IntPtr down, up;
        if (extended)
        {
            // Bit 24 : touche etendue (flechES, Insert, Suppr, pave numerique...).
            down = (IntPtr)(1 | (scan << 16) | (1 << 24));
            up = (IntPtr)(1 | (scan << 16) | (1 << 24) | (1 << 30) | (1 << 31));
        }
        else
        {
            down = (IntPtr)(1 | (scan << 16));
            up = (IntPtr)(1 | (scan << 16) | (1 << 30) | (1 << 31));
        }

        // Alt est enfonce : le jeu attend le message systeme.
        bool altDown = (GetKeyState(0x12) & 0x8000) != 0;
        uint msgDown = altDown ? (uint)WM_SYSKEYDOWN : (uint)WM_KEYDOWN;
        uint msgUp = altDown ? (uint)WM_SYSKEYUP : (uint)WM_KEYUP;

        bool okDown = PostMessage(hwnd, msgDown, (IntPtr)(uint)virtualKey, down);
        if (holdMs > 0) Thread.Sleep(Math.Clamp(holdMs, 10, 1000));
        bool okUp = PostMessage(hwnd, msgUp, (IntPtr)(uint)virtualKey, up);

        return okDown && okUp;
    }

    /// <summary>Maintient une touche enfoncee jusqu'a <see cref="ReleaseKey"/>.</summary>
    public static bool HoldKey(IntPtr hwnd, int virtualKey, bool extended = false)
    {
        if (hwnd == IntPtr.Zero) return false;
        uint scan = MapVirtualKey((uint)virtualKey, MAPVK_VK_TO_VSC);
        long lp = 1 | ((long)scan << 16) | (extended ? (1L << 24) : 0);
        return PostMessage(hwnd, WM_KEYDOWN, (IntPtr)(uint)virtualKey, (IntPtr)lp);
    }

    /// <summary>Relache une touche maintenue par <see cref="HoldKey"/>.</summary>
    public static bool ReleaseKey(IntPtr hwnd, int virtualKey, bool extended = false)
    {
        if (hwnd == IntPtr.Zero) return false;
        uint scan = MapVirtualKey((uint)virtualKey, MAPVK_VK_TO_VSC);
        long lp = 1 | ((long)scan << 16) | (extended ? (1L << 24) : 0) | (1L << 30) | (1L << 31);
        return PostMessage(hwnd, WM_KEYUP, (IntPtr)(uint)virtualKey, (IntPtr)lp);
    }

    // --- Noms de touches X4 -> codes virtuels -------------------------------

    /// <summary>
    /// Traduit un nom de touche tel que le serveur l'expose dans le paquet "Bindings"
    /// ("A", "Shift+1", "NumPad-5", "Return", "LControl"...) en code virtuel Windows.
    /// Le modificateur est renvoye a part. Retourne false si le nom est inconnu.
    /// </summary>
    public static bool TryParseKeyName(string name, out int virtualKey, out bool extended)
    {
        virtualKey = 0;
        extended = false;
        if (string.IsNullOrWhiteSpace(name)) return false;

        // Dernier segment d'une combinaison : la touche elle-meme.
        var parts = name.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var key = parts.Length > 0 ? parts[^1] : name;

        if (NamedKeys.TryGetValue(key, out var nk))
        {
            virtualKey = nk.Vk;
            extended = nk.Extended;
            return true;
        }

        // Une seule lettre : la touche A-Z.
        if (key.Length == 1)
        {
            char c = char.ToUpperInvariant(key[0]);
            if (c >= 'A' && c <= 'Z') { virtualKey = c; return true; }
        }

        // Chiffre de la rangee superieure.
        if (key.Length == 1 && key[0] >= '0' && key[0] <= '9')
        {
            virtualKey = key[0];
            return true;
        }

        // "F1".."F24".
        if (key.Length >= 2 && (key[0] == 'F' || key[0] == 'f')
            && int.TryParse(key.AsSpan(1), out int fn) && fn >= 1 && fn <= 24)
        {
            virtualKey = 0x70 + (fn - 1);
            return true;
        }

        // Une lettre entre crochets, forme utilisee par X4 pour le pave numerique.
        if (key.Length == 1 && NamedKeys.TryGetValue(key.ToUpperInvariant(), out var upper))
        {
            virtualKey = upper.Vk;
            extended = upper.Extended;
            return true;
        }

        return false;
    }

    /// <summary>Modificateurs a enfoncer / relacher autour de la touche principale.</summary>
    public static List<int> ParseModifiers(string name)
    {
        var mods = new List<int>();
        var parts = name.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i < parts.Length - 1; i++)
        {
            switch (parts[i].ToLowerInvariant())
            {
                case "shift": mods.Add(0x10); break;
                case "ctrl":
                case "control": mods.Add(0x11); break;
                case "alt": mods.Add(0x12); break;
            }
        }
        return mods;
    }

    private sealed record NamedKey(int Vk, bool Extended = false);

    private static readonly Dictionary<string, NamedKey> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        // Modificateurs et touches d'etat
        ["LShift"]      = new(0xA0),
        ["RShift"]      = new(0xA1),
        ["LControl"]    = new(0xA2),
        ["RControl"]    = new(0xA3),
        ["LAlt"]        = new(0xA4),
        ["RAlt"]        = new(0xA5),
        ["LWin"]        = new(0x5B, true),
        ["RWin"]        = new(0x5C, true),
        ["CapsLock"]    = new(0x14),
        ["Tab"]         = new(0x09),
        ["Space"]       = new(0x20),
        ["Return"]      = new(0x0D),
        ["Enter"]       = new(0x0D),
        ["BackSpace"]   = new(0x08),
        ["Escape"]      = new(0x1B),
        ["Esc"]         = new(0x1B),

        // Navigation : touches etendues
        ["Up"]          = new(0x26, true),
        ["Down"]        = new(0x28, true),
        ["Left"]        = new(0x25, true),
        ["Right"]       = new(0x27, true),
        ["PageUp"]      = new(0x21, true),
        ["PageDown"]    = new(0x22, true),
        ["Home"]        = new(0x24, true),
        ["End"]         = new(0x23, true),
        ["Insert"]      = new(0x2D, true),
        ["Delete"]      = new(0x2E, true),
        ["Del"]         = new(0x2E, true),

        // Ponctuation
        ["Minus"]       = new(0xBD),
        ["Equals"]      = new(0xBB),
        ["BracketLeft"] = new(0xDB),
        ["BracketRight"]= new(0xDD),
        ["Backslash"]   = new(0xDC),
        ["Semicolon"]   = new(0xBA),
        ["Apostrophe"]  = new(0xDE),
        ["Grave"]       = new(0xC0),
        ["Comma"]       = new(0xBC),
        ["Period"]      = new(0xBE),
        ["Slash"]       = new(0xBF),

        // Pave numerique
        ["NumPad0"]     = new(0x60),
        ["NumPad1"]     = new(0x61),
        ["NumPad2"]     = new(0x62),
        ["NumPad3"]     = new(0x63),
        ["NumPad4"]     = new(0x64),
        ["NumPad5"]     = new(0x65),
        ["NumPad6"]     = new(0x66),
        ["NumPad7"]     = new(0x67),
        ["NumPad8"]     = new(0x68),
        ["NumPad9"]     = new(0x69),
        ["NumPadAdd"]      = new(0x6B),
        ["NumPadSubtract"] = new(0x6D),
        ["NumPadMultiply"] = new(0x6A),
        ["NumPadDivide"]   = new(0x6F, true),
        ["NumPadDecimal"]  = new(0x6E, true),
        ["NumPadEnter"]    = new(0x0D, true),
        ["NumLock"]        = new(0x90, true),
        ["ScrollLock"]     = new(0x91, true),
        ["Print"]          = new(0x2C, true),
        ["PrintScreen"]    = new(0x2C, true),
        ["Pause"]          = new(0x13),
        ["OEM102"]         = new(0xE2),
    };
}
