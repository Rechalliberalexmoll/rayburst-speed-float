using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace RayburstSpeedFloat
{
    internal static class Program
    {
        internal const string WindowTitle = "RayburstSpeedFloat";
        private const string MutexName = @"Local\RayburstSpeedFloat.SingleInstance";

        internal static readonly uint AttentionMessage =
            RegisterWindowMessage("RayburstSpeedFloat.Attention");

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string windowName);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int cmd);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    NudgeRunningInstance();
                    return;
                }

                try { SetProcessDPIAware(); }
                catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new FloatWindow());
                GC.KeepAlive(mutex);
            }
        }

        private static void NudgeRunningInstance()
        {
            IntPtr hWnd = FindWindow(null, WindowTitle);
            if (hWnd == IntPtr.Zero) return;
            ShowWindow(hWnd, 5);
            SetForegroundWindow(hWnd);
            if (AttentionMessage != 0) PostMessage(hWnd, AttentionMessage, IntPtr.Zero, IntPtr.Zero);
        }
    }

    internal sealed class Sample
    {
        public double Down;
        public double Up;
        public int Active;
    }

    internal sealed class Settings
    {
        public int WindowMinutes = 10;
        public bool ShowUpload = true;
        public int OpacityPercent = 96;
        public int X = int.MinValue;
        public int Y = int.MinValue;

        private static string PathOf()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "RayburstSpeedFloat");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "settings.ini");
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                string p = PathOf();
                if (!File.Exists(p)) return s;
                foreach (string line in File.ReadAllLines(p))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    int n;
                    if (k == "window" && int.TryParse(v, out n)) s.WindowMinutes = n;
                    else if (k == "upload") s.ShowUpload = v == "1";
                    else if (k == "opacity" && int.TryParse(v, out n)) s.OpacityPercent = n;
                    else if (k == "x" && int.TryParse(v, out n)) s.X = n;
                    else if (k == "y" && int.TryParse(v, out n)) s.Y = n;
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("window=" + WindowMinutes);
                sb.AppendLine("upload=" + (ShowUpload ? "1" : "0"));
                sb.AppendLine("opacity=" + OpacityPercent);
                sb.AppendLine("x=" + X);
                sb.AppendLine("y=" + Y);
                File.WriteAllText(PathOf(), sb.ToString());
            }
            catch { }
        }
    }

    internal enum Lang { ZhHans, ZhHant, En }

    internal sealed class Strings
    {
        public Lang Code;
        public string Tag;
        public string WindowSection;
        public string OpacitySection;
        public string ShowUpload;
        public string Autostart;
        public string Quit;
        public string NotConfigured;
        public string NotRunning;
        public string NoResponse;
        public string ParseError;

        public string Minute(int n)
        {
            return Code == Lang.En ? n + "m" : n + " 分";
        }

        public string Task(int n)
        {
            if (Code == Lang.En) return n == 1 ? "1 task" : n + " tasks";
            return n + (Code == Lang.ZhHant ? " 任務" : " 任务");
        }

        public string SpanSeconds(int n)
        {
            return Code == Lang.En ? "last " + n + "s" : "近 " + n + " 秒";
        }

        public string SpanMinutes(int n)
        {
            return Code == Lang.En ? "last " + n + "m" : "近 " + n + " 分";
        }

        public string Avg(string v)
        {
            return Code == Lang.En ? "avg " + v : "均 " + v;
        }

        public string Peak(string v)
        {
            return Code == Lang.En ? "peak " + v : "峰 " + v;
        }

        public static Strings For(string locale)
        {
            string l = (locale ?? "").ToLowerInvariant();
            if (l.StartsWith("zh"))
            {
                if (l.Contains("tw") || l.Contains("hk") || l.Contains("hant")) return ZhHant();
                return ZhHans();
            }
            return En();
        }

        private static Strings ZhHans()
        {
            Strings s = new Strings();
            s.Code = Lang.ZhHans;
            s.Tag = "zh-hans";
            s.WindowSection = "时间窗";
            s.OpacitySection = "不透明度";
            s.ShowUpload = "显示上传速度";
            s.Autostart = "开机自动启动";
            s.Quit = "退出浮窗";
            s.NotConfigured = "未找到 Rayburst 配置";
            s.NotRunning = "Rayburst 未运行";
            s.NoResponse = "Rayburst 无响应";
            s.ParseError = "无法解析响应";
            return s;
        }

        private static Strings ZhHant()
        {
            Strings s = new Strings();
            s.Code = Lang.ZhHant;
            s.Tag = "zh-hant";
            s.WindowSection = "時間窗";
            s.OpacitySection = "不透明度";
            s.ShowUpload = "顯示上傳速度";
            s.Autostart = "開機自動啟動";
            s.Quit = "退出浮窗";
            s.NotConfigured = "找不到 Rayburst 設定";
            s.NotRunning = "Rayburst 未執行";
            s.NoResponse = "Rayburst 無回應";
            s.ParseError = "無法解析回應";
            return s;
        }

        private static Strings En()
        {
            Strings s = new Strings();
            s.Code = Lang.En;
            s.Tag = "en";
            s.WindowSection = "Window";
            s.OpacitySection = "Opacity";
            s.ShowUpload = "Show upload speed";
            s.Autostart = "Start with Windows";
            s.Quit = "Quit widget";
            s.NotConfigured = "Rayburst config not found";
            s.NotRunning = "Rayburst not running";
            s.NoResponse = "Rayburst not responding";
            s.ParseError = "Unexpected response";
            return s;
        }
    }
    internal sealed class Palette
    {
        public bool Dark;
        public Color Accent;
        public Color OnAccent;
        public Color Bg;
        public Color PopupBg;
        public Color Border;
        public Color TextMain;
        public Color TextMid;
        public Color TextDim;
        public Color Pill;
        public Color PillHot;
        public Color Danger;
        public Color Up;
        public Color Down;
        public Color Line;

        public static Palette Fallback()
        {
            return From(Color.FromArgb(0x9E, 0x74, 0xD5), true);
        }

        public bool SameAs(Palette other)
        {
            return other != null && other.Dark == Dark && other.Accent.ToArgb() == Accent.ToArgb();
        }

        public static Palette From(Color accent, bool dark)
        {
            Palette p = new Palette();
            p.Dark = dark;
            p.Accent = accent;

            double h, s, l;
            RgbToHsl(accent, out h, out s, out l);
            double cs = Math.Min(s, dark ? 0.16 : 0.28);

            if (dark)
            {
                p.Bg = Hsl(h, Math.Min(s, 0.14), 0.085);
                p.PopupBg = Hsl(h, Math.Min(s, 0.15), 0.115);
                p.Border = Hsl(h, cs, 0.19);
                p.TextMain = Hsl(h, 0.07, 0.93);
                p.TextMid = Hsl(h, 0.07, 0.70);
                p.TextDim = Hsl(h, 0.06, 0.56);
                p.Pill = Hsl(h, cs, 0.155);
                p.PillHot = Hsl(h, cs, 0.225);
                p.OnAccent = Hsl(h, 0.30, 0.10);
                p.Line = Mix(accent, Color.White, 0.42);
                p.Up = Color.FromArgb(0x7F, 0xD6, 0x9A);
                p.Down = Color.FromArgb(0xE6, 0x8C, 0x8C);
                p.Danger = Color.FromArgb(0xE6, 0x8C, 0x8C);
            }
            else
            {
                p.Bg = Hsl(h, 0.24, 0.985);
                p.PopupBg = Hsl(h, 0.30, 0.998);
                p.Border = Hsl(h, cs * 0.6, 0.87);
                p.TextMain = Hsl(h, 0.18, 0.14);
                p.TextMid = Hsl(h, 0.10, 0.38);
                p.TextDim = Hsl(h, 0.08, 0.50);
                p.Pill = Hsl(h, 0.24, 0.93);
                p.PillHot = Hsl(h, 0.30, 0.87);
                p.OnAccent = Luma(accent) < 0.6 ? Color.White : Hsl(h, 0.40, 0.12);
                p.Line = Mix(accent, Color.Black, 0.18);
                p.Up = Color.FromArgb(0x1B, 0x7F, 0x4B);
                p.Down = Color.FromArgb(0xC0, 0x39, 0x39);
                p.Danger = Color.FromArgb(0xC0, 0x39, 0x39);
            }
            return p;
        }

        public static Color FromHex(string hex)
        {
            int v = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return Color.FromArgb(255, (v >> 16) & 0xFF, (v >> 8) & 0xFF, v & 0xFF);
        }

        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        private static double Luma(Color c)
        {
            return (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;
        }

        private static Color Hsl(double h, double s, double l)
        {
            if (s <= 0)
            {
                int g = (int)Math.Round(l * 255);
                return Color.FromArgb(Clamp(g), Clamp(g), Clamp(g));
            }
            double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
            double pp = 2 * l - q;
            return Color.FromArgb(
                Clamp((int)Math.Round(HueToRgb(pp, q, h + 1.0 / 3) * 255)),
                Clamp((int)Math.Round(HueToRgb(pp, q, h) * 255)),
                Clamp((int)Math.Round(HueToRgb(pp, q, h - 1.0 / 3) * 255)));
        }

        private static double HueToRgb(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            if (t < 1.0 / 6) return p + (q - p) * 6 * t;
            if (t < 1.0 / 2) return q;
            if (t < 2.0 / 3) return p + (q - p) * (2.0 / 3 - t) * 6;
            return p;
        }

        private static void RgbToHsl(Color c, out double h, out double s, out double l)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            l = (max + min) / 2;
            if (Math.Abs(max - min) < 1e-6)
            {
                h = 0;
                s = 0;
                return;
            }
            double d = max - min;
            s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
            if (Math.Abs(max - r) < 1e-6) h = ((g - b) / d + (g < b ? 6 : 0)) / 6;
            else if (Math.Abs(max - g) < 1e-6) h = ((b - r) / d + 2) / 6;
            else h = ((r - g) / d + 4) / 6;
        }

        private static int Clamp(int v)
        {
            return v < 0 ? 0 : (v > 255 ? 255 : v);
        }
    }

    internal sealed class FloatWindow : Form
    {
        private const int W = 300;
        private const int H = 122;
        private const int PadX = 13;
        private const int Radius = 13;

        private readonly Settings _settings;
        private readonly List<Sample> _samples = new List<Sample>();
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer();
        private const string AutostartName = "RayburstSpeedFloat";

        private string _secret = "";
        private int _port = 0;
        private bool _configFound = false;
        private bool _online = true;
        private string _status = "";
        private volatile bool _pending = false;
        private int _failCount = 0;

        private double _scaleCeil = 0;
        private bool _dragging;
        private Point _dragFrom;
        private SettingsPopup _popup;
        private readonly System.Windows.Forms.Timer _pulseTimer = new System.Windows.Forms.Timer();
        private int _pulseTicks = 0;
        private bool _pulseOn = false;

        private Palette _palette = Palette.Fallback();
        private Strings _strings = Strings.For(CultureInfo.CurrentUICulture.Name);
        private int _statusCode = 0;
        private Color _accent = Color.FromArgb(0x9E, 0x74, 0xD5);
        private Color _bg = Color.FromArgb(0x17, 0x15, 0x1C);
        private Color _border = Color.FromArgb(0x31, 0x2B, 0x3D);
        private Color _textMain = Color.FromArgb(0xEC, 0xE9, 0xF2);
        private Color _textDim = Color.FromArgb(0x8E, 0x88, 0xA0);
        private DateTime _cfgStamp = DateTime.MinValue;
        private bool _cfgChecked = false;
        private DateTime _lastSampleUtc = DateTime.MinValue;
        private bool _wasIdle = true;
        private int _intervalMs = ActiveIntervalMs;

        private const int ActiveIntervalMs = 1000;
        private const int IdleIntervalMs = 4000;

        private readonly Font _fontSpeed = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Bold);
        private readonly Font _fontSmall = new Font("Microsoft YaHei UI", 8.75f);
        private readonly Font _fontTiny = new Font("Microsoft YaHei UI", 8f);
        private readonly Font _fontArrow = new Font("Segoe UI Symbol", 11f, FontStyle.Bold);

        public FloatWindow()
        {
            _settings = Settings.Load();

            Text = Program.WindowTitle;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = _bg;
            DoubleBuffered = true;
            ClientSize = new Size(W, H);
            MinimumSize = new Size(W, H);
            MaximumSize = new Size(W, H);
            Opacity = Math.Max(0.5, Math.Min(1.0, _settings.OpacityPercent / 100.0));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            RefreshConfig(true);
            ApplyRegion();
            RestorePosition();
            HookMouse();

            _timer.Interval = 1000;
            _timer.Tick += delegate { PollAsync(); };
            _pulseTimer.Tick += OnPulseTick;
            _timer.Start();
            PollAsync();
        }

        public Color Accent { get { return _accent; } }
        public Palette Palette { get { return _palette; } }
        public Strings L10n { get { return _strings; } }
        public bool ShowUploadValue { get { return _settings.ShowUpload; } }
        public int WindowMinutesValue { get { return _settings.WindowMinutes; } }
        public int OpacityValue { get { return _settings.OpacityPercent; } }

        public void SetWindowMinutes(int minutes)
        {
            _settings.WindowMinutes = minutes;
            _settings.Save();
            Trim();
            Invalidate();
        }

        public void SetShowUpload(bool value)
        {
            _settings.ShowUpload = value;
            _settings.Save();
            Invalidate();
        }

        public void SetOpacityPercent(int percent)
        {
            _settings.OpacityPercent = percent;
            _settings.Save();
            Opacity = percent / 100.0;
        }

        public bool AutostartValue { get { return IsAutostartEnabled(); } }
        public void SetAutostartValue(bool on) { SetAutostart(on); }

        private void ShowPopup()
        {
            if (_popup != null && !_popup.IsDisposed) _popup.Close();
            _popup = new SettingsPopup(this);

            Rectangle wa = Screen.FromControl(this).WorkingArea;
            int x = Location.X + Width - _popup.Width;
            int y = Location.Y - _popup.Height - 8;
            if (y < wa.Top + 4) y = Location.Y + Height + 8;
            if (x + _popup.Width > wa.Right - 4) x = wa.Right - 4 - _popup.Width;
            if (x < wa.Left + 4) x = wa.Left + 4;

            _popup.Location = new Point(x, y);
            _popup.Show();
            _popup.Activate();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyRegion();
        }

        private void ApplyRegion()
        {
            try
            {
                using (GraphicsPath p = RoundedPath(new Rectangle(0, 0, Width, Height), Radius))
                {
                    Region old = Region;
                    Region = new Region(p);
                    if (old != null) old.Dispose();
                }
            }
            catch { }
        }

        private void RestorePosition()
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            int x = _settings.X, y = _settings.Y;
            bool valid = x != int.MinValue && y != int.MinValue
                && x > vs.Left - W + 40 && y > vs.Top - H + 40
                && x < vs.Right - 40 && y < vs.Bottom - 40;
            if (!valid)
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                x = wa.Right - W - 24;
                y = wa.Bottom - H - 24;
            }
            Location = new Point(x, y);
        }

        private void HookMouse()
        {
            MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                _dragging = true;
                _dragFrom = e.Location;
            };
            MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (!_dragging) return;
                Location = new Point(Location.X + e.X - _dragFrom.X, Location.Y + e.Y - _dragFrom.Y);
            };
            MouseUp += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right)
                {
                    ShowPopup();
                    return;
                }
                if (!_dragging) return;
                _dragging = false;
                _settings.X = Location.X;
                _settings.Y = Location.Y;
                _settings.Save();
            };
        }

        private static string RunKeyPath()
        {
            return @"Software\Microsoft\Windows\CurrentVersion\Run";
        }

        private bool IsAutostartEnabled()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKeyPath()))
                {
                    if (k == null) return false;
                    return k.GetValue(AutostartName) != null;
                }
            }
            catch { return false; }
        }

        private void SetAutostart(bool on)
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKeyPath(), true))
                {
                    if (k == null) return;
                    if (on) k.SetValue(AutostartName, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(AutostartName, false);
                }
            }
            catch { }
        }

        private static string RayburstConfigPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"dev.aninsomniacy.rayburst\config.json");
        }

        private static bool SystemPrefersDark()
        {
            try
            {
                object v = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1);
                return Convert.ToInt32(v, CultureInfo.InvariantCulture) == 0;
            }
            catch { return true; }
        }

        private static readonly Dictionary<string, string> SchemeSeeds = new Dictionary<string, string>
        {
            { "rayburst", "9E74D5" },
            { "amber", "E0A422" },
            { "space", "4A6CF7" },
            { "mint", "10B981" },
            { "rose", "F43F5E" },
            { "coral", "F97316" },
            { "glacier", "06B6D4" },
            { "evergreen", "15803D" },
            { "graphite", "737373" },
            { "sakura", "EC4899" },
        };

        // Runs on the polling thread; UI updates are marshalled back to ApplyPalette.
        private void RefreshConfig(bool force)
        {
            try
            {
                string cfg = RayburstConfigPath();
                if (!File.Exists(cfg)) { _configFound = false; return; }

                DateTime stamp = File.GetLastWriteTimeUtc(cfg);
                if (!force && _cfgChecked && stamp == _cfgStamp) return;
                _cfgStamp = stamp;
                _cfgChecked = true;

                string json = File.ReadAllText(cfg);

                Match m = Regex.Match(json, "\"rpcListenPort\"\\s*:\\s*(\\d+)");
                if (m.Success) _port = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);

                m = Regex.Match(json, "\"rpcSecret\"\\s*:\\s*\"([^\"]*)\"");
                if (m.Success) _secret = m.Groups[1].Value;

                _configFound = _port > 0;

                string scheme = "rayburst";
                m = Regex.Match(json, "\"colorScheme\"\\s*:\\s*\"([^\"]*)\"");
                if (m.Success) scheme = m.Groups[1].Value;

                string custom = "9E74D5";
                m = Regex.Match(json, "\"customColorScheme\"\\s*:\\s*\"#([0-9A-Fa-f]{6})\"");
                if (m.Success) custom = m.Groups[1].Value;

                string seed = custom;
                string preset;
                if (scheme != "custom" && SchemeSeeds.TryGetValue(scheme, out preset)) seed = preset;

                string theme = "auto";
                m = Regex.Match(json, "\"theme\"\\s*:\\s*\"([^\"]*)\"");
                if (m.Success) theme = m.Groups[1].Value;

                string locale = "";
                m = Regex.Match(json, "\"locale\"\\s*:\\s*\"([^\"]*)\"");
                if (m.Success) locale = m.Groups[1].Value;

                bool dark = theme == "dark" || (theme == "auto" && SystemPrefersDark());
                Palette next = Palette.From(Palette.FromHex(seed), dark);
                Strings strings = Strings.For(LocaleOrDefault(locale));
                if (next.SameAs(_palette) && strings.Tag == _strings.Tag) return;

                bool applied = false;
                try
                {
                    BeginInvoke((MethodInvoker)delegate { ApplyAppearance(next, strings); });
                    applied = true;
                }
                catch { }
                if (!applied) _cfgChecked = false;
            }
            catch { }
        }

        private static string LocaleOrDefault(string locale)
        {
            if (string.IsNullOrEmpty(locale) || locale == "auto") return CultureInfo.CurrentUICulture.Name;
            return locale;
        }

        private string Reason(int code)
        {
            Strings s = _strings;
            if (code == 1) return s.NotConfigured;
            if (code == 2) return s.ParseError;
            if (code == 3) return s.NotRunning;
            if (code == 4) return s.NoResponse;
            return "";
        }

        private void ApplyAppearance(Palette p, Strings s)
        {
            _palette = p;
            _strings = s;
            _accent = p.Accent;
            _bg = p.Bg;
            _border = p.Border;
            _textMain = p.TextMain;
            _textDim = p.TextDim;
            if (BackColor != _bg) BackColor = _bg;
            _status = Reason(_statusCode);
            Invalidate();
            if (_popup != null && !_popup.IsDisposed) _popup.Invalidate();
        }

        private void PollAsync()
        {
            if (_pending) return;
            _pending = true;
            ThreadPool.QueueUserWorkItem(delegate { Fetch(); });
        }

        private void Fetch()
        {
            Sample smp = null;
            int code = 0;

            try
            {
                RefreshConfig(false);
                if (!_configFound)
                {
                    code = 1;
                }
                else
                {
                    string body = "{\"jsonrpc\":\"2.0\",\"id\":\"sf\",\"method\":\"aria2.getGlobalStat\",\"params\":[\"token:"
                        + _secret + "\"]}";
                    byte[] payload = Encoding.UTF8.GetBytes(body);

                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + _port + "/jsonrpc");
                    req.Method = "POST";
                    req.ContentType = "application/json";
                    req.Timeout = 2500;
                    req.ReadWriteTimeout = 2500;
                    req.KeepAlive = true;
                    req.Proxy = null;
                    req.ContentLength = payload.Length;
                    using (Stream s = req.GetRequestStream()) { s.Write(payload, 0, payload.Length); }
                    string resp;
                    using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                    using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                        resp = sr.ReadToEnd();

                    smp = ParseStat(resp);
                    if (smp == null) code = 2;
                }
            }
            catch (WebException we)
            {
                code = we.Status == WebExceptionStatus.ConnectFailure ? 3 : 4;
            }
            catch
            {
                code = 4;
            }
            finally
            {
                _pending = false;
            }

            try
            {
                BeginInvoke((MethodInvoker)delegate { ApplyFetch(smp, code); });
            }
            catch { }
        }

        private void ApplyFetch(Sample smp, int code)
        {
            if (IsDisposed) return;

            if (smp != null)
            {
                _failCount = 0;
                _online = true;
                _status = "";

                bool idle = smp.Active == 0 && smp.Down <= 0 && smp.Up <= 0;
                DateTime now = DateTime.UtcNow;

                if (_wasIdle && _lastSampleUtc != DateTime.MinValue)
                {
                    // Slowed polling leaves gaps: backfill them so the time axis stays honest.
                    int gap = (int)Math.Round((now - _lastSampleUtc).TotalSeconds);
                    if (gap > 30) gap = 30;
                    for (int i = 1; i < gap; i++) Push(new Sample());
                }

                _lastSampleUtc = now;
                _wasIdle = idle;
                Push(smp);
                SetPollInterval(idle ? IdleIntervalMs : ActiveIntervalMs);
            }
            else
            {
                _wasIdle = false;
                _failCount++;
                if (_failCount >= 3)
                {
                    _online = false;
                    _statusCode = code;
                    _status = Reason(code);
                }
                SetPollInterval(_failCount >= 3 ? IdleIntervalMs : ActiveIntervalMs);
            }
            Invalidate();
        }

        private void SetPollInterval(int ms)
        {
            if (_intervalMs == ms) return;
            _intervalMs = ms;
            _timer.Interval = ms;
        }
        private static Sample ParseStat(string json)
        {
            Match d = Regex.Match(json, "\"downloadSpeed\"\\s*:\\s*\"(\\d+)\"");
            if (!d.Success) return null;
            Sample s = new Sample();
            s.Down = double.Parse(d.Groups[1].Value, CultureInfo.InvariantCulture);
            Match u = Regex.Match(json, "\"uploadSpeed\"\\s*:\\s*\"(\\d+)\"");
            s.Up = u.Success ? double.Parse(u.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
            Match a = Regex.Match(json, "\"numActive\"\\s*:\\s*\"(\\d+)\"");
            s.Active = a.Success ? int.Parse(a.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
            return s;
        }

        private int Capacity()
        {
            return Math.Max(60, _settings.WindowMinutes * 60);
        }

        private void Push(Sample s)
        {
            _samples.Add(s);
            Trim();
        }

        private void Trim()
        {
            int cap = Capacity();
            if (_samples.Count > cap) _samples.RemoveRange(0, _samples.Count - cap);
        }

        protected override void WndProc(ref Message m)
        {
            if (Program.AttentionMessage != 0 && m.Msg == (int)Program.AttentionMessage)
            {
                StartPulse();
                return;
            }
            base.WndProc(ref m);
        }

        private void StartPulse()
        {
            _pulseTicks = 6;
            _pulseOn = true;
            _pulseTimer.Interval = 110;
            _pulseTimer.Start();
            Invalidate();
        }

        private void OnPulseTick(object sender, EventArgs e)
        {
            _pulseTicks--;
            _pulseOn = !_pulseOn;
            if (_pulseTicks <= 0)
            {
                _pulseTimer.Stop();
                _pulseOn = false;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(_bg);

            Rectangle chart = new Rectangle(PadX, 37, W - PadX * 2, 64);
            DrawChart(g, chart);
            DrawHeader(g);
            DrawFooter(g);

            Color borderColor = _pulseOn ? Palette.Mix(_accent, _textMain, 0.2) : _border;
            using (Pen border = new Pen(borderColor, _pulseOn ? 2f : 1f))
            using (GraphicsPath p = RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
                g.DrawPath(border, p);
        }

        private void DrawHeader(Graphics g)
        {
            Sample last = _samples.Count > 0 ? _samples[_samples.Count - 1] : null;
            double speed = last == null ? 0 : last.Down;

            string text = _online ? Fmt(speed) : "—";
            SizeF sz = g.MeasureString(text, _fontSpeed);
            using (SolidBrush b = new SolidBrush(_online ? _textMain : _textDim))
                g.DrawString(text, _fontSpeed, b, PadX - 1, 7);

            string arrow; Color arrowColor;
            Trend(out arrow, out arrowColor);
            if (_online && _samples.Count > 8)
            {
                using (SolidBrush b = new SolidBrush(arrowColor))
                    g.DrawString(arrow, _fontArrow, b, PadX - 1 + sz.Width + 3, 10);
            }

            if (_settings.ShowUpload && last != null)
            {
                string up = "↑ " + Fmt(last.Up);
                SizeF usz = g.MeasureString(up, _fontSmall);
                using (SolidBrush b = new SolidBrush(_textDim))
                    g.DrawString(up, _fontSmall, b, W - PadX - usz.Width, 14);
            }
        }

        private void DrawFooter(Graphics g)
        {
            string left;
            if (_samples.Count == 0)
            {
                left = "";
            }
            else if (!_online)
            {
                left = _status;
            }
            else
            {
                int n = _samples.Count;
                double sum = 0, peak = 0;
                for (int i = 0; i < n; i++)
                {
                    sum += _samples[i].Down;
                    if (_samples[i].Down > peak) peak = _samples[i].Down;
                }
                double avg = n == 0 ? 0 : sum / n;
                string span;
                if (n < 60) span = _strings.SpanSeconds(n);
                else
                {
                    int mins = (int)Math.Round(n / 60.0);
                    if (mins > _settings.WindowMinutes) mins = _settings.WindowMinutes;
                    span = _strings.SpanMinutes(mins);
                }
                left = _strings.Avg(Fmt(avg)) + "   " + _strings.Peak(Fmt(peak)) + "   " + span;
            }

            using (SolidBrush b = new SolidBrush(_textDim))
                g.DrawString(left, _fontTiny, b, PadX - 1, H - 20);

            Sample last = _samples.Count > 0 ? _samples[_samples.Count - 1] : null;
            if (_online && last != null && last.Active > 0)
            {
                string right = _strings.Task(last.Active);
                SizeF sz = g.MeasureString(right, _fontTiny);
                using (SolidBrush b = new SolidBrush(_textDim))
                    g.DrawString(right, _fontTiny, b, W - PadX - sz.Width, H - 20);
            }
        }

        private void Trend(out string arrow, out Color color)
        {
            arrow = "→";
            color = _textDim;
            int n = _samples.Count;
            if (n < 15) return;

            double now = 0, before = 0;
            for (int i = n - 5; i < n; i++) now += _samples[i].Down;
            for (int i = n - 15; i < n - 5; i++) before += _samples[i].Down;
            now /= 5; before /= 10;

            if (before < 4096 && now < 4096) return;
            if (before < 4096) { arrow = "▲"; color = Color.FromArgb(0x7F, 0xD6, 0x9A); return; }

            double delta = (now - before) / before;
            if (delta > 0.08) { arrow = "▲"; color = Color.FromArgb(0x7F, 0xD6, 0x9A); }
            else if (delta < -0.08) { arrow = "▼"; color = Color.FromArgb(0xE6, 0x8C, 0x8C); }
            else { arrow = "→"; color = _textDim; }
        }

        private void DrawChart(Graphics g, Rectangle r)
        {
            int cap = Capacity();
            int avail = Math.Min(_samples.Count, cap);

            using (Pen basePen = new Pen(Color.FromArgb(46, _border.R, _border.G, _border.B), 1f))
                g.DrawLine(basePen, r.Left, r.Bottom, r.Right, r.Bottom);

            if (avail < 2)
            {
                if (!_online)
                {
                    using (SolidBrush b = new SolidBrush(_textDim))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString(_status, _fontTiny, b, r, sf);
                    }
                }
                return;
            }

            int plotW = r.Width;
            int xLeft = r.Left;

            double[] col = new double[plotW];
            double peak = 0;
            for (int k = 0; k < plotW; k++)
            {
                double a = (double)k / plotW * avail;
                double b = (double)(k + 1) / plotW * avail;
                int ia = (int)Math.Floor(a);
                int ib = (int)Math.Ceiling(b);
                if (ib <= ia) ib = ia + 1;
                if (ib > avail) ib = avail;
                if (ia >= avail) ia = avail - 1;
                double sum = 0;
                int cnt = 0;
                for (int i = ia; i < ib; i++) { sum += _samples[i].Down; cnt++; }
                double v = cnt > 0 ? sum / cnt : 0;
                col[k] = v;
                if (v > peak) peak = v;
            }

            double target = NiceCeil(peak * 1.18);
            if (target < 65536) target = 65536;
            _scaleCeil = Math.Max(target, _scaleCeil * 0.985);
            double scale = _scaleCeil;

            PointF[] pts = new PointF[plotW];
            for (int k = 0; k < plotW; k++)
            {
                float x = xLeft + k;
                float y = r.Bottom - (float)(Math.Min(col[k], scale) / scale * (r.Height - 1));
                if (y < r.Top) y = r.Top;
                pts[k] = new PointF(x, y);
            }

            using (Pen grid = new Pen(Color.FromArgb(26, _textMain), 1f))
            {
                for (int i = 1; i <= 2; i++)
                {
                    float y = r.Bottom - r.Height * i / 3f;
                    g.DrawLine(grid, r.Left, y, r.Right, y);
                }
            }

            using (GraphicsPath area = new GraphicsPath())
            {
                area.AddCurve(pts, 0.35f);
                area.AddLine(pts[plotW - 1].X, r.Bottom, pts[0].X, r.Bottom);
                area.CloseFigure();
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(r.Left, r.Top - 2, Math.Max(r.Width, 1), r.Height + 4),
                    Color.FromArgb(96, _accent),
                    Color.FromArgb(6, _accent),
                    LinearGradientMode.Vertical))
                {
                    g.FillPath(lg, area);
                }
            }

            double mean = 0;
            for (int k = 0; k < plotW; k++) mean += col[k];
            mean /= plotW;
            if (mean > 1024)
            {
                float ay = r.Bottom - (float)(Math.Min(mean, scale) / scale * (r.Height - 1));
                using (Pen ap = new Pen(Color.FromArgb(58, _textMain), 1f))
                {
                    ap.DashStyle = DashStyle.Dot;
                    g.DrawLine(ap, r.Left, ay, r.Right, ay);
                }
            }

            using (GraphicsPath line = new GraphicsPath())
            {
                line.AddCurve(pts, 0.35f);
                Color lineColor = Lighten(_accent, 0.42f);
                using (Pen p = new Pen(lineColor, 1.7f))
                {
                    p.LineJoin = LineJoin.Round;
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawPath(p, line);
                }
                PointF head = pts[plotW - 1];
                using (SolidBrush b = new SolidBrush(lineColor))
                    g.FillEllipse(b, head.X - 2.2f, head.Y - 2.2f, 4.4f, 4.4f);
            }
        }

        private static double NiceCeil(double v)
        {
            if (v <= 0) return 0;
            double exp = Math.Pow(10, Math.Floor(Math.Log10(v)));
            double f = v / exp;
            double nice;
            if (f <= 1) nice = 1;
            else if (f <= 2) nice = 2;
            else if (f <= 5) nice = 5;
            else nice = 10;
            return nice * exp;
        }

        internal static Color Lighten(Color c, float t)
        {
            return Color.FromArgb(
                c.A,
                (int)(c.R + (255 - c.R) * t),
                (int)(c.G + (255 - c.G) * t),
                (int)(c.B + (255 - c.B) * t));
        }

        private static string Fmt(double bps)
        {
            if (bps < 1024) return bps.ToString("0", CultureInfo.InvariantCulture) + " B/s";
            if (bps < 1024 * 1024) return (bps / 1024).ToString("0.0", CultureInfo.InvariantCulture) + " KB/s";
            if (bps < 1024.0 * 1024 * 1024) return (bps / 1024 / 1024).ToString("0.00", CultureInfo.InvariantCulture) + " MB/s";
            return (bps / 1024 / 1024 / 1024).ToString("0.00", CultureInfo.InvariantCulture) + " GB/s";
        }

        internal static GraphicsPath RoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _pulseTimer.Dispose();
                _fontSpeed.Dispose();
                _fontSmall.Dispose();
                _fontTiny.Dispose();
                _fontArrow.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class SettingsPopup : Form
    {
        private const int PW = 218;
        private const int PH = 226;
        private const int Pad = 13;
        private const int Inner = PW - Pad * 2;

        private const int KindWindow = 0;
        private const int KindOpacity = 1;
        private const int KindUpload = 2;
        private const int KindAutostart = 3;
        private const int KindQuit = 4;

        private sealed class Hotspot
        {
            public Rectangle Rect;
            public int Kind;
            public int Value;
        }

        private readonly FloatWindow _owner;
        private readonly List<Hotspot> _spots = new List<Hotspot>();
        private int _hot = -1;

        private Color _bg = Color.FromArgb(0x1D, 0x1A, 0x25);
        private Color _border = Color.FromArgb(0x37, 0x31, 0x45);
        private Color _pill = Color.FromArgb(0x26, 0x22, 0x31);
        private Color _pillHot = Color.FromArgb(0x33, 0x2D, 0x46);
        private Color _textMain = Color.FromArgb(0xEC, 0xE9, 0xF2);
        private Color _textMid = Color.FromArgb(0xAE, 0xA8, 0xC0);
        private Color _textDim = Color.FromArgb(0x7C, 0x76, 0x8E);
        private Color _danger = Color.FromArgb(0xE6, 0x8C, 0x8C);
        private Color _onAccent = Color.FromArgb(0x17, 0x14, 0x1D);
        private Color _knobOff = Color.FromArgb(0x8C, 0x86, 0x9E);
        private Color _knobOn = Color.FromArgb(0xF4, 0xF1, 0xFA);

        private readonly Font _fontSection = new Font("Microsoft YaHei UI", 8.25f);
        private readonly Font _fontPill = new Font("Microsoft YaHei UI", 8.5f);
        private readonly Font _fontPillSel = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold);
        private readonly Font _fontRow = new Font("Microsoft YaHei UI", 8.75f);

        public SettingsPopup(FloatWindow owner)
        {
            _owner = owner;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = _bg;
            ClientSize = new Size(PW, PH);
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BuildLayout();
        }

        private void BuildLayout()
        {
            int[] winMins = new int[] { 1, 5, 10, 30 };
            int gap = 6;
            int pw = (Inner - gap * (winMins.Length - 1)) / winMins.Length;
            for (int i = 0; i < winMins.Length; i++)
            {
                Hotspot h = new Hotspot();
                h.Kind = KindWindow;
                h.Value = winMins[i];
                h.Rect = new Rectangle(Pad + i * (pw + gap), 30, pw, 26);
                _spots.Add(h);
            }

            int[] opacities = new int[] { 70, 80, 90, 96, 100 };
            gap = 5;
            pw = (Inner - gap * (opacities.Length - 1)) / opacities.Length;
            for (int i = 0; i < opacities.Length; i++)
            {
                Hotspot h = new Hotspot();
                h.Kind = KindOpacity;
                h.Value = opacities[i];
                h.Rect = new Rectangle(Pad + i * (pw + gap), 84, pw, 26);
                _spots.Add(h);
            }

            Hotspot up = new Hotspot();
            up.Kind = KindUpload;
            up.Rect = new Rectangle(Pad, 120, Inner, 22);
            _spots.Add(up);

            Hotspot auto = new Hotspot();
            auto.Kind = KindAutostart;
            auto.Rect = new Rectangle(Pad, 148, Inner, 22);
            _spots.Add(auto);

            Hotspot quit = new Hotspot();
            quit.Kind = KindQuit;
            quit.Rect = new Rectangle(Pad, 188, Inner, 26);
            _spots.Add(quit);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                using (GraphicsPath p = FloatWindow.RoundedPath(new Rectangle(0, 0, Width, Height), 12))
                {
                    Region old = Region;
                    Region = new Region(p);
                    if (old != null) old.Dispose();
                }
            }
            catch { }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Close();
            base.OnKeyDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = -1;
            for (int i = 0; i < _spots.Count; i++)
                if (_spots[i].Rect.Contains(e.Location)) { idx = i; break; }
            if (idx != _hot) { _hot = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hot != -1) { _hot = -1; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _spots.Count; i++)
            {
                if (!_spots[i].Rect.Contains(e.Location)) continue;
                Hotspot h = _spots[i];
                if (h.Kind == KindWindow) _owner.SetWindowMinutes(h.Value);
                else if (h.Kind == KindOpacity) _owner.SetOpacityPercent(h.Value);
                else if (h.Kind == KindUpload) _owner.SetShowUpload(!_owner.ShowUploadValue);
                else if (h.Kind == KindAutostart) _owner.SetAutostartValue(!_owner.AutostartValue);
                else if (h.Kind == KindQuit) { Close(); _owner.Close(); return; }
                Invalidate();
                return;
            }
        }

        private void SyncPalette()
        {
            Palette p = _owner.Palette;
            _bg = p.PopupBg;
            _border = p.Border;
            _pill = p.Pill;
            _pillHot = p.PillHot;
            _textMain = p.TextMain;
            _textMid = p.TextMid;
            _textDim = p.TextDim;
            _danger = p.Danger;
            _onAccent = p.OnAccent;
            _knobOn = p.Dark ? Color.FromArgb(0xF4, 0xF1, 0xFA) : Color.White;
            _knobOff = Palette.Mix(p.Pill, p.TextMid, 0.55);
            if (BackColor != _bg) BackColor = _bg;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            SyncPalette();
            g.Clear(_bg);

            using (Pen border = new Pen(_border, 1f))
            using (GraphicsPath p = FloatWindow.RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), 12))
                g.DrawPath(border, p);

            DrawText(g, _owner.L10n.WindowSection, _fontSection, _textDim, new Rectangle(Pad, 12, Inner, 14), false);
            DrawText(g, _owner.L10n.OpacitySection, _fontSection, _textDim, new Rectangle(Pad, 66, Inner, 14), false);

            for (int i = 0; i < _spots.Count; i++)
            {
                Hotspot h = _spots[i];
                bool hot = i == _hot;
                if (h.Kind == KindWindow)
                {
                    bool sel = _owner.WindowMinutesValue == h.Value;
                    DrawPill(g, h.Rect, _owner.L10n.Minute(h.Value), sel, hot);
                }
                else if (h.Kind == KindOpacity)
                {
                    bool sel = _owner.OpacityValue == h.Value;
                    DrawPill(g, h.Rect, h.Value.ToString(CultureInfo.InvariantCulture), sel, hot);
                }
                else if (h.Kind == KindUpload)
                {
                    DrawText(g, _owner.L10n.ShowUpload, _fontRow, hot ? _textMain : _textMid,
                        new Rectangle(h.Rect.Left, h.Rect.Top, h.Rect.Width - 46, h.Rect.Height), false);
                    DrawToggle(g, new Rectangle(PW - Pad - 34, h.Rect.Top + 2, 34, 18), _owner.ShowUploadValue, hot);
                }
                else if (h.Kind == KindAutostart)
                {
                    DrawText(g, _owner.L10n.Autostart, _fontRow, hot ? _textMain : _textMid,
                        new Rectangle(h.Rect.Left, h.Rect.Top, h.Rect.Width - 46, h.Rect.Height), false);
                    DrawToggle(g, new Rectangle(PW - Pad - 34, h.Rect.Top + 2, 34, 18), _owner.AutostartValue, hot);
                }
                else if (h.Kind == KindQuit)
                {
                    if (hot)
                    {
                        using (GraphicsPath qp = FloatWindow.RoundedPath(h.Rect, 9))
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(26, _danger)))
                            g.FillPath(b, qp);
                    }
                    DrawText(g, _owner.L10n.Quit, _fontRow, hot ? _danger : _textMid, h.Rect, false);
                }
            }

            using (Pen sep = new Pen(Color.FromArgb(80, _border), 1f))
                g.DrawLine(sep, Pad, 180, PW - Pad, 180);
        }

        private void DrawPill(Graphics g, Rectangle r, string text, bool selected, bool hot)
        {
            using (GraphicsPath path = FloatWindow.RoundedPath(r, 9))
            {
                if (selected)
                {
                    using (SolidBrush b = new SolidBrush(_owner.Accent)) g.FillPath(b, path);
                    DrawText(g, text, _fontPillSel, _onAccent, r, true);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(hot ? _pillHot : _pill)) g.FillPath(b, path);
                    DrawText(g, text, _fontPill, hot ? _textMain : _textMid, r, true);
                }
            }
        }

        private void DrawToggle(Graphics g, Rectangle track, bool on, bool hot)
        {
            using (GraphicsPath path = FloatWindow.RoundedPath(track, track.Height / 2))
            using (SolidBrush b = new SolidBrush(on ? _owner.Accent : (hot ? _pillHot : _pill)))
                g.FillPath(b, path);

            int d = track.Height - 4;
            int kx = on ? track.Right - d - 2 : track.Left + 2;
            using (SolidBrush kb = new SolidBrush(on ? _knobOn : _knobOff))
                g.FillEllipse(kb, kx, track.Top + 2, d, d);
        }

        private void DrawText(Graphics g, string text, Font font, Color color, Rectangle r, bool centered)
        {
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = centered ? StringAlignment.Center : StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text, font, b, r, sf);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fontSection.Dispose();
                _fontPill.Dispose();
                _fontPillSel.Dispose();
                _fontRow.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
