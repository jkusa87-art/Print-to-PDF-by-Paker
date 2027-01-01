using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PakerPdf;

/// <summary>Motyw jasny/ciemny. „Systemowy” dopasowuje się do ustawień Windows.</summary>
internal static class Theme
{
    public enum Mode { System = 0, Light = 1, Dark = 2 }

    private const string Key = @"Software\Paker\PrintToPDF";

    public static Mode Current
    {
        get { try { using var k = Registry.CurrentUser.OpenSubKey(Key); return k?.GetValue("Theme") is int v && v is 1 or 2 ? (Mode)v : Mode.System; } catch { return Mode.System; } }
        set { try { using var k = Registry.CurrentUser.CreateSubKey(Key); k.SetValue("Theme", (int)value); } catch { } }
    }

    public static bool IsDark => Current switch { Mode.Dark => true, Mode.Light => false, _ => SystemIsDark() };

    private static bool SystemIsDark()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    // ── kolory ──
    public static Color Bg => IsDark ? Color.FromArgb(11, 16, 27) : Color.FromArgb(246, 247, 250);
    public static Color Surface => IsDark ? Color.FromArgb(20, 27, 42) : Color.White;
    public static Color Text => IsDark ? Color.FromArgb(243, 246, 251) : Color.FromArgb(16, 24, 40);
    public static Color SubText => IsDark ? Color.FromArgb(179, 191, 211) : Color.FromArgb(75, 88, 112);
    public static Color Border => IsDark ? Color.FromArgb(38, 49, 71) : Color.FromArgb(225, 230, 238);
    public static Color Button => Surface;
    public static Color Hover => IsDark ? Color.FromArgb(31, 40, 58) : Color.FromArgb(238, 241, 247);
    public static Color Choice => IsDark ? Color.FromArgb(58, 42, 32) : Color.FromArgb(255, 241, 230);
    public static readonly Color Blue = Color.FromArgb(249, 115, 22);

