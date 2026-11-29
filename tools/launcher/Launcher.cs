// FathersFallout - online co-op for Fallout 4
// Copyright (C) 2026 FatherLamb. Licensed under the GNU GPL v3 with additional terms: see LICENSE
// and NOTICE ("FathersFallout" and "FatherLamb" are reserved names; modified versions must be renamed).

// FathersFallout launcher: checks the setup, installs/updates the mod, picks Host/Join and a save,
// then starts the game through F4SE. The mod reads FathersFallout.ini [Launch] LoadSave= and loads that save at
// the main menu, then connects (AutoConnect). Looks like a Pip-Boy terminal (green CRT, scanlines)
// with the FathersFallout logo. Built with the .NET Framework 4 compiler that ships with Windows
// (build.bat), so friends don't need to install anything to run it.
// C# 5 only (that compiler): no $"" strings, no ?. operators.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("FathersFallout")]
[assembly: AssemblyProduct("FathersFallout")]
[assembly: AssemblyDescription("FathersFallout launcher - online co-op for Fallout 4")]
[assembly: AssemblyCompany("FatherLamb")]
[assembly: AssemblyCopyright("Copyright (C) 2026 FatherLamb")]
[assembly: AssemblyTrademark("FathersFallout and FatherLamb are names reserved by FatherLamb")]
[assembly: AssemblyVersion("0.30.0.0")]
[assembly: AssemblyFileVersion("0.30.0.0")]

namespace F4MPLauncher
{
    static class Ini
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetPrivateProfileString(string section, string key, string def, StringBuilder ret, int size, string file);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool WritePrivateProfileString(string section, string key, string value, string file);

