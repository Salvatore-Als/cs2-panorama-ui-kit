namespace PanoramaUiKit.Shared.Actions;

/// <summary>
/// The keys an action prompt can show (<see cref="ActionPrompt.Key"/>), and how the bundled layout draws each.
///
/// <para>A keycap is a CSS frame (<c>cap-*</c> on <c>ac_&lt;p&gt;_&lt;n&gt;_cap</c>) with either a glyph, written to
/// <c>{s:ac_&lt;p&gt;_&lt;n&gt;_glyph}</c> (letters, digits, F-keys, word keys like Ctrl), or for a key that has no
/// text a pictogram: <c>key-&lt;name&gt;</c> on <c>ac_&lt;p&gt;_&lt;n&gt;_icon</c>, whose background is
/// <c>panorama/images/custom_game/uikit/keys/&lt;name&gt;.vsvg</c> (written by tools/action_keys.py). Text inside an
/// SVG does not render reliably in Panorama, so only <see cref="Pictograms"/> are pictures.</para>
///
/// <para>A name not listed here is written on the keycap as given (upper-cased when it is one or two
/// characters), so <c>"X1"</c> or <c>"Num Lock"</c> still work.</para>
/// </summary>
public static class ActionKeys
{
    // Letters ----------------------------------------------------------------

    public const string A = "a";
    public const string B = "b";
    public const string C = "c";
    public const string D = "d";
    public const string E = "e";
    public const string F = "f";
    public const string G = "g";
    public const string H = "h";
    public const string I = "i";
    public const string J = "j";
    public const string K = "k";
    public const string L = "l";
    public const string M = "m";
    public const string N = "n";
    public const string O = "o";
    public const string P = "p";
    public const string Q = "q";
    public const string R = "r";
    public const string S = "s";
    public const string T = "t";
    public const string U = "u";
    public const string V = "v";
    public const string W = "w";
    public const string X = "x";
    public const string Y = "y";
    public const string Z = "z";

    // Digits (top row) -------------------------------------------------------

    public const string D0 = "0";
    public const string D1 = "1";
    public const string D2 = "2";
    public const string D3 = "3";
    public const string D4 = "4";
    public const string D5 = "5";
    public const string D6 = "6";
    public const string D7 = "7";
    public const string D8 = "8";
    public const string D9 = "9";

    // Function keys ----------------------------------------------------------

    public const string F1 = "f1";
    public const string F2 = "f2";
    public const string F3 = "f3";
    public const string F4 = "f4";
    public const string F5 = "f5";
    public const string F6 = "f6";
    public const string F7 = "f7";
    public const string F8 = "f8";
    public const string F9 = "f9";
    public const string F10 = "f10";
    public const string F11 = "f11";
    public const string F12 = "f12";

    // Word keys --------------------------------------------------------------

    public const string Escape = "esc";
    public const string Tab = "tab";
    public const string CapsLock = "caps";
    public const string Shift = "shift";
    public const string Ctrl = "ctrl";
    public const string Alt = "alt";
    public const string Space = "space";
    public const string Enter = "enter";
    public const string Backspace = "backspace";
    public const string Insert = "ins";
    public const string Delete = "del";
    public const string Home = "home";
    public const string End = "end";
    public const string PageUp = "pgup";
    public const string PageDown = "pgdn";

    // Arrows -----------------------------------------------------------------

    public const string Up = "up";
    public const string Down = "down";
    public const string Left = "left";
    public const string Right = "right";

    // Mouse ------------------------------------------------------------------

    /// <summary>Left button.</summary>
    public const string Mouse1 = "mouse1";

    /// <summary>Right button.</summary>
    public const string Mouse2 = "mouse2";

    /// <summary>Middle button (wheel click).</summary>
    public const string Mouse3 = "mouse3";

    /// <summary>Side button, back (the lower one).</summary>
    public const string Mouse4 = "mouse4";

    /// <summary>Side button, forward (the upper one).</summary>
    public const string Mouse5 = "mouse5";

    public const string WheelUp = "mwheelup";
    public const string WheelDown = "mwheeldown";

    /// <summary>Same as <see cref="Mouse1"/>.</summary>
    public const string LeftMouse = Mouse1;

    /// <summary>Same as <see cref="Mouse2"/>.</summary>
    public const string RightMouse = Mouse2;

    /// <summary>Same as <see cref="Mouse3"/>.</summary>
    public const string MiddleMouse = Mouse3;

    // Numpad -----------------------------------------------------------------

    public const string Kp0 = "kp0";
    public const string Kp1 = "kp1";
    public const string Kp2 = "kp2";
    public const string Kp3 = "kp3";
    public const string Kp4 = "kp4";
    public const string Kp5 = "kp5";
    public const string Kp6 = "kp6";
    public const string Kp7 = "kp7";
    public const string Kp8 = "kp8";
    public const string Kp9 = "kp9";
    public const string KpPlus = "kpplus";
    public const string KpMinus = "kpminus";
    public const string KpMultiply = "kpmultiply";
    public const string KpDivide = "kpdivide";
    public const string KpDecimal = "kpdecimal";
    public const string KpEnter = "kpenter";