    // ── Win32: ciemny pasek tytułu + ciemny tryb kontrolek ──
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
    [DllImport("uxtheme.dll", EntryPoint = "#135", SetLastError = true)] private static extern int SetPreferredAppMode(int mode);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] private static extern int SetWindowTheme(IntPtr h, string? sub, string? id);

    /// <summary>Wołane raz na starcie – pozwala kontrolkom (lista, scrollbary) rysować się w ciemnym motywie.</summary>
    public static void InitProcess()
    {
        try { SetPreferredAppMode(IsDark ? 2 : 3); } catch { } // 2=ForceDark, 3=ForceLight
    }

    private static void TitleBar(Form f, bool dark)
    {
        try { int v = dark ? 1 : 0; DwmSetWindowAttribute(f.Handle, 20, ref v, 4); } catch { }
    }

    /// <summary>Podpina motyw do okna (na Load i przy zmianie motywu).</summary>
    public static void Hook(Form f)
    {
        f.Load += (_, _) => Apply(f);
        if (f.IsHandleCreated && f.Visible) Apply(f);
    }

    public static void Apply(Form f)
    {
        bool dark = IsDark;
        if (f.IsHandleCreated) TitleBar(f, dark);
        f.BackColor = Bg;
        f.ForeColor = Text;
        foreach (Control c in f.Controls) Style(c, dark);
        f.Invalidate(true);
    }

    private static void Style(Control c, bool dark)
    {
        switch (c)
        {
            case MenuStrip ms:
                ms.Renderer = dark ? DarkRenderer : new ToolStripProfessionalRenderer();
                ms.BackColor = Bg; ms.ForeColor = Text; break;
            case StatusStrip ss:
                ss.Renderer = dark ? DarkRenderer : new ToolStripProfessionalRenderer();
                ss.BackColor = Bg; ss.ForeColor = Text; break;
            case ToolStrip ts:
                ts.Renderer = dark ? DarkRenderer : new ToolStripSystemRenderer();
                ts.BackColor = Bg; ts.ForeColor = Text; break;
            case ListView lv:
                lv.BackColor = Surface; lv.ForeColor = Text;
                try { SetWindowTheme(lv.Handle, dark ? "DarkMode_Explorer" : "Explorer", null); } catch { }
                break;
            case TextBox tb:
                tb.BackColor = Surface; tb.ForeColor = Text;
                tb.BorderStyle = BorderStyle.FixedSingle;
                break;
            case PakerButton pb: pb.ForeColor = Text; pb.BackColor = Bg; break; // rysuje się sam
            case PakerRoundButton rb0: rb0.BackColor = Bg; break;
            case Button bt:
                bt.ForeColor = Text;
                bt.BackColor = Button;
                bt.FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard;
                if (dark) bt.FlatAppearance.BorderColor = Border;
                break;
            case ComboBox co:
                co.BackColor = Surface; co.ForeColor = Text;
                co.FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard;
                break;
            case CheckBox cb: cb.ForeColor = Text; cb.BackColor = Color.Transparent; break;
            case RadioButton rb: rb.ForeColor = Text; rb.BackColor = Color.Transparent; break;
            case LinkLabel ll: ll.ForeColor = Text; ll.LinkColor = dark ? Color.FromArgb(253, 186, 116) : Color.FromArgb(154, 52, 18); ll.BackColor = Color.Transparent; break;
            case Label lbl:
                // zachowaj „przygaszone” etykiety jako subtelniejsze
                bool muted = lbl.Tag as string == "muted" || lbl.ForeColor == Color.DimGray || lbl.ForeColor == Color.Gray || lbl.ForeColor == SubText;
                if (muted) lbl.Tag = "muted";
                lbl.ForeColor = muted ? SubText : Text;
                lbl.BackColor = Color.Transparent;
                break;
            case Panel pn:
                pn.BackColor = pn.BackColor == SystemColors.Window || pn.BackColor == Surface ? Surface : Bg;
                break;
            case PictureBox:
                break; // obrazek zostaje
            default:
                c.BackColor = Bg; c.ForeColor = Text; break;
        }
        if (c.Controls.Count > 0)
            foreach (Control ch in c.Controls) Style(ch, dark);
    }

    /// <summary>Menu podręczne (np. „Opcje”) – nie należy do kontrolek okna, więc styl ustawiamy osobno.</summary>
    public static void StyleMenu(ToolStrip m)
    {
        bool dark = IsDark;
        m.Renderer = dark ? DarkRenderer : new ToolStripProfessionalRenderer();
        m.BackColor = dark ? Color.FromArgb(20, 27, 42) : SystemColors.Menu;
        m.ForeColor = Text;
    }

    private static readonly ToolStripRenderer DarkRenderer = new DarkMenuRenderer();

    /// <summary>Ciemne menu/paski – wymusza też jasny kolor tekstu i strzałek (tabela kolorów tego nie obejmuje).</summary>
    private sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColors()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Color.FromArgb(243, 246, 251) : Color.FromArgb(125, 135, 155);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Color.FromArgb(220, 220, 220);
            base.OnRenderArrow(e);
        }
    }

    private sealed class DarkColors : ProfessionalColorTable
    {
        private static readonly Color Bg0 = Color.FromArgb(20, 27, 42);
        private static readonly Color Hov = Color.FromArgb(31, 40, 58);
        private static readonly Color Sel = Color.FromArgb(38, 49, 71);
        private static readonly Color Bord = Color.FromArgb(38, 49, 71);
        public override Color ToolStripGradientBegin => Bg0;
        public override Color ToolStripGradientMiddle => Bg0;
        public override Color ToolStripGradientEnd => Bg0;
        public override Color ToolStripDropDownBackground => Bg0;
        public override Color ImageMarginGradientBegin => Bg0;
        public override Color ImageMarginGradientMiddle => Bg0;
        public override Color ImageMarginGradientEnd => Bg0;
        public override Color MenuStripGradientBegin => Bg0;
        public override Color MenuStripGradientEnd => Bg0;
        public override Color MenuItemSelected => Sel;
        public override Color MenuItemSelectedGradientBegin => Sel;
        public override Color MenuItemSelectedGradientEnd => Sel;
        public override Color MenuItemPressedGradientBegin => Bg0;
        public override Color MenuItemPressedGradientEnd => Bg0;
        public override Color MenuItemBorder => Bord;
        public override Color MenuBorder => Bord;
        public override Color ButtonSelectedHighlight => Hov;
        public override Color ButtonSelectedGradientBegin => Hov;
        public override Color ButtonSelectedGradientEnd => Hov;
        public override Color ButtonSelectedBorder => Bord;
        public override Color ButtonPressedGradientBegin => Sel;
        public override Color ButtonPressedGradientEnd => Sel;
        public override Color SeparatorDark => Bord;
        public override Color SeparatorLight => Bord;
        public override Color StatusStripGradientBegin => Bg0;
        public override Color StatusStripGradientEnd => Bg0;
    }
}