        public static string Get(string file, string section, string key, string def)
        {
            var sb = new StringBuilder(1024);
            GetPrivateProfileString(section, key, def, sb, sb.Capacity, file);
            return sb.ToString();
        }
        public static void Set(string file, string section, string key, string value)
        {
            WritePrivateProfileString(section, key, value, file);
        }
        public static void Remove(string file, string section, string key)
        {
            WritePrivateProfileString(section, key, null, file);
        }
    }

    class SaveInfo
    {
        public string File;      // full path of the .fos
        public string Name;      // save name without extension (what the console's 'load' wants)
        public string Player = "?";
        public int Level;
        public string Location = "";
        public DateTime When;
        public bool NewWar;      // Wasteland Wars: not a save, a fresh world
        public override string ToString()
        {
            if (NewWar) return "+ START A NEW WAR  (FRESH CHARACTER IN SANCTUARY)";
            return string.Format("{0}  LV {1}  {2}  {3:g}", Player.ToUpper(), Level, Location.ToUpper(), When);
        }
    }

    class Check
    {
        public string Label, Detail, Url;
        public bool Ok;
        public bool Hard;    // a failure even on a row that is normally only a warning (the launcher's own files missing)
        public Action Fix;   // a [ FIX > ] link instead of DOWNLOAD (the launcher can repair it itself)
    }

    // ---------- Pip-Boy look ----------

    static class Pip
    {
        public static readonly Color Green = Color.FromArgb(26, 255, 128);
        public static readonly Color Mid = Color.FromArgb(18, 190, 96);
        public static readonly Color Dim = Color.FromArgb(14, 110, 60);
        public static readonly Color Faint = Color.FromArgb(10, 60, 34);
        public static readonly Color Amber = Color.FromArgb(255, 182, 65);
        public static readonly Color Dark = Color.FromArgb(6, 14, 9);
        public static readonly Color Field = Color.FromArgb(9, 24, 15);

        static string family;
        // Monofonto is the font the Fallout games use; most players won't have it, so Consolas.
        public static Font Font(float size, FontStyle style)
        {
            if (family == null) {
                family = "Consolas";
                using (var fonts = new InstalledFontCollection())
                    foreach (var f in fonts.Families)
                        if (f.Name == "Monofonto") family = "Monofonto";
            }
            return new Font(family, size, style);
        }

        // Text with a soft phosphor glow (a few faint offset copies under it).
        public static void GlowText(Graphics g, string text, Font font, Color color, PointF at)
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var glow = new SolidBrush(Color.FromArgb(38, color)))
                for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -2; dy <= 2; dy++)
                        if (Math.Abs(dx) + Math.Abs(dy) == 2) g.DrawString(text, font, glow, at.X + dx, at.Y + dy);
            using (var b = new SolidBrush(color)) g.DrawString(text, font, b, at);
        }
    }

    // A terminal "button": [ TEXT ] that lights up (green fill, dark text) under the mouse.
    class TermButton : Control
    {
        bool hover;
        public bool Selected;      // for option toggles: shown filled like a hover
        public bool Big;
        public Color Accent = Pip.Green;

        public TermButton(string text)
        {
            Text = text;
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = Pip.Font(10.5f, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            bool lit = hover || Selected;
            if (lit) using (var b = new SolidBrush(Accent)) g.FillRectangle(b, r);
            else using (var b = new SolidBrush(Color.FromArgb(150, Pip.Dark))) g.FillRectangle(b, r);
            using (var p = new Pen(lit ? Accent : Color.FromArgb(Big ? 255 : 200, Accent), Big ? 2f : 1f)) g.DrawRectangle(p, Big ? new Rectangle(1, 1, Width - 3, Height - 3) : r);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var b = new SolidBrush(lit ? Pip.Dark : Accent)) g.DrawString(Text, Font, b, new RectangleF(0, 1, Width, Height), sf);
        }
    }

    // A text box framed like a terminal field.
    class TermField : Panel
    {
        public readonly TextBox Box = new TextBox();
        public TermField()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Pip.Field;
            Padding = new Padding(8, 5, 8, 3);
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = Pip.Field;
            Box.ForeColor = Pip.Green;
            Box.Font = Pip.Font(11f, FontStyle.Regular);
            Box.Dock = DockStyle.Fill;
            Controls.Add(Box);
            Height = 30;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            using (var p = new Pen(Pip.Mid)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }
    }

    // Dark menus for the save list.
    class PipColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Pip.Green; } }
        public override Color MenuItemBorder { get { return Pip.Green; } }
        public override Color MenuBorder { get { return Pip.Mid; } }
        public override Color ToolStripDropDownBackground { get { return Pip.Dark; } }
        public override Color ImageMarginGradientBegin { get { return Pip.Dark; } }
        public override Color ImageMarginGradientMiddle { get { return Pip.Dark; } }
        public override Color ImageMarginGradientEnd { get { return Pip.Dark; } }
        public override Color MenuItemSelectedGradientBegin { get { return Pip.Green; } }
        public override Color MenuItemSelectedGradientEnd { get { return Pip.Green; } }
    }
    class PipRenderer : ToolStripProfessionalRenderer
    {
        public PipRenderer() : base(new PipColors()) { }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Pip.Dark : Pip.Green;
            base.OnRenderItemText(e);
        }
    }

    partial class MainForm : Form
    {
        const int W = 1000, H = 640, LeftW = 340, TitleH = 34;

        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, int w, int l);

        readonly string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        readonly string settings;
        string gameDir = "";
        Image logo;
        Bitmap backdrop;
        List<SaveInfo> saves = new List<SaveInfo>();
        SaveInfo save;

        readonly List<Control> checkRows = new List<Control>();
        readonly TermButton joinOpt = new TermButton("[ ] JOIN A FRIEND"), hostOpt = new TermButton("[ ] HOST");
        readonly TermButton steamOpt = new TermButton("[ ] THROUGH STEAM"), ipOpt = new TermButton("[ ] BY IP (GOG)");
        readonly TermField ip = new TermField(), port = new TermField(), name = new TermField(), steamWho = new TermField(), password = new TermField();
        readonly TermButton friendsOpt = new TermButton("[X] FRIENDS ONLY");
        // Dedicated server (Update 28): HOST > DEDICATED SERVER runs only the server program on this PC, no game.
        readonly TermButton dedicatedOpt = new TermButton("[ ] DEDICATED SERVER (NO GAME)");
        readonly TermField owner = new TermField();
        readonly Label ownerLabel = new Label();
        bool dedicated;
        readonly Label passwordLabel = new Label();
        bool friendsOnly = true;
        readonly Label steamLabel = new Label();
        readonly TermButton saveButton = new TermButton(""), play = new TermButton("[  PLAY  ]");
        readonly TermButton install = new TermButton("[ INSTALL / UPDATE FATHERSFALLOUT ]"), ipButton = new TermButton("[ MY IP FOR FRIENDS ]");
        readonly TermButton close = new TermButton("X"), minimize = new TermButton("_"), gameButton = new TermButton("[ GAME FOLDER ]");
        readonly TermButton shareLog = new TermButton("[ SHARE LOG ]");
        // Game mode. Wasteland Wars is a separate, experimental mode: its own saves, its own server and port, its own
        // settings section. The launcher always opens on the campaign.
        readonly TermButton campaignOpt = new TermButton("[X] CAMPAIGN CO-OP"), warsOpt = new TermButton("[ ] WASTELAND WARS (EXPERIMENTAL)");
        bool wars;
        Label saveHint;
        const string IssuesUrl = "https://github.com/FLHNM/FathersFallout/issues/new?template=bug_report.yml";
        readonly Label ipLabel = new Label(), portLabel = new Label(), hostInfo = new Label(), status = new Label();
        readonly ContextMenuStrip saveMenu = new ContextMenuStrip();
        readonly Timer blink = new Timer();
        string statusText = "", typing = "";
        bool cursorOn;

        public MainForm()
        {
            settings = Path.Combine(baseDir, "FathersFallout.ini");
            // Settings from before the rename carry over.
            string old = Path.Combine(baseDir, "Fallout 4 Co-op.ini");
            if (!File.Exists(settings) && File.Exists(old)) { try { File.Copy(old, settings); } catch { } }

            Text = "FathersFallout";
            FormBorderStyle = FormBorderStyle.None;
            ClientSize = new Size(W, H);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Pip.Dark;
            ForeColor = Pip.Green;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            try {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("FathersFallout.logo.png"))
                    if (s != null) logo = Image.FromStream(s);
            } catch { }
            backdrop = MakeBackdrop();

            BuildUi();
            LoadSettings();
            Refresh2();
            string problem = PackageProblem();
            Say(problem ?? "WELCOME, VAULT DWELLER. PICK A SAVE AND PRESS PLAY.");
            blink.Interval = 30;
            blink.Tick += delegate { Tick(); };
            blink.Start();
        }

        // ---------- look ----------

        // CRT backdrop: dark green glow, scanlines, vignette, the logo on the left. Drawn once.
        Bitmap MakeBackdrop()
        {
            var bmp = new Bitmap(W, H);
            using (var g = Graphics.FromImage(bmp)) {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (var b = new LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(10, 30, 18), Pip.Dark, 90f)) g.FillRectangle(b, 0, 0, W, H);
                // Left panel: a slightly lifted plate behind the logo.
                using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(b, 0, TitleH, LeftW, H - TitleH);
                using (var path = new GraphicsPath()) {
                    path.AddEllipse(LeftW / 2 - 230, 70, 460, 460);
                    using (var pg = new PathGradientBrush(path)) {
                        pg.CenterColor = Color.FromArgb(60, Pip.Green);
                        pg.SurroundColors = new[] { Color.FromArgb(0, Pip.Green) };
                        g.FillPath(pg, path);
                    }
                }
                if (logo != null) {
                    float scale = Math.Min((LeftW - 40f) / logo.Width, (H - TitleH - 150f) / logo.Height);
                    int lw = (int)(logo.Width * scale), lh = (int)(logo.Height * scale);
                    int room = H - 130 - TitleH;   // between the title bar and the credits
                    g.DrawImage(logo, (LeftW - lw) / 2, TitleH + (room - lh) / 2, lw, lh);
                }
                using (var p = new Pen(Pip.Faint, 2f)) g.DrawLine(p, LeftW, TitleH + 12, LeftW, H - 12);
                // Title bar.
                using (var b = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillRectangle(b, 0, 0, W, TitleH);
                using (var p = new Pen(Pip.Dim)) g.DrawLine(p, 0, TitleH, W, TitleH);
                using (var f = Pip.Font(10f, FontStyle.Bold)) Pip.GlowText(g, "FATHERSFALLOUT  //  CO-OP TERMINAL", f, Pip.Green, new PointF(14, 8));
                // Scanlines and vignette over everything.
                using (var p = new Pen(Color.FromArgb(46, 0, 0, 0))) for (int y = 0; y < H; y += 3) g.DrawLine(p, 0, y, W, y);
                using (var path = new GraphicsPath()) {
                    path.AddEllipse(-W * 0.25f, -H * 0.35f, W * 1.5f, H * 1.7f);
                    using (var region = new Region(new Rectangle(0, 0, W, H))) {
                        region.Exclude(path);
                        using (var b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillRegion(b, region);
                    }
                }
                // Bezel.
                using (var p = new Pen(Pip.Mid, 2f)) g.DrawRectangle(p, 1, 1, W - 3, H - 3);
                using (var p = new Pen(Pip.Faint)) g.DrawRectangle(p, 5, 5, W - 11, H - 11);
            }
            return bmp;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.DrawImageUnscaled(backdrop, 0, 0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int x = LeftW + 30;
            using (var h = Pip.Font(12f, FontStyle.Bold)) {
                Pip.GlowText(g, "> SYSTEM CHECK", h, Pip.Green, new PointF(x, 50));
                Pip.GlowText(g, "> MODE", h, Pip.Green, new PointF(x, 282));
                Pip.GlowText(g, "> VAULT DWELLER", h, Pip.Green, new PointF(x, 384));
                Pip.GlowText(g, "> SAVE FILE", h, Pip.Green, new PointF(x, 446));
            }
            using (var f = Pip.Font(9f, FontStyle.Regular)) {
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                using (var b = new SolidBrush(Pip.Mid)) g.DrawString("by FatherLamb", f, b, new RectangleF(0, H - 118, LeftW, 20), sf);
                using (var b = new SolidBrush(Pip.Dim)) {
                    g.DrawString("UPDATE " + Assembly.GetExecutingAssembly().GetName().Version.Minor + "  (ALPHA)", f, b, new RectangleF(0, H - 98, LeftW, 20), sf);
                    g.DrawString("Copyright (C) 2026 FatherLamb\nGNU GPL v3 + NOTICE terms\nNot affiliated with Bethesda", f, b, new RectangleF(0, H - 70, LeftW, 60), sf);
                }
            }
        }

        // Drag the window by its title bar or the logo panel.
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && (e.Y < TitleH || e.X < LeftW)) {
                ReleaseCapture();
                SendMessage(Handle, 0xA1, 2, 0);   // WM_NCLBUTTONDOWN, HTCAPTION
            }
        }

        Label AddText(string text, int x, int y, Color color, float size)
        {
            var l = new Label { Text = text, AutoSize = true, Location = new Point(x, y), BackColor = Color.Transparent, ForeColor = color };
            l.Font = Pip.Font(size, FontStyle.Regular);
            Controls.Add(l);
            return l;
        }

        void Place(Control c, int x, int y, int w, int h)
        {
            c.Location = new Point(x, y);
            c.Size = new Size(w, h);
            Controls.Add(c);
        }

        void BuildUi()
        {
            int x = LeftW + 30, right = W - 30;
            Place(minimize, W - 82, 6, 34, 22);
            Place(close, W - 44, 6, 34, 22);
            close.Accent = Pip.Amber;
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            close.Click += delegate { Close(); };
            Place(campaignOpt, LeftW + 20, 6, 176, 22);
            Place(warsOpt, LeftW + 204, 6, 316, 22);
            campaignOpt.Selected = true;
            campaignOpt.Click += delegate { SetGame(false); };
            warsOpt.Click += delegate { SetGame(true); };

            Place(install, x, 236, 310, 30);
            install.Click += delegate { InstallMod(true); Refresh2(); };
            Place(gameButton, x + 320, 236, 150, 30);
            Place(shareLog, x + 480, 236, right - x - 480, 30);
            shareLog.Click += delegate { ShareLog(); };
            gameButton.Click += delegate { PickGameDir(); };

            Place(joinOpt, x, 312, 220, 32);
            Place(hostOpt, x + 234, 312, 140, 32);
            joinOpt.Click += delegate { SetMode(false); };
            hostOpt.Click += delegate { SetMode(true); };

            ipLabel.Text = "HOST'S IP"; portLabel.Text = "PORT";
            foreach (var l in new[] { ipLabel, portLabel }) {
                l.AutoSize = true; l.BackColor = Color.Transparent; l.ForeColor = Pip.Mid; l.Font = Pip.Font(9.5f, FontStyle.Regular);
                Controls.Add(l);
            }
            ipLabel.Location = new Point(x + 390, 296);
            Place(ip, x + 390, 314, 150, 30);
            portLabel.Location = new Point(x + 550, 296);
            Place(port, x + 550, 314, right - x - 550, 30);
            Place(ipButton, x + 390, 312, right - x - 390, 32);
            // Join through Steam (default where Steam runs the game) or by IP (GOG, or no Steam friend).
            steamLabel.Text = "FRIEND CODE OR NAME (OPTIONAL)";
            steamLabel.AutoSize = true; steamLabel.BackColor = Color.Transparent; steamLabel.ForeColor = Pip.Mid;
            steamLabel.Font = Pip.Font(9.5f, FontStyle.Regular); steamLabel.Location = new Point(x + 390, 296);
            Controls.Add(steamLabel);
            Place(steamWho, x + 390, 314, right - x - 390, 30);
            Place(steamOpt, x, 350, 220, 28);
            Place(ipOpt, x + 234, 350, 170, 28);
            steamOpt.Click += delegate { SetVia(true); };
            ipOpt.Click += delegate { SetVia(false); };
            ipButton.Click += delegate { ShowHostIp(); };
            hostInfo.AutoSize = true; hostInfo.BackColor = Color.Transparent; hostInfo.ForeColor = Pip.Mid;
            hostInfo.Font = Pip.Font(9f, FontStyle.Regular); hostInfo.Location = new Point(x + 262, 356);
            Controls.Add(hostInfo);
            Place(dedicatedOpt, x, 350, 250, 28);
            dedicatedOpt.Click += delegate {
                SetDedicated(!dedicated);
                Say(dedicated ? (wars ? "WARS SERVER: THE WAR GOES ON WITH NO GAME OPEN. PRESS START SERVER."
                                      : "DEDICATED: NO GAME NEEDED. FIRST PLAYER IN (OR THE WORLD OWNER) HOSTS.")
                              : "HOST: YOUR GAME RUNS THE SERVER AND THE SHARED WORLD.");
            };
            ownerLabel.Text = "WORLD OWNER";
            ownerLabel.AutoSize = true; ownerLabel.BackColor = Color.Transparent; ownerLabel.ForeColor = Pip.Mid;
            ownerLabel.Font = Pip.Font(9.5f, FontStyle.Regular); ownerLabel.Location = new Point(right - 158, 392);
            Controls.Add(ownerLabel);
            Place(owner, right - 158, 410, 158, 30);

            Place(name, x, 410, 260, 30);
            // Join password: the host sets one, friends type the same. Empty = anyone who finds the game.
            passwordLabel.AutoSize = true; passwordLabel.BackColor = Color.Transparent; passwordLabel.ForeColor = Pip.Mid;
            passwordLabel.Font = Pip.Font(9.5f, FontStyle.Regular); passwordLabel.Location = new Point(x + 280, 392);
            Controls.Add(passwordLabel);
            Place(password, x + 280, 410, right - x - 280, 30);
            password.Box.UseSystemPasswordChar = true;
            Place(friendsOpt, right - 158, 410, 158, 30);
            friendsOpt.Click += delegate {
                SetFriendsOnly(!friendsOnly);
                Say(friendsOnly ? "ONLY YOUR STEAM FRIENDS CAN JOIN THROUGH STEAM." : "ANYONE WITH YOUR FRIEND CODE CAN JOIN THROUGH STEAM - SET A PASSWORD.");
            };

            Place(saveButton, x, 472, right - x, 34);
            saveButton.Font = Pip.Font(10.5f, FontStyle.Regular);
            saveMenu.Renderer = new PipRenderer();
            saveMenu.BackColor = Pip.Dark;
            saveMenu.ShowImageMargin = false;
            saveMenu.Font = Pip.Font(10.5f, FontStyle.Regular);
            saveButton.Click += delegate {
                saveMenu.MinimumSize = new Size(saveButton.Width, 0);
                saveMenu.MaximumSize = new Size(saveButton.Width, 330);   // longer lists scroll
                saveMenu.Show(saveButton, new Point(0, saveButton.Height));
            };
            saveHint = AddText(CampaignHint, x, 510, Pip.Dim, 8.5f);

            Place(play, right - 220, 540, 220, 52);
            play.Big = true;
            play.Font = Pip.Font(18f, FontStyle.Bold);
            play.Click += delegate { Play(); };

            status.AutoSize = false; status.BackColor = Color.Transparent; status.ForeColor = Pip.Green;
            status.Font = Pip.Font(10f, FontStyle.Regular);
            Place(status, x, 540, right - x - 240, 88);   // 4 lines: the fix-it messages are long
        }

        bool viaSteam = true;

        const string CampaignHint = "NO SAVE OF YOUR OWN YET? START FALLOUT 4, CHOOSE NEW, LEAVE VAULT 111, SAVE.";
        const string IntroHint = "LV 1 IN VAULT 111? CO-OP ONLY STARTS ONCE YOU'VE WALKED OUT OF THE VAULT AND SAVED.";
        const string WarsHint = "WARS HAS ITS OWN CHARACTERS AND SAVES. FIRST TIME: + START A NEW WAR.";

        // Campaign co-op or Wasteland Wars. Each has its own port and its own saves in the list.
        void SetGame(bool w)
        {
            if (w == wars) return;
            Ini.Set(settings, "Launcher", wars ? "WarsPort" : "Port", port.Box.Text.Trim());
            wars = w;
            port.Box.Text = Ini.Get(settings, "Launcher", wars ? "WarsPort" : "Port", wars ? "7790" : "7779");
            campaignOpt.Selected = !wars; warsOpt.Selected = wars;
            campaignOpt.Text = wars ? "[ ] CAMPAIGN CO-OP" : "[X] CAMPAIGN CO-OP";
            warsOpt.Text = wars ? "[X] WASTELAND WARS (EXPERIMENTAL)" : "[ ] WASTELAND WARS (EXPERIMENTAL)";
            campaignOpt.Invalidate(); warsOpt.Invalidate();
            SetMode(hostOpt.Selected);   // hints and the owner field (campaign only) follow the game mode
            LoadSaves();
            Say(wars ? "WASTELAND WARS: NO STORY. FACTIONS, RAIDERS AND EACH OTHER." : "CAMPAIGN CO-OP: THE FULL STORY TOGETHER.");
        }

        // A save made in Wasteland Wars carries the Wars mark in its .f4se (written by the mod).
        static readonly byte[] WarsMark = Encoding.ASCII.GetBytes("FATHERSFALLOUT-WASTELAND-WARS-1");
        static bool IsWarsSave(string fos)
        {
            try {
                string cosave = Path.ChangeExtension(fos, ".f4se");
                if (!File.Exists(cosave) || new FileInfo(cosave).Length > 64 * 1024 * 1024) return false;
                byte[] b = File.ReadAllBytes(cosave);
                for (int i = 0; i + WarsMark.Length <= b.Length; i++) {
                    int j = 0;
                    while (j < WarsMark.Length && b[i + j] == WarsMark[j]) j++;
                    if (j == WarsMark.Length) return true;
                }
            } catch { }
            return false;
        }

        void SetMode(bool host)
        {
            if (!host) dedicated = false;
            hostOpt.Selected = host; joinOpt.Selected = !host;
            hostOpt.Text = host ? "[X] HOST" : "[ ] HOST";
            joinOpt.Text = host ? "[ ] JOIN A FRIEND" : "[X] JOIN A FRIEND";
            ipButton.Visible = hostInfo.Visible = dedicatedOpt.Visible = host;
            steamOpt.Visible = ipOpt.Visible = !host;
            // Host: password + Steam friends-only side by side; dedicated campaign: password + world owner; guest:
            // the host's password, full width.
            friendsOpt.Visible = host && !dedicated;
            owner.Visible = ownerLabel.Visible = host && dedicated && !wars;   // Wars: no host's world to own
            password.Width = (host && !(dedicated && wars) ? W - 30 - 158 - 12 : W - 30) - password.Left;
            passwordLabel.Text = !host ? "HOST'S PASSWORD (IF THEY SET ONE)" : dedicated ? "SERVER PASSWORD" : "PASSWORD FOR YOUR GAME (OPTIONAL)";
            dedicatedOpt.Selected = dedicated;
            dedicatedOpt.Text = dedicated ? "[X] DEDICATED SERVER (NO GAME)" : "[ ] DEDICATED SERVER (NO GAME)";
            ipButton.Text = dedicated ? "[ MY IP ]" : "[ MY IP FOR FRIENDS ]";
            ipButton.Width = dedicated ? 150 : W - 30 - (LeftW + 30) - 390;
            if (host) {
                string code = MyFriendCode();
                hostInfo.Text = dedicated ? "FRIENDS JOIN BY IP + PORT (NOT STEAM)" :
                                code != "" ? "STEAM FRIEND CODE: " + code + "  (GOG: MY IP)" : "FRIENDS JOIN BY YOUR IP (MY IP FOR FRIENDS)";
            }
            // Dedicated: no save to load, and PLAY starts the server.
            saveButton.Visible = !dedicated;
            saveHint.Text = dedicated ? (wars ? "THE WAR (NPC WORLD, CREWS, CLAIMS) IS SAVED BY THE SERVER. PLAYERS JOIN BY IP + PORT."
                                              : "WORLD OWNER'S SAVE IS THE SHARED WORLD. EMPTY = FIRST PLAYER IN HOSTS. JOIN BY IP.")
                                      : (wars ? WarsHint : CampaignHint);
            saveHint.ForeColor = dedicated || wars ? Pip.Amber : Pip.Dim;
            if (save != null) PickSave(save);   // keeps the Vault 111 warning when switching join/host
            play.Text = dedicated ? "[ START SERVER ]" : "[  PLAY  ]";
            play.Font = Pip.Font(dedicated ? 14f : 18f, FontStyle.Bold);
            SetVia(viaSteam);
            joinOpt.Invalidate(); hostOpt.Invalidate(); dedicatedOpt.Invalidate();
        }

        void SetDedicated(bool on)
        {
            dedicated = on;
            SetMode(true);
        }

        void SetVia(bool steam)
        {
            viaSteam = steam;
            bool join = !hostOpt.Selected;
            steamOpt.Selected = steam; ipOpt.Selected = !steam;
            steamOpt.Text = steam ? "[X] THROUGH STEAM" : "[ ] THROUGH STEAM";
            ipOpt.Text = steam ? "[ ] BY IP (GOG)" : "[X] BY IP (GOG)";
            ip.Visible = ipLabel.Visible = join && !steam;
            port.Visible = portLabel.Visible = (join && !steam) || dedicated;   // a dedicated server picks its port
            steamWho.Visible = steamLabel.Visible = join && steam;
            steamOpt.Invalidate(); ipOpt.Invalidate();
        }

        void SetFriendsOnly(bool on)
        {
            friendsOnly = on;
            friendsOpt.Selected = on;
            friendsOpt.Text = on ? "[X] FRIENDS ONLY" : "[ ] FRIENDS ONLY";
            friendsOpt.Invalidate();
        }

        // This PC's Steam friend code (the number under Steam > Friends > Add a Friend), "" without Steam.
        static string MyFriendCode()
        {
            try {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam\ActiveProcess")) {
                    object v = k == null ? null : k.GetValue("ActiveUser");
                    if (v is int && (int)v != 0) return ((uint)(int)v).ToString();
                }
            } catch { }
            return "";
        }

        // GOG copies have no Steam in the game folder: those join by IP.
        bool SteamGame() { return gameDir == "" || File.Exists(Path.Combine(gameDir, "steam_api64.dll")); }

        // Status line: typed out a few letters per tick, with a blinking block cursor.
        void Say(string text) { statusText = "> " + text; typing = ""; }

        void Tick()
        {
            if (typing.Length < statusText.Length) {
                typing = statusText.Substring(0, Math.Min(statusText.Length, typing.Length + 2));
                status.Text = typing + "█";
                return;
            }
            if (Environment.TickCount / 500 % 2 == (cursorOn ? 1 : 0)) {
                cursorOn = !cursorOn;
                status.Text = typing + (cursorOn ? "█" : " ");
            }
        }

        // ---------- settings ----------

        void LoadSettings()
        {
            gameDir = Ini.Get(settings, "Launcher", "GameDir", "");
            if (gameDir == "" || !File.Exists(Path.Combine(gameDir, "Fallout4.exe"))) gameDir = FindGameDir();
            ip.Box.Text = Ini.Get(settings, "Launcher", "Server", "");
            port.Box.Text = Ini.Get(settings, "Launcher", "Port", "7779");
            name.Box.Text = Ini.Get(settings, "Launcher", "Name", Environment.UserName);
            steamWho.Box.Text = Ini.Get(settings, "Launcher", "SteamHost", "");
            password.Box.Text = Ini.Get(settings, "Launcher", "Password", "");
            SetFriendsOnly(Ini.Get(settings, "Launcher", "FriendsOnly", "1") != "0");
            viaSteam = Ini.Get(settings, "Launcher", "JoinVia", SteamGame() ? "Steam" : "IP") == "Steam";
            owner.Box.Text = Ini.Get(settings, "Launcher", "WorldOwner", "");
            string mode = Ini.Get(settings, "Launcher", "Mode", "Join");
            dedicated = mode == "Dedicated";
            SetMode(mode == "Host" || dedicated);
        }

        void SaveSettings()
        {
            Ini.Set(settings, "Launcher", "GameDir", gameDir);
            Ini.Set(settings, "Launcher", "Server", ip.Box.Text.Trim());
            Ini.Set(settings, "Launcher", wars ? "WarsPort" : "Port", port.Box.Text.Trim());
            Ini.Set(settings, "Launcher", "Name", name.Box.Text.Trim());
            Ini.Set(settings, "Launcher", "Mode", dedicated ? "Dedicated" : hostOpt.Selected ? "Host" : "Join");
            Ini.Set(settings, "Launcher", "WorldOwner", owner.Box.Text.Trim());
            Ini.Set(settings, "Launcher", "JoinVia", viaSteam ? "Steam" : "IP");
            Ini.Set(settings, "Launcher", "SteamHost", steamWho.Box.Text.Trim());
            Ini.Set(settings, "Launcher", "Password", password.Box.Text);
            Ini.Set(settings, "Launcher", "FriendsOnly", friendsOnly ? "1" : "0");
        }

        // Where the mod lives. Default: the game's own Data\F4SE\Plugins. A Mod Organizer setup can
        // point PluginsDir at its mod folder instead (and LaunchExe/LaunchArgs at MO2).
        string PluginsDir()
        {
            string over = Ini.Get(settings, "Launcher", "PluginsDir", "");
            return over != "" ? over : Path.Combine(gameDir, "Data", "F4SE", "Plugins");
        }

        static string FindGameDir()
        {
            try {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Bethesda Softworks\Fallout4")) {
                    string p = k == null ? null : k.GetValue("installed path") as string;
                    if (p != null && File.Exists(Path.Combine(p, "Fallout4.exe"))) return p.TrimEnd('\\');
                }
            } catch { }
            // Steam libraries (libraryfolders.vdf lists every library folder).
            try {
                string steam = null;
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                    steam = k == null ? null : k.GetValue("SteamPath") as string;
                if (steam != null) {
                    var libs = new List<string> { steam };
                    string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
                    if (File.Exists(vdf))
                        foreach (var line in File.ReadAllLines(vdf)) {
                            var t = line.Trim();
                            if (t.StartsWith("\"path\"")) {
                                var parts = t.Split('"');
                                if (parts.Length >= 4) libs.Add(parts[3].Replace(@"\\", @"\"));
                            }
                        }
                    foreach (var lib in libs) {
                        string p = Path.Combine(lib, "steamapps", "common", "Fallout 4");
                        if (File.Exists(Path.Combine(p, "Fallout4.exe"))) return p;
                    }
                }
            } catch { }
            return "";
        }

        void PickGameDir()
        {
            using (var d = new FolderBrowserDialog()) {
                d.Description = "Pick your Fallout 4 folder (the one with Fallout4.exe)";
                if (d.ShowDialog(this) == DialogResult.OK) {
                    if (!File.Exists(Path.Combine(d.SelectedPath, "Fallout4.exe"))) {
                        Say("FALLOUT4.EXE ISN'T IN THAT FOLDER.");
                        return;
                    }
                    gameDir = d.SelectedPath;
                    SaveSettings();
                    Refresh2();
                    Say("GAME FOLDER SET.");
                }
            }
        }

        // ---------- checks ----------

        string BundledDll() { return Path.Combine(baseDir, "mod", "F4MPClient.dll"); }

        // ---------- the launcher's own files ("f4mpclient.dll not found" on INSTALL) ----------

        // Opening FathersFallout.exe from inside the zip in Explorer runs a lone copy from %TEMP%\Temp1_<zip name>\...
        // without the mod and server folders next to it.
        bool RunningFromZip()
        {
            string d = baseDir.ToLowerInvariant();
            // Explorer: ...\Temp\Temp1_<name>.zip\, 7-Zip: ...\Temp\7zO<random>\.
            return d.Contains(".zip\\") || d.Contains("\\temp1_") || d.Contains("\\7zo");
        }

        // Null when everything the launcher ships with is there, else what happened and how to fix it.
        string PackageProblem()
        {
            if (File.Exists(BundledDll())) return null;
            if (RunningFromZip())
                return "YOU'RE RUNNING THE LAUNCHER FROM INSIDE THE ZIP. CLOSE THIS, RIGHT-CLICK THE ZIP > EXTRACT ALL, AND OPEN FATHERSFALLOUT.EXE IN THE NEW FOLDER.";
            if (!Directory.Exists(Path.Combine(baseDir, "mod")))
                return "NO 'MOD' FOLDER NEXT TO FATHERSFALLOUT.EXE. KEEP THE EXE IN ITS UNZIPPED FOLDER (FOR A DESKTOP ICON USE RIGHT-CLICK > SEND TO > DESKTOP).";
            return "MOD\\F4MPCLIENT.DLL IS GONE - YOUR ANTIVIRUS PROBABLY TOOK IT (FALSE ALARM). RESTORE IT FROM QUARANTINE, OR ALLOW THE FOLDER AND EXTRACT AGAIN.";
        }

        string PackageProblemShort()
        {
            if (RunningFromZip()) return "RUN FROM THE ZIP - EXTRACT IT FIRST";
            if (!Directory.Exists(Path.Combine(baseDir, "mod"))) return "NO 'MOD' FOLDER NEXT TO THE LAUNCHER";
            return "MOD FILE MISSING - ANTIVIRUS?";
        }

        // Why F4SE isn't where the game needs it (f4se_loader.exe + f4se_1_11_240.dll next to Fallout4.exe).
        string F4seProblem()
        {
            try {
                bool loader = File.Exists(Path.Combine(gameDir, "f4se_loader.exe"));
                if (loader && Directory.GetFiles(gameDir, "f4se_1_10_*.dll").Length > 0)
                    return "OLD F4SE (FOR 1.10) - GET THE 1.11.240 ONE";
                if (loader) return "F4SE_1_11_240.DLL MISSING - REINSTALL F4SE";
                if (File.Exists(Path.Combine(gameDir, "Data", "f4se_loader.exe")))
                    return "IN DATA - MOVE IT NEXT TO FALLOUT4.EXE";
                foreach (string sub in Directory.GetDirectories(gameDir))
                    if (File.Exists(Path.Combine(sub, "f4se_loader.exe")))
                        return "IN " + Path.GetFileName(sub).ToUpper() + " - MOVE FILES UP 1 FOLDER";
            } catch { }
            return "MISSING - LOADER + DLL GO NEXT TO FALLOUT4.EXE";
        }

        string AddressLibraryProblem(string plugins)
        {
            try {
                if (Directory.Exists(plugins) && Directory.GetFiles(plugins, "version-1-10-*.bin").Length > 0)
                    return "OLD VERSION (1.10) - GET THE 1.11.240 .BIN";
                foreach (string d in new[] { gameDir, Path.Combine(gameDir, "Data"), Path.Combine(gameDir, "Data", "F4SE") })
                    if (File.Exists(Path.Combine(d, "version-1-11-240-0.bin")))
                        return "WRONG FOLDER - .BIN GOES IN DATA\\F4SE\\PLUGINS";
            } catch { }
            return "MISSING - .BIN GOES IN DATA\\F4SE\\PLUGINS";
        }

        static string Hash(string file)
        {
            using (var sha = SHA1.Create()) using (var f = File.OpenRead(file))
                return BitConverter.ToString(sha.ComputeHash(f));
        }

        List<Check> RunChecks()
        {
            var list = new List<Check>();
            Func<string, bool, string, string, Check> add = (label, ok, detail, url) => {
                var c = new Check { Label = label, Ok = ok, Detail = detail, Url = url };
                list.Add(c);
                return c;
            };
            bool game = gameDir != "" && File.Exists(Path.Combine(gameDir, "Fallout4.exe"));
            // A game that isn't 1.11.240 (old-gen downgrade, Game Pass, a newer patch) makes f4se_loader quit at once:
            // PLAY flashed a console and nothing started while every check was green (2026-11-13 report).
            string ver = game ? GameVersion() : "";
            bool rightVer = game && !ver.Contains("NEEDS");
            add("FALLOUT 4", rightVer, !game ? "NOT FOUND - USE [ GAME FOLDER ]" : ver, null);
            if (!game) return list;
            bool f4se = File.Exists(Path.Combine(gameDir, "f4se_loader.exe")) && File.Exists(Path.Combine(gameDir, "f4se_1_11_240.dll"));
            // Any copy of F4SE works (Nexus or f4se.silverlock.org: the same files). What goes wrong is where it
            // was unzipped, or an old build.
            add("F4SE", f4se, f4se ? "INSTALLED" : F4seProblem(), "https://f4se.silverlock.org/");
            string plugins = Path.Combine(gameDir, "Data", "F4SE", "Plugins");
            bool addr = File.Exists(Path.Combine(plugins, "version-1-11-240-0.bin")) || ModOrganizer();
            add("ADDRESS LIBRARY", addr, addr ? "INSTALLED" : AddressLibraryProblem(plugins),
                "https://www.nexusmods.com/fallout4/mods/47327");
            bool menu = File.Exists(Path.Combine(plugins, "F4SEMenuFramework.dll")) || ModOrganizer();
            add("MENU FRAMEWORK", menu, menu ? "INSTALLED" : "MISSING - F4SE, INTERFACE, SCRIPTS INTO DATA",
                "https://www.nexusmods.com/fallout4/mods/105090");
            string installed = Path.Combine(PluginsDir(), "F4MPClient.dll");
            bool have = File.Exists(installed), bundled = File.Exists(BundledDll());
            bool current = have && bundled && Hash(installed) == Hash(BundledDll());
            if (!bundled) {
                // The launcher's own files aren't there: run from inside the zip, the exe moved out of its folder,
                // or an antivirus took the DLL. PLAY can't fix that, so it's a failure, not a warning.
                var c = add("FATHERSFALLOUT", false, PackageProblemShort(), null);
                c.Hard = true;
            } else
                add("FATHERSFALLOUT", current, !have ? "NOT INSTALLED - PLAY INSTALLS IT" :
                    (current ? "UP TO DATE" : "OLDER VERSION - PLAY UPDATES IT"), null);
            var extra = ExtraPlugins();
            add("MOD LIST", extra.Count == 0, extra.Count == 0 ? "GAME + DLC ONLY (MATCHES THE HOST)" :
                "EXTRA: " + string.Join(", ", extra.Take(3)).ToUpper() + (extra.Count > 3 ? " ..." : "") + " - HOST NEEDS THE SAME", null);
            // Loading screens: uGridsToLoad above the game's 5 (old co-op tips, "distant detail" guides) made one
            // host's loads 31-36 s instead of 13-14 s (Update 28). Warn and offer to put it back.
            string where;
            int grids = GameIniValue("uGridsToLoad", out where);
            bool gridsOk = grids <= 5;
            var load = add("LOAD SETTINGS", gridsOk, grids < 0 ? "GAME DEFAULT" :
                gridsOk ? "GRIDS " + grids + " (FAST LOADS)" : "GRIDS " + grids + " - SLOW LOADING SCREENS", null);
            if (!gridsOk) load.Fix = FixLoadSettings;
            return list;
        }

        bool ModOrganizer() { return Ini.Get(settings, "Launcher", "PluginsDir", "") != ""; }

        // ---------- game settings (Fallout4.ini / Fallout4Prefs.ini / Fallout4Custom.ini) ----------

        // Where the game reads its ini files: Documents\My Games\Fallout4, or a Mod Organizer profile with its own
        // copies (LocalSettings) next to the profile's plugins.txt. [Launcher] GameIniDir overrides both.
        string GameIniDir()
        {
            string over = Ini.Get(settings, "Launcher", "GameIniDir", "");
            if (over != "") return over;
            string pt = Ini.Get(settings, "Launcher", "PluginsTxt", "");
            if (pt != "") {
                try {
                    string d = Path.GetDirectoryName(pt);
                    if (File.Exists(Path.Combine(d, "Fallout4Prefs.ini"))) return d;
                } catch { }
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Fallout4");
        }

        // Read in the game's order: Fallout4.ini, then Prefs, then Custom (the last one that sets it wins).
        static readonly string[] GameInis = { "Fallout4.ini", "Fallout4Prefs.ini", "Fallout4Custom.ini" };

        // The value the game ends up with for a [General] number, -1 when no file sets it.
        int GameIniValue(string key, out string where)
        {
            int value = -1;
            where = "";
            foreach (string name in GameInis) {
                string f = Path.Combine(GameIniDir(), name);
                if (!File.Exists(f)) continue;
                int v;
                if (int.TryParse(Ini.Get(f, "General", key, "").Trim(), out v)) { value = v; where = name; }
            }
            return value;
        }

        // Back to the game's own grid (5) in every file that raised it; a raised cell buffer goes back to 36.
        // Each file is copied once to <name>.fathersfallout-backup first.
        void FixLoadSettings()
        {
            int changed = 0;
            try {
                foreach (string name in GameInis) {
                    string f = Path.Combine(GameIniDir(), name);
                    if (!File.Exists(f)) continue;
                    int grids, buffer;
                    bool raisedGrids = int.TryParse(Ini.Get(f, "General", "uGridsToLoad", "").Trim(), out grids) && grids > 5;
                    bool raisedBuffer = int.TryParse(Ini.Get(f, "General", "uExterior Cell Buffer", "").Trim(), out buffer) && buffer > 47;
                    if (!raisedGrids && !raisedBuffer) continue;
                    string backup = f + ".fathersfallout-backup";
                    if (!File.Exists(backup)) File.Copy(f, backup);
                    if (raisedGrids) Ini.Set(f, "General", "uGridsToLoad", "5");
                    if (raisedGrids || raisedBuffer) Ini.Set(f, "General", "uExterior Cell Buffer", "36");
                    changed++;
                }
            } catch (Exception e) {
                Say("COULDN'T CHANGE THE GAME SETTINGS: " + e.Message.ToUpper());
                return;
            }
            Refresh2();
            Say(changed > 0 ? "LOAD SETTINGS FIXED (GRIDS 5). BACKUPS SAVED NEXT TO THE GAME'S INI FILES. RESTART THE GAME IF IT'S OPEN."
                            : "NOTHING TO CHANGE.");
        }

        string GameVersion()
        {
            try {
                var v = FileVersionInfo.GetVersionInfo(Path.Combine(gameDir, "Fallout4.exe"));
                return "VERSION " + v.FileVersion + (v.FileVersion.StartsWith("1.11.240") ? "" : "  (NEEDS 1.11.240)");
            } catch { return ""; }
        }

        // Active plugins beyond the base game, DLC and Creation Club (the host plays with exactly those).
        List<string> ExtraPlugins()
        {
            var extra = new List<string>();
            try {
                string file = Ini.Get(settings, "Launcher", "PluginsTxt",
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Fallout4", "plugins.txt"));
                if (!File.Exists(file)) return extra;
                var base_ = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                    "Fallout4.esm", "DLCRobot.esm", "DLCworkshop01.esm", "DLCCoast.esm", "DLCworkshop02.esm",
                    "DLCworkshop03.esm", "DLCNukaWorld.esm", "DLCUltraHighResolution.esm" };
                foreach (var line in File.ReadAllLines(file)) {
                    var t = line.Trim();
                    if (!t.StartsWith("*")) continue;
                    t = t.Substring(1);
                    if (base_.Contains(t) || t.StartsWith("cc", StringComparison.OrdinalIgnoreCase)) continue;
                    extra.Add(t);
                }
            } catch { }
            return extra;
        }

        // ---------- saves ----------

        static string SavesDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Fallout4", "Saves");
        }

        static string ReadWString(BinaryReader r)
        {
            int n = r.ReadUInt16();
            return Encoding.UTF8.GetString(r.ReadBytes(n));
        }

        // .fos header: "FO4_SAVEGAME", header size, version, save number, player name, level, location...
        static SaveInfo ReadSave(string file)
        {
            var s = new SaveInfo { File = file, Name = Path.GetFileNameWithoutExtension(file), When = File.GetLastWriteTime(file) };
            try {
                using (var r = new BinaryReader(File.OpenRead(file))) {
                    if (Encoding.ASCII.GetString(r.ReadBytes(12)) != "FO4_SAVEGAME") return s;
                    r.ReadUInt32(); r.ReadUInt32(); r.ReadUInt32();
                    s.Player = ReadWString(r);
                    s.Level = (int)r.ReadUInt32();
                    s.Location = ReadWString(r);
                }
            } catch { }
            return s;
        }

        void LoadSaves()
        {
            saves = new List<SaveInfo>();
            saveMenu.Items.Clear();
            var dir = SavesDir();
            // Each mode lists its own saves only: Wasteland Wars saves never show up for the campaign, nor the other way round.
            if (Directory.Exists(dir))
                saves = new DirectoryInfo(dir).GetFiles("*.fos").OrderByDescending(f => f.LastWriteTime)
                    .Where(f => IsWarsSave(f.FullName) == wars).Take(40)
                    .Select(f => ReadSave(f.FullName)).ToList();
            if (wars) saves.Insert(saves.Count > 0 ? 1 : 0, new SaveInfo { NewWar = true, Player = "NEW WAR" });
            foreach (var s in saves) {
                var item = new ToolStripMenuItem(s.ToString()) { ForeColor = Pip.Green, Tag = s };
                item.Click += delegate(object o, EventArgs e) { PickSave((SaveInfo)((ToolStripItem)o).Tag); };
                saveMenu.Items.Add(item);
            }
            // The newest save is almost always the one to play (a remembered older one hid new characters).
            PickSave(saves.FirstOrDefault());
        }

        void PickSave(SaveInfo s)
        {
            save = s;
            saveButton.Text = s == null ? "[ NO SAVES FOUND ]" : "[ " + s + "  ▼ ]";
            // Co-op only starts once the character has left Vault 111 (the mod refuses intro saves). A level 1 save
            // in the vault is often one of those: say so here, before the game has loaded for a minute.
            if (saveHint == null || wars || dedicated) return;
            bool intro = s != null && !s.NewWar && s.Level <= 1 && (s.Location ?? "").IndexOf("Vault 111", StringComparison.OrdinalIgnoreCase) >= 0;
            if (intro) { saveHint.Text = IntroHint; saveHint.ForeColor = Pip.Amber; }
            else if (saveHint.Text == IntroHint) { saveHint.Text = CampaignHint; saveHint.ForeColor = Pip.Dim; }
        }

        // ---------- actions ----------

        void Refresh2()
        {
            foreach (var c in checkRows) { Controls.Remove(c); c.Dispose(); }
            checkRows.Clear();
            int x = LeftW + 30, y = 80;
            foreach (var c in RunChecks()) {
                // Things PLAY fixes by itself (the mod's version) or that only might matter (extra mods)
                // are warnings, not failures.
                bool soft = !c.Hard && (c.Label == "FATHERSFALLOUT" || c.Label == "MOD LIST" || c.Label == "LOAD SETTINGS");
                var mark = AddText(c.Ok ? "[ OK ]" : (soft ? "[ !! ]" : "[FAIL]"), x, y, c.Ok ? Pip.Green : Pip.Amber, 10f);
                var label = AddText(c.Label.PadRight(16, '.'), x + 64, y, c.Ok ? Pip.Mid : Pip.Amber, 10f);
                var detail = AddText(c.Detail, x + 220, y, c.Ok ? Pip.Green : Pip.Amber, 10f);
                checkRows.Add(mark); checkRows.Add(label); checkRows.Add(detail);
                if (!c.Ok && c.Fix != null) {
                    var fix = new LinkLabel { Text = "FIX IT >", AutoSize = true, BackColor = Color.Transparent, LinkColor = Pip.Amber,
                        ActiveLinkColor = Pip.Green, Font = Pip.Font(10f, FontStyle.Bold), Location = new Point(W - 140, y) };
                    Action act = c.Fix;
                    fix.LinkClicked += delegate { act(); };
                    Controls.Add(fix);
                    checkRows.Add(fix);
                } else if (!c.Ok && c.Url != null) {
                    var link = new LinkLabel { Text = "DOWNLOAD >", AutoSize = true, BackColor = Color.Transparent, LinkColor = Pip.Amber,
                        ActiveLinkColor = Pip.Green, Font = Pip.Font(10f, FontStyle.Bold), Location = new Point(W - 140, y) };
                    string url = c.Url;
                    link.LinkClicked += delegate { Process.Start(url); };
                    Controls.Add(link);
                    checkRows.Add(link);
                }
                y += 22;   // 7 rows above the install button
            }
            LoadSaves();
        }

        bool InstallMod(bool tell)
        {
            try {
                if (!File.Exists(BundledDll())) {
                    Say(PackageProblem() ?? "THE LAUNCHER'S 'MOD' FOLDER IS MISSING F4MPCLIENT.DLL.");
                    return false;
                }
                Directory.CreateDirectory(PluginsDir());
                File.Copy(BundledDll(), Path.Combine(PluginsDir(), "F4MPClient.dll"), true);
                if (tell) Say("FATHERSFALLOUT INSTALLED.");
                return true;
            } catch (Exception e) {
                Say("COULDN'T INSTALL: " + e.Message.ToUpper() + " - RUN THE LAUNCHER AS ADMINISTRATOR ONCE.");
                return false;
            }
        }

        static IEnumerable<string> LanAddresses()
        {
            return Dns.GetHostEntry(Dns.GetHostName()).AddressList
                .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)).Select(a => a.ToString());
        }

        void ShowHostIp()
        {
            string lan = string.Join(", ", LanAddresses());
            string pub = "?";
            try {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
                using (var wc = new WebClient()) pub = wc.DownloadString("https://api.ipify.org").Trim();
            } catch { }
            hostInfo.Text = "INTERNET: " + pub + "    SAME HOUSE: " + lan;
            if (pub != "?") Clipboard.SetText(pub);
            Say("INTERNET IP COPIED. FRIENDS ONLINE NEED UDP PORT " + port.Box.Text + " FORWARDED TO THIS PC.");
        }

        string ServerExe()
        {
            string over = Ini.Get(settings, "Launcher", "ServerExe", "");
            return over != "" ? over : Path.Combine(baseDir, "server", "FathersFalloutServer.exe");
        }

        // Windows Firewall approves a program by its path. Every update came in a new folder, so the
        // server was a "new" program each time and one cancelled prompt blocked all friends.
        // The server always runs from the same folder; updates are copied over it.
        // Wasteland Wars: the same server program as FathersFalloutWarsServer.exe in its own folder (own config.json and
        // port), so it never shares a server with the campaign; the program knows the mode by its name.
        string StableServerExe(bool a_wars = false)
        {
            string src = Path.GetDirectoryName(ServerExe());
            string dst = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FathersFallout", a_wars ? "server-wars" : "server");
            try {
                Directory.CreateDirectory(dst);
                foreach (string f in Directory.GetFiles(src)) {
                    if (Path.GetFileName(f).ToLowerInvariant() == "logs.log") continue;
                    string fname = Path.GetFileName(f);
                    if (a_wars && fname.Equals("config.json", StringComparison.OrdinalIgnoreCase)) continue;   // its own (port 7790)
                    if (a_wars && fname.Equals(Path.GetFileName(ServerExe()), StringComparison.OrdinalIgnoreCase)) fname = "FathersFalloutWarsServer.exe";
                    string to = Path.Combine(dst, fname);
                    var a = new FileInfo(f);
                    var b = new FileInfo(to);
                    if (!b.Exists || a.Length != b.Length || a.LastWriteTimeUtc != b.LastWriteTimeUtc) File.Copy(f, to, true);
                }
                return Path.Combine(dst, a_wars ? "FathersFalloutWarsServer.exe" : Path.GetFileName(ServerExe()));
            } catch (Exception) {
                return ServerExe();   // the copy failed (server still running?): use the package's own
            }
        }

        // Bug reports: a copy of the co-op log on the Desktop with personal details blanked out (IP
        // addresses, Steam IDs, friend codes, the Windows user name in folder paths), then the report form.
        void ShareLog()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Fallout4", "F4SE");
            string log = Path.Combine(dir, "FathersFallout.log");
            // The game rewrites its log on every start, so a player who relaunched after a crash only sent
            // the new session: since Update 24 the one before is kept as FathersFallout-previous.log.
            string previous = Path.Combine(dir, "FathersFallout-previous.log");
            // No log yet (the game never started with the mod): the setup report alone still says why.
            bool noLog = !File.Exists(log) && !File.Exists(previous);
            try {
                string text = "";
                if (noLog) text += "===== NO CO-OP LOG YET (the game hasn't run with FathersFallout on this PC) =====\r\n";
                string f4seLog = Path.Combine(dir, "f4se_loader.log");
                if (File.Exists(f4seLog))
                    text += "===== F4SE LOADER LOG (" + File.GetLastWriteTime(f4seLog).ToString("yyyy-MM-dd HH:mm") + ") =====\r\n" + ReadShared(f4seLog) + "\r\n\r\n";
                if (File.Exists(log))
                    text += "===== LATEST SESSION (" + File.GetLastWriteTime(log).ToString("yyyy-MM-dd HH:mm") + ") =====\r\n" + ReadShared(log) + "\r\n";
                if (File.Exists(previous))
                    text += "\r\n===== SESSION BEFORE THAT (" + File.GetLastWriteTime(previous).ToString("yyyy-MM-dd HH:mm") + ") =====\r\n" + ReadShared(previous);
                // The setup report goes in after cleaning: it has no personal details, and the IP filter took the
                // game version (1.11.240.0 looks like an address) - the line install reports need most.
                text = SetupReport() + "\r\n" + CleanLog(text);
                string outFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "FathersFallout-log-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".txt");
                File.WriteAllText(outFile, "FathersFallout log for a bug report (personal details removed by the launcher)\r\n" +
                    "Launcher " + Assembly.GetExecutingAssembly().GetName().Version + "\r\n\r\n" + text);
                Process.Start("explorer.exe", "/select,\"" + outFile + "\"");
                try { Process.Start(new ProcessStartInfo(IssuesUrl) { UseShellExecute = true }); } catch { }
                Say(noLog ? "SETUP REPORT SAVED TO YOUR DESKTOP (NO GAME LOG YET). ATTACH IT TO THE BUG REPORT PAGE THAT JUST OPENED."
                          : "LOG SAVED TO YOUR DESKTOP WITH PERSONAL INFO REMOVED. ATTACH IT TO THE BUG REPORT PAGE THAT JUST OPENED.");
            } catch (Exception e) {
                Say("COULDN'T COPY THE LOG: " + e.Message.ToUpper());
            }
        }

        // What the launcher sees on this PC, at the top of every shared log: most install reports are answered by it.
        string SetupReport()
        {
            var sb = new StringBuilder("===== SETUP (what the launcher sees) =====\r\n");
            try {
                foreach (var c in RunChecks())
                    sb.Append((c.Ok ? "[ OK ] " : (c.Hard || !(c.Label == "FATHERSFALLOUT" || c.Label == "MOD LIST" || c.Label == "LOAD SETTINGS")) ? "[FAIL] " : "[ !! ] ") +
                              c.Label.PadRight(16) + c.Detail + "\r\n");
                sb.Append("Mode: " + (wars ? "Wasteland Wars" : "Campaign") + ", " +
                          (dedicated ? "dedicated server" : hostOpt.Selected ? "host" : viaSteam ? "join through Steam" : "join by IP") + "\r\n");
                sb.Append("Copy: " + (SteamGame() ? "Steam" : "not Steam (GOG?)") + ", Mod Organizer: " + (ModOrganizer() ? "yes" : "no") + "\r\n");
                sb.Append("Launcher files: mod dll " + (File.Exists(BundledDll()) ? "present" : "MISSING") +
                          ", server " + (File.Exists(ServerExe()) ? "present" : "MISSING") +
                          (RunningFromZip() ? ", RUN FROM INSIDE THE ZIP / TEMP FOLDER" : "") + "\r\n");
                var extra = ExtraPlugins();
                sb.Append("Extra plugins (" + extra.Count + "): " + string.Join(", ", extra) + "\r\n");
            } catch (Exception e) { sb.Append("(setup check failed: " + e.Message + ")\r\n"); }
            return sb.ToString();
        }

        static string ReadShared(string path)
        {
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var r = new StreamReader(f)) return r.ReadToEnd();
        }

        static string CleanLog(string t)
        {
            // IPv4 addresses except 127.0.0.1 (this PC) and version numbers (0.x.x.x).
            t = System.Text.RegularExpressions.Regex.Replace(t, @"\b(?!127\.0\.0\.1\b)([1-9]\d{0,2})\.\d{1,3}\.\d{1,3}\.\d{1,3}\b", "x.x.x.x");
            t = System.Text.RegularExpressions.Regex.Replace(t, @"\b7656119\d{10}\b", "[steam id]");
            t = System.Text.RegularExpressions.Regex.Replace(t, @"(friend code )\d+", "$1[hidden]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            t = System.Text.RegularExpressions.Regex.Replace(t, @"([A-Za-z]:\\Users\\)[^\\/\r\n]+", "$1[user]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            t = System.Text.RegularExpressions.Regex.Replace(t, @"(steam:)[^\s""']+", "$1[host]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return t;
        }

        // ---------- dedicated server ----------

        static bool ServerRunning(string exeName)
        {
            try { return Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exeName)).Length > 0; } catch { return false; }
        }

        // The server program on its own, in its own window, from the same stable folder a host's game uses (so a
        // Wasteland Wars server carries on the same war). config.json keeps everything else the owner set in it.
        void StartDedicated()
        {
            string exeName = wars ? "FathersFalloutWarsServer.exe" : "FathersFalloutServer.exe";
            if (!File.Exists(ServerExe())) { Say("THE LAUNCHER'S 'SERVER' FOLDER IS MISSING FATHERSFALLOUTSERVER.EXE."); return; }
            if (ServerRunning(exeName) || (!wars && ServerRunning("F4MPServer.exe"))) {
                Say("A " + (wars ? "WARS " : "") + "SERVER IS ALREADY RUNNING ON THIS PC. CLOSE ITS WINDOW AND TRY AGAIN.");
                return;
            }
            int portNo;
            if (!int.TryParse(port.Box.Text.Trim(), out portNo) || portNo < 1 || portNo > 65535) { Say("TYPE A PORT NUMBER (CAMPAIGN 7779, WARS 7790)."); return; }
            if (password.Box.Text.Length > 31) { Say("THE PASSWORD CAN BE 31 CHARACTERS AT MOST."); return; }
            SaveSettings();
            string exe = StableServerExe(wars);
            string dir = Path.GetDirectoryName(exe);
            try {
                string cfgFile = Path.Combine(dir, "config.json");
                var json = new JavaScriptSerializer();
                var cfg = File.Exists(cfgFile) ? json.Deserialize<Dictionary<string, object>>(File.ReadAllText(cfgFile)) : null;
                if (cfg == null) {
                    cfg = new Dictionary<string, object>();
                    cfg["server-name"] = wars ? "FathersFallout Wasteland Wars" : "FathersFallout Server";
                    cfg["master-server"] = "";
                    cfg["ip"] = "127.0.0.1";
                    cfg["run-as-service"] = false;
                    cfg["player-limit"] = 100;
                    cfg["tick-rate"] = 60;
                    cfg["log-location"] = "./logs.log";
                }
                cfg["port"] = portNo;
                cfg["world-owner"] = wars ? "" : owner.Box.Text.Trim();
                File.WriteAllText(cfgFile, json.Serialize(cfg));
            } catch (Exception e) {
                Say("COULDN'T WRITE THE SERVER SETTINGS: " + e.Message.ToUpper());
                return;
            }
            try {
                // The password goes in the server's environment (not its command line, which other programs can read).
                var psi = new ProcessStartInfo(exe, "--dedicated") { WorkingDirectory = dir, UseShellExecute = false };
                psi.EnvironmentVariables["FF_SERVER_PASSWORD"] = password.Box.Text;
                Process.Start(psi);
                Say("SERVER RUNNING IN ITS OWN WINDOW - KEEP IT OPEN. TO PLAY HERE TOO: JOIN > BY IP > 127.0.0.1");
                saveHint.Text = "ALLOW IT IN THE FIREWALL. ONLINE FRIENDS: FORWARD UDP " + portNo + ", SEND THEM MY IP.";
            } catch (Exception e) {
                Say("COULDN'T START THE SERVER: " + e.Message.ToUpper());
            }
        }

        void Play()
        {
            if (dedicated) { StartDedicated(); return; }
            if (save == null) { Say("PICK A SAVE FIRST (OR MAKE ONE: NEW GAME, LEAVE VAULT 111, SAVE)."); return; }
            bool host = hostOpt.Selected;
            if (!host && viaSteam && !SteamGame()) { Say("THIS COPY OF FALLOUT 4 ISN'T ON STEAM (GOG?): CHOOSE BY IP."); return; }
            if (!host && !viaSteam && ip.Box.Text.Trim() == "") { Say("TYPE THE HOST'S IP ADDRESS."); return; }
            if (password.Box.Text.Length > 31) { Say("THE PASSWORD CAN BE 31 CHARACTERS AT MOST."); return; }
            string problem = PackageProblem();
            if (problem != null) { Say(problem); return; }
            if (host && !File.Exists(ServerExe())) {
                Say("SERVER\\FATHERSFALLOUTSERVER.EXE IS GONE (HOSTS NEED IT) - ANTIVIRUS? RESTORE IT FROM QUARANTINE, OR EXTRACT THE ZIP AGAIN.");
                return;
            }
            var failed = RunChecks().Where(c => !c.Ok && (c.Hard || (c.Label != "MOD LIST" && c.Label != "FATHERSFALLOUT" && c.Label != "LOAD SETTINGS"))).ToList();
            var wrongGame = failed.FirstOrDefault(c => c.Label == "FALLOUT 4" && c.Detail.Contains("NEEDS"));
            if (wrongGame != null) {
                Say("FALLOUT 4 IS " + wrongGame.Detail + ": F4SE AND THE MOD ONLY RUN ON 1.11.240 (THE CURRENT STEAM VERSION). A DOWNGRADED OR OLDER GAME WON'T START.");
                return;
            }
            if (failed.Count > 0) {
                Say("MISSING: " + string.Join(", ", failed.Select(c => c.Label)) + ". USE THE DOWNLOAD LINKS ABOVE.");
                return;
            }
            if (!InstallMod(false)) return;   // always play with the launcher's version
            SaveSettings();

            // The mod's settings: FathersFallout.ini since Update 23 (an older F4MP.ini moves over once).
            string ini = Path.Combine(PluginsDir(), "FathersFallout.ini");
            string legacyIni = Path.Combine(PluginsDir(), "F4MP.ini");
            try { if (!File.Exists(ini) && File.Exists(legacyIni)) File.Move(legacyIni, ini); } catch { }
            // Wasteland Wars keeps its connection settings in [Wars]: [Connect] stays the campaign's, untouched.
            string sec = wars ? "Wars" : "Connect";
            Ini.Set(ini, sec, "AutoConnect", "1");
            Ini.Set(ini, sec, "Host", host ? "1" : "0");
            string who = steamWho.Box.Text.Trim();
            Ini.Set(ini, sec, "Server", host ? "127.0.0.1" : viaSteam ? (who == "" ? "steam" : "steam:" + who) : ip.Box.Text.Trim());
            Ini.Set(ini, sec, "Steam", "1");   // a host also takes Steam friends
            Ini.Set(ini, sec, "Port", port.Box.Text.Trim());
            Ini.Set(ini, sec, "Name", name.Box.Text.Trim());
            Ini.Set(ini, sec, "Password", password.Box.Text);
            Ini.Set(ini, sec, "SteamFriendsOnly", friendsOnly ? "1" : "0");
            if (host && File.Exists(ServerExe())) Ini.Set(ini, sec, "ServerExe", wars ? StableServerExe(true) : StableServerExe());
            // [Mode] Game and [Launch] NewWar are read once by the mod and cleared: the next start is the campaign again.
            if (wars) {
                Ini.Set(ini, "Mode", "Game", "wars");
                if (save.NewWar) { Ini.Set(ini, "Launch", "NewWar", "1"); Ini.Remove(ini, "Launch", "LoadSave"); }
                else { Ini.Remove(ini, "Launch", "NewWar"); Ini.Set(ini, "Launch", "LoadSave", save.Name); }
            } else {
                Ini.Remove(ini, "Mode", "Game");
                Ini.Remove(ini, "Launch", "NewWar");
                Ini.Set(ini, "Launch", "LoadSave", save.Name);
            }

            if (Process.GetProcessesByName("Fallout4").Length > 0) { Say("FALLOUT 4 IS ALREADY RUNNING: CLOSE IT FIRST, THEN PRESS PLAY."); return; }
            if (SteamGame() && Process.GetProcessesByName("steam").Length == 0) {
                // The Steam copy restarts itself through Steam (without F4SE) when Steam is closed.
                try { Process.Start(new ProcessStartInfo("steam://open/main") { UseShellExecute = true }); } catch { }
                Say("STEAM ISN'T RUNNING. STARTING IT: LOG IN, THEN PRESS PLAY AGAIN.");
                return;
            }
            string exe = Ini.Get(settings, "Launcher", "LaunchExe", Path.Combine(gameDir, "f4se_loader.exe"));
            string args = Ini.Get(settings, "Launcher", "LaunchArgs", "");
            try {
                var psi = new ProcessStartInfo(exe, args) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = true };
                DateTime started = DateTime.Now;
                Process.Start(psi);
                WatchLaunch(started);
                if (wars && save.NewWar) Say("STARTING FALLOUT 4... A NEW WAR BEGINS. YOU COULD START ANYWHERE.");
                else Say("STARTING FALLOUT 4... LOADING " + save.Player.ToUpper() + " AND " + (host ? "HOSTING." : viaSteam ? "JOINING THROUGH STEAM." : "JOINING.") + " GOOD LUCK OUT THERE.");
            } catch (Exception e) {
                Say("COULDN'T START THE GAME: " + e.Message.ToUpper());
            }
        }
    }

    partial class MainForm
    {
        // PLAY starts f4se_loader (a console program) that starts Fallout4.exe and quits. If the game never shows up,
        // say why instead of leaving the player with a flashed console window and nothing else.
        Timer launchWatch;
        void WatchLaunch(DateTime started)
        {
            if (launchWatch != null) { launchWatch.Stop(); launchWatch.Dispose(); }
            launchWatch = new Timer { Interval = 1000 };
            int seconds = 0;
            launchWatch.Tick += (o, e) => {
                seconds++;
                if (Process.GetProcessesByName("Fallout4").Length > 0) { launchWatch.Stop(); return; }
                if (seconds < 30) return;
                launchWatch.Stop();
                Say("FALLOUT 4 DIDN'T START. " + LoaderProblem(started));
            };
            launchWatch.Start();
        }

        // The reason from F4SE's own log (Documents\My Games\Fallout4\F4SE4se_loader.log), when it wrote one.
        string LoaderProblem(DateTime started)
        {
            try {
                string log = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "My Games", "Fallout4", "F4SE", "f4se_loader.log");
                if (!File.Exists(log) || File.GetLastWriteTime(log) < started.AddSeconds(-2))
                    return "F4SE WROTE NO LOG: YOUR ANTIVIRUS MAY HAVE BLOCKED F4SE_LOADER.EXE (ALLOW IT), OR RUN F4SE_LOADER.EXE FROM THE GAME FOLDER ONCE TO SEE ITS MESSAGE.";
                string[] lines = File.ReadAllLines(log);
                string text = string.Join(" ", lines).ToLower();
                if (text.Contains("unsupported") || text.Contains("please update"))
                    foreach (string l in lines.Reverse())
                        if (l.ToLower().Contains("unsupported") || l.ToLower().Contains("please update") || l.ToLower().Contains("runtime"))
                            return "F4SE SAYS: " + l.Trim().ToUpper() + " - THE MOD NEEDS FALLOUT 4 1.11.240 WITH F4SE 0.7.6 OR NEWER.";
                if (text.Contains("winstore") || text.Contains("microsoft store") || text.Contains("game pass"))
                    return "THE GAME PASS / MICROSOFT STORE COPY CAN'T RUN F4SE: THE STEAM OR GOG COPY IS NEEDED.";
                if (text.Contains("couldn't find") || text.Contains("not found") || text.Contains("missing"))
                    foreach (string l in lines.Reverse())
                        if (l.ToLower().Contains("couldn't") || l.ToLower().Contains("not found") || l.ToLower().Contains("missing"))
                            return "F4SE SAYS: " + l.Trim().ToUpper();
                string last = lines.Where(l => l.Trim() != "").LastOrDefault() ?? "";
                if (last.Trim() == "launching")
                    return "F4SE STARTED IT BUT THE GAME CLOSED AT ONCE: CHECK THAT STEAM IS LOGGED IN AND FALLOUT 4 STARTS FROM STEAM, THEN TRY AGAIN.";
                return "F4SE'S LAST WORDS: " + last.Trim().ToUpper() + " (FULL LOG: DOCUMENTS/MY GAMES/FALLOUT4/F4SE/F4SE_LOADER.LOG)";
            } catch { return "SEE DOCUMENTS/MY GAMES/FALLOUT4/F4SE/F4SE_LOADER.LOG."; }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