    // Drawing ----------------------------------------------------------------

    /// <summary>Keycap frame classes on <c>ac_&lt;p&gt;_&lt;n&gt;_cap</c>.</summary>
    public const string CapSquare = "cap-sq";
    public const string CapWide = "cap-wide";
    public const string CapSpace = "cap-xl";
    public const string CapMouse = "cap-mouse";

    /// <summary>Keys drawn as a picture (<c>key-&lt;name&gt;</c>) rather than a glyph.</summary>
    public static readonly IReadOnlyList<string> Pictograms =
    [
        Mouse1, Mouse2, Mouse3, Mouse4, Mouse5, WheelUp, WheelDown,
        Up, Down, Left, Right, Space, Enter, Shift, Backspace, Tab, KpEnter,
    ];

    private static readonly Dictionary<string, string> Words = new()
    {
        [Escape] = "Esc",
        [CapsLock] = "Caps",
        [Ctrl] = "Ctrl",
        [Alt] = "Alt",
        [Insert] = "Ins",
        [Delete] = "Del",
        [Home] = "Home",
        [End] = "End",
        [PageUp] = "PgUp",
        [PageDown] = "PgDn",
        [KpPlus] = "Num +",
        [KpMinus] = "Num -",
        [KpMultiply] = "Num *",
        [KpDivide] = "Num /",
        [KpDecimal] = "Num .",
    };

    /// <summary>Every named key, in the order above (aliases left out).</summary>
    public static readonly IReadOnlyList<string> All =
    [
        .. Enumerable.Range('a', 26).Select(c => ((char)c).ToString()),
        .. Enumerable.Range(0, 10).Select(i => i.ToString()),
        .. Enumerable.Range(1, 12).Select(i => $"f{i}"),
        Escape, Tab, CapsLock, Shift, Ctrl, Alt, Space, Enter, Backspace, Insert, Delete, Home, End, PageUp, PageDown,
        Up, Down, Left, Right,
        Mouse1, Mouse2, Mouse3, Mouse4, Mouse5, WheelUp, WheelDown,
        .. Enumerable.Range(0, 10).Select(i => $"kp{i}"),
        KpPlus, KpMinus, KpMultiply, KpDivide, KpDecimal, KpEnter,
    ];

    /// <summary>Class of a pictogram on <c>ac_&lt;p&gt;_&lt;n&gt;_icon</c>: <c>key-&lt;name&gt;</c>.</summary>
    public static string Class(string name) => $"key-{name}";

    /// <summary>How the bundled layout draws <paramref name="key"/>: a glyph or a pictogram, on which keycap.</summary>
    public static ActionKeyArt Art(string? key)
    {
        string raw = key?.Trim() ?? string.Empty;
        string name = raw.ToLowerInvariant();
        if (name.Length == 0)
        {
            return new ActionKeyArt(null, null, CapSquare);
        }

        if (Pictograms.Contains(name))
        {
            string cap = name switch
            {
                Space => CapSpace,
                Enter or KpEnter or Shift or Backspace or Tab => CapWide,
                Up or Down or Left or Right => CapSquare,
                _ => CapMouse,
            };
            return new ActionKeyArt(null, name, cap);
        }

        if (Words.TryGetValue(name, out string? word))
        {
            return new ActionKeyArt(word, null, CapWide);
        }

        // F1..F12 fit a square cap, the stylesheet shrinks the text.
        if (name.Length is >= 2 and <= 3 && name[0] == 'f' && int.TryParse(name[1..], out int f) && f is >= 1 and <= 12)
        {
            return new ActionKeyArt(raw.ToUpperInvariant(), null, CapSquare);
        }

        if (name.Length == 3 && name.StartsWith("kp", StringComparison.Ordinal) && char.IsAsciiDigit(name[2]))
        {
            return new ActionKeyArt($"Num {name[2]}", null, CapWide);
        }

        if (raw.Length <= 2)
        {
            return new ActionKeyArt(raw.ToUpperInvariant(), null, CapSquare);
        }

        return new ActionKeyArt(raw, null, CapWide);
    }
}

/// <param name="Glyph">Text on the keycap; null when the key is a picture.</param>
/// <param name="Icon">Pictogram name (class <c>key-&lt;name&gt;</c>); null when the key is a glyph.</param>
/// <param name="Cap">Keycap frame class: <c>cap-sq</c>, <c>cap-wide</c>, <c>cap-xl</c> or <c>cap-mouse</c>.</param>
public sealed record ActionKeyArt(string? Glyph, string? Icon, string Cap);
