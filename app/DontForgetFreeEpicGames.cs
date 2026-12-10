// Don't Forget to Take Free Epic Games
// A small tray app: checks the Epic Games Store for the weekly free game, shows it in a
// small card and opens its store page (in the Epic launcher or the browser). You claim it.
//
// Targets .NET Framework 4.x, which ships with Windows 10 and 11, so the exe has no
// dependencies. Built with the C# compiler that comes with Windows (see build.cmd).
// Written in C# 5 because that is what that compiler supports.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Don't Forget to Take Free Epic Games")]
[assembly: AssemblyProduct("Don't Forget to Take Free Epic Games")]
[assembly: AssemblyDescription("Shows the weekly free Epic Games Store game and opens it for you to claim.")]
[assembly: AssemblyVersion("2.2.1.0")]
[assembly: AssemblyFileVersion("2.2.1.0")]

namespace DontForgetFreeEpicGames
{
    // ------------------------------------------------------------------------------
    // Turkish if Windows is in Turkish, English otherwise.
    // ------------------------------------------------------------------------------
    static class L
    {
        // Windows "Country or region" (Settings > Time & language > Region), e.g. "TR".
        // Many people run English Windows with Turkey as their location.
        public static string Country
        {
            get
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\International\Geo"))
                    {
                        var v = k == null ? null : k.GetValue("Name") as string;
                        if (!string.IsNullOrEmpty(v) && v.Length == 2) return v.ToUpperInvariant();
                    }
                }
                catch { }
                try { return RegionInfo.CurrentRegion.TwoLetterISORegionName; } catch { return "US"; }
            }
        }

        // "tr" / "en" from the menu, otherwise Turkish if Windows is Turkish or the location is Turkey.
        public static bool Tr = Store.Setting("lang", "") == "tr" || (Store.Setting("lang", "") == ""
            && (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" || Country == "TR"));
        public static string T(string en, string tr) { return Tr ? tr : en; }
        public static CultureInfo Fmt { get { return Tr ? new CultureInfo("tr-TR") : CultureInfo.CurrentCulture; } }

        public static string Remaining(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return T("ending now", "bitiyor");
            if (t.TotalHours < 1) return string.Format(T("{0} min left", "{0} dk kaldı"), (int)t.TotalMinutes);
            if (t.TotalDays < 1) return string.Format(T("{0} h left", "{0} saat kaldı"), (int)t.TotalHours);
            return string.Format(T("{0} days {1} h left", "{0} gün {1} saat kaldı"), t.Days, t.Hours);
        }
    }

    public class FreeOffer
    {
        public string Title;
        public string Namespace;
        public string OfferId;
        public string Slug;
        public string ImageUrl;
        public DateTime EndUtc;
        public string Key { get { return Namespace + "-" + OfferId; } }
        public string WebUrl { get { return string.IsNullOrEmpty(Slug) ? "https://store.epicgames.com/free-games" : "https://store.epicgames.com/p/" + Slug; } }
        public string LauncherUrl { get { return string.IsNullOrEmpty(Slug) ? "com.epicgames.launcher://store/free-games" : "com.epicgames.launcher://store/p/" + Slug; } }
    }

    // ------------------------------------------------------------------------------
    // HTTP + JSON helpers.
    // ------------------------------------------------------------------------------
    static class Net
    {
        public const string UserAgent = "DontForgetFreeEpicGames/2.2 (+https://github.com/Brensvenka/dont-forget-to-take-free-epic-games)";
        public static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        static HttpWebRequest Request(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = UserAgent;
            req.Timeout = 60000;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            return req;
        }

        public static string GetText(string url)
        {
            var req = Request(url);
            req.Accept = "application/json";
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return reader.ReadToEnd();
        }

        public static byte[] GetBytes(string url)
        {
            using (var resp = (HttpWebResponse)Request(url).GetResponse())
            using (var s = resp.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                s.CopyTo(ms);
                return ms.ToArray();
            }
        }

        public static object Path(object node, params string[] keys)
        {
            foreach (var k in keys)
            {
                var d = node as IDictionary<string, object>;
                if (d == null || !d.ContainsKey(k)) return null;
                node = d[k];
            }
            return node;
        }

        public static IEnumerable<object> List(object node)
        {
            var a = node as IEnumerable;
            if (a == null || node is string) yield break;
            foreach (var x in a) yield return x;
        }

        public static string Str(object node, params string[] keys)
        {
            var v = Path(node, keys);
            return v == null ? null : Convert.ToString(v, CultureInfo.InvariantCulture);
        }
    }

    // ------------------------------------------------------------------------------
    // Epic's public free games feed. No account, no login, no token.
    // ------------------------------------------------------------------------------
    public static class EpicStore
    {
        const string PromotionsUrl = "https://store-site-backend-static.ak.epicgames.com/freeGamesPromotions";

        static bool TryDate(string s, out DateTime utc)
        {
            return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out utc);
        }

        public static void GetFreeGames(out List<FreeOffer> current, out List<FreeOffer> upcoming)
        {
            string country = L.Country;
            var root = Net.Json.DeserializeObject(Net.GetText(PromotionsUrl + "?locale=en-US&country=" + country + "&allowCountries=" + country));
            var now = DateTime.UtcNow;
            current = new List<FreeOffer>();
            upcoming = new List<FreeOffer>();

            foreach (var game in Net.List(Net.Path(root, "data", "Catalog", "searchStore", "elements")))
            {
                foreach (var kind in new[] { "promotionalOffers", "upcomingPromotionalOffers" })
                {
                    DateTime endUtc = DateTime.MinValue;
                    bool match = false;
                    foreach (var group in Net.List(Net.Path(game, "promotions", kind)))
                        foreach (var offer in Net.List(Net.Path(group, "promotionalOffers")))
                        {
                            DateTime start, end;
                            if (!TryDate(Net.Str(offer, "startDate"), out start) || !TryDate(Net.Str(offer, "endDate"), out end)) continue;
                            if (Net.Str(offer, "discountSetting", "discountPercentage") != "0") continue;
                            if (kind == "promotionalOffers" && !(start <= now && now <= end)) continue;
                            if (kind == "upcomingPromotionalOffers" && start <= now) continue;
                            match = true; endUtc = kind == "promotionalOffers" ? end : start;
                        }
                    if (!match) continue;

                    // The store page. The listed id can be a placeholder ("Mystery Game"),
                    // but the page always shows the real offer.
                    string slug = null;
                    foreach (var m in Net.List(Net.Path(game, "catalogNs", "mappings")))
                        if (Net.Str(m, "pageType") == "productHome") { slug = Net.Str(m, "pageSlug"); break; }
                    if (string.IsNullOrEmpty(slug)) slug = Net.Str(game, "productSlug");
                    if (string.IsNullOrEmpty(slug)) slug = Net.Str(game, "urlSlug");

                    string image = null;
                    foreach (var type in new[] { "OfferImageWide", "DieselStoreFrontWide", "Thumbnail", "OfferImageTall" })
                    {
                        foreach (var img in Net.List(Net.Path(game, "keyImages")))
                            if (Net.Str(img, "type") == type) { image = Net.Str(img, "url"); break; }
                        if (image != null) break;
                    }

                    var item = new FreeOffer
                    {
                        Title = Net.Str(game, "title"),
                        Namespace = Net.Str(game, "namespace"),
                        OfferId = Net.Str(game, "id"),
                        Slug = slug,
                        ImageUrl = image,
                        EndUtc = endUtc
                    };
                    var list = kind == "promotionalOffers" ? current : upcoming;
                    if (!list.Any(r => r.Key == item.Key)) list.Add(item);
                }
            }
        }
    }

    // ------------------------------------------------------------------------------
    // What we opened, what the user claimed, settings.
    // ------------------------------------------------------------------------------
    public class SeenGame
    {
        public string Key, Title, Slug, ImageUrl;
        public DateTime EndUtc;
        public bool Claimed, Reminded;
    }

    public static class Store
    {
        public const string AppName = "DontForgetFreeEpicGames";
        public static string Dir { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName); } }
        static string StateFile { get { return System.IO.Path.Combine(Dir, "games.tsv"); } }
        static string LegacyFile { get { return System.IO.Path.Combine(Dir, "opened.txt"); } }
        static string SettingsFile { get { return System.IO.Path.Combine(Dir, "settings.ini"); } }
        public static string LogFile { get { return System.IO.Path.Combine(Dir, "log.txt"); } }

        public static Dictionary<string, SeenGame> Load()
        {
            var d = new Dictionary<string, SeenGame>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(StateFile))
                foreach (var line in File.ReadAllLines(StateFile))
                {
                    var p = line.Split('\t');
                    if (p.Length < 7) continue;
                    long ticks;
                    long.TryParse(p[4], out ticks);
                    d[p[0]] = new SeenGame
                    {
                        Key = p[0], Title = p[1], Slug = p[2], ImageUrl = p[3],
                        EndUtc = new DateTime(ticks, DateTimeKind.Utc), Claimed = p[5] == "1", Reminded = p[6] == "1"
                    };
                }
            // v2.0 kept only a list of opened keys: treat those as claimed.
            if (File.Exists(LegacyFile))
            {
                foreach (var k in File.ReadAllLines(LegacyFile).Select(x => x.Trim()).Where(x => x != ""))
                    if (!d.ContainsKey(k)) d[k] = new SeenGame { Key = k, Title = "", Slug = "", ImageUrl = "", Claimed = true };
                Save(d);
                try { File.Delete(LegacyFile); } catch { }
            }
            return d;
        }

        static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' '); }

        public static void Save(Dictionary<string, SeenGame> d)
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllLines(StateFile, d.Values.Select(g => string.Join("\t",
                Clean(g.Key), Clean(g.Title), Clean(g.Slug), Clean(g.ImageUrl), g.EndUtc.Ticks.ToString(CultureInfo.InvariantCulture),
                g.Claimed ? "1" : "0", g.Reminded ? "1" : "0")));
        }

        public static string Setting(string name, string fallback)
        {
            if (!File.Exists(SettingsFile)) return fallback;
            foreach (var line in File.ReadAllLines(SettingsFile))
            {
                int i = line.IndexOf('=');
                if (i > 0 && line.Substring(0, i).Trim() == name) return line.Substring(i + 1).Trim();
            }
            return fallback;
        }

        public static void SetSetting(string name, string value)
        {
            Directory.CreateDirectory(Dir);
            var lines = File.Exists(SettingsFile) ? File.ReadAllLines(SettingsFile).Where(l => !l.StartsWith(name + "=")).ToList() : new List<string>();
            lines.Add(name + "=" + value);
            File.WriteAllLines(SettingsFile, lines);
        }

        public static void Log(string line)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + Environment.NewLine);
                if (new FileInfo(LogFile).Length > 200 * 1024)
                {
                    var lines = File.ReadAllLines(LogFile);
                    File.WriteAllLines(LogFile, lines.Skip(lines.Length / 2));
                }
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------------------
    // Install location and startup entry.
    // ------------------------------------------------------------------------------
    public static class Install
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static string Exe { get { return System.IO.Path.Combine(Store.Dir, Store.AppName + ".exe"); } }
        public static string Current { get { return Application.ExecutablePath; } }

        public static bool IsInstalledCopy
        {
            get { return string.Equals(System.IO.Path.GetFullPath(Current), System.IO.Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase); }
        }

        public static void InstallAndStart()
        {
            Directory.CreateDirectory(Store.Dir);
            File.Copy(Current, Exe, true);
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                k.SetValue(Store.AppName, "\"" + Exe + "\"");
            Process.Start(Exe, "--first-run");
        }

        public static void Uninstall()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (k != null) k.DeleteValue(Store.AppName, false);
            // The running exe cannot delete itself: let cmd remove the folder after we exit.
            Process.Start(new ProcessStartInfo("cmd.exe",
                "/c timeout /t 2 /nobreak >nul & rmdir /s /q \"" + Store.Dir + "\"")
            { CreateNoWindow = true, UseShellExecute = false });
        }

        public static bool LauncherInstalled
        {
            get
            {
                using (var k = Registry.ClassesRoot.OpenSubKey(@"com.epicgames.launcher\shell\open\command"))
                    return k != null;
            }
        }
    }

    // ------------------------------------------------------------------------------
    // Self-update from GitHub releases. The download is accepted only if its SHA-256
    // matches the digest GitHub publishes for the release asset and its assembly version
    // matches the release tag.
    // ------------------------------------------------------------------------------
    public static class Updater
    {
        const string LatestApi = "https://api.github.com/repos/Brensvenka/dont-forget-to-take-free-epic-games/releases/latest";

        public static Version CurrentVersion { get { return Assembly.GetExecutingAssembly().GetName().Version; } }

        // Returns the path of a verified new exe, or null if there is nothing to update.
        public static string DownloadIfNewer()
        {
            var rel = Net.Json.DeserializeObject(Net.GetText(LatestApi));
            string tag = (Net.Str(rel, "tag_name") ?? "").TrimStart('v', 'V');
            Version latest;
            if (!Version.TryParse(tag, out latest)) return null;
            var cur = CurrentVersion;
            if (new Version(latest.Major, latest.Minor, Math.Max(latest.Build, 0)) <= new Version(cur.Major, cur.Minor, Math.Max(cur.Build, 0))) return null;

            foreach (var asset in Net.List(Net.Path(rel, "assets")))
            {
                if (Net.Str(asset, "name") != Store.AppName + ".exe") continue;
                string digest = Net.Str(asset, "digest") ?? "";
                if (!digest.StartsWith("sha256:")) throw new Exception("release has no sha256 digest");
                byte[] data = Net.GetBytes(Net.Str(asset, "browser_download_url"));
                string hash;
                using (var sha = SHA256.Create())
                    hash = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
                if (hash != digest.Substring(7).ToLowerInvariant()) throw new Exception("sha256 mismatch");

                string path = System.IO.Path.Combine(Store.Dir, "update.exe");
                File.WriteAllBytes(path, data);
                var v = AssemblyName.GetAssemblyName(path).Version;
                if (v.Major != latest.Major || v.Minor != latest.Minor || v.Build != Math.Max(latest.Build, 0))
                {
                    File.Delete(path);
                    throw new Exception("version in exe does not match the release tag");
                }
                return path;
            }
            return null;
        }

        // A running exe can be renamed but not overwritten: swap the files, start the new one.
        public static void Apply(string newExe)
        {
            string old = System.IO.Path.Combine(Store.Dir, "old.exe");
            if (File.Exists(old)) File.Delete(old);
            File.Move(Install.Exe, old);
            File.Move(newExe, Install.Exe);
            Process.Start(Install.Exe, "--updated");
        }

        public static void CleanupOld()
        {
            try
            {
                string old = System.IO.Path.Combine(Store.Dir, "old.exe");
                if (File.Exists(old)) File.Delete(old);
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------------------
    // The card: same look as the project card (dark wine, weave border, cream text).
    // Laid out in 96-DPI units and scaled to the screen, so it is sharp at 125/150/200%.
    // ------------------------------------------------------------------------------
    public class GameCard : Form
    {
        static readonly Color Bg = Color.FromArgb(40, 21, 27);
        static readonly Color Line = Color.FromArgb(88, 53, 47);
        static readonly Color Cream = Color.FromArgb(234, 208, 162);
        static readonly Color Muted = Color.FromArgb(201, 182, 155);
        static readonly Color Gold = Color.FromArgb(191, 132, 43);
        static readonly Color Wine = Color.FromArgb(166, 31, 41);

        // Layout in 96-DPI units.
        const int W = 320, Pad = 14, PadTop = 20, ImgH = 150, Gap = 10, TagH = 16, TitleH = 24, SubH = 18, BtnH = 32, PadBottom = 20;
        static int H { get { return PadTop + ImgH + Gap + TagH + TitleH + SubH + Gap + BtnH + PadBottom; } }

        readonly float k; // screen scale (1.0 = 96 DPI)
        Image cover;
        readonly string tag, title, sub, primaryText, secondaryText;
        int hover = -1; // 0 close, 1 primary, 2 secondary
        public event EventHandler Primary, Secondary;
        readonly System.Windows.Forms.Timer autoClose = new System.Windows.Forms.Timer();

        static Rectangle CloseRect { get { return new Rectangle(W - Pad - 26, PadTop + 6, 20, 20); } }
        static int BtnY { get { return H - PadBottom - BtnH; } }
        Rectangle PrimaryRect { get { return new Rectangle(Pad, BtnY, secondaryText == null ? W - 2 * Pad : (W - 2 * Pad - 8) / 2, BtnH); } }
        Rectangle SecondaryRect { get { int w = (W - 2 * Pad - 8) / 2; return new Rectangle(W - Pad - w, BtnY, w, BtnH); } }

        public GameCard(string tag, string title, string sub, string imageUrl, string primaryText, string secondaryText, int autoCloseSeconds)
        {
            this.tag = tag; this.title = title; this.sub = sub;
            this.primaryText = primaryText; this.secondaryText = secondaryText;
            using (var g = CreateGraphics()) k = g.DpiX / 96f;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Bg;
            Size = new Size(Px(W), Px(H));
            var wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - Px(12), wa.Bottom - Height - Px(12));

            MouseMove += (s, e) =>
            {
                var pt = Unscale(e.Location);
                int hv = CloseRect.Contains(pt) ? 0 : PrimaryRect.Contains(pt) ? 1 : (secondaryText != null && SecondaryRect.Contains(pt)) ? 2 : -1;
                if (hv != hover) { hover = hv; Cursor = hv >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            };
            MouseLeave += (s, e) => { hover = -1; Invalidate(); };
            MouseClick += (s, e) =>
            {
                var pt = Unscale(e.Location);
                if (CloseRect.Contains(pt)) Close();
                else if (PrimaryRect.Contains(pt)) { if (Primary != null) Primary(this, EventArgs.Empty); Close(); }
                else if (secondaryText != null && SecondaryRect.Contains(pt)) { if (Secondary != null) Secondary(this, EventArgs.Empty); Close(); }
            };

            if (autoCloseSeconds > 0)
            {
                autoClose.Interval = autoCloseSeconds * 1000;
                autoClose.Tick += (s, e) => { if (!Bounds.Contains(Cursor.Position)) Close(); };
                autoClose.Start();
            }

            if (!string.IsNullOrEmpty(imageUrl))
            {
                var ui = SynchronizationContext.Current;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    var img = LoadCover(imageUrl);
                    if (img != null && ui != null) ui.Post(delegate { if (!IsDisposed) { cover = img; Invalidate(); } }, null);
                });
            }
        }

        public static Image LoadCover(string url)
        {
            try { return Image.FromStream(new MemoryStream(Net.GetBytes(url + (url.Contains("?") ? "&" : "?") + "w=720&h=400&resize=1"))); }
            catch { return null; }
        }

        int Px(int v) { return (int)Math.Round(v * k); }
        Point Unscale(Point p) { return new Point((int)(p.X / k), (int)(p.Y / k)); }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80; /* WS_EX_TOOLWINDOW: no alt-tab */ return cp; }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            autoClose.Stop();
            if (cover != null) cover.Dispose();
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics, k, cover, hover); }

        // Saves the card as a PNG (README screenshot and tests). Fonts are given in pixels so
        // the picture does not depend on the screen it was made on.
        public void SavePng(string path, Image img, float scale)
        {
            using (var bmp = new Bitmap((int)(W * scale), (int)(H * scale)))
            {
                using (var g = Graphics.FromImage(bmp)) { g.Clear(Bg); Draw(g, scale, img, -1); }
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        void Draw(Graphics g, float scale, Image img, int hot)
        {
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            using (var border = new Pen(Line, 1f / scale)) g.DrawRectangle(border, 0, 0, W - 1f / scale, H - 1f / scale);
            Weave(g, 9);
            Weave(g, H - 9);

            var imgRect = new Rectangle(Pad, PadTop, W - 2 * Pad, ImgH);
            if (img != null)
            {
                float f = Math.Max((float)imgRect.Width / img.Width, (float)imgRect.Height / img.Height);
                var src = new RectangleF((img.Width - imgRect.Width / f) / 2, (img.Height - imgRect.Height / f) / 2, imgRect.Width / f, imgRect.Height / f);
                g.DrawImage(img, imgRect, src, GraphicsUnit.Pixel);
            }
            else using (var b = new SolidBrush(Color.FromArgb(70, Wine))) g.FillRectangle(b, imgRect);
            using (var p = new Pen(Line)) g.DrawRectangle(p, imgRect);

            var cr = CloseRect;
            using (var b = new SolidBrush(Color.FromArgb(hot == 0 ? 240 : 190, Bg))) g.FillEllipse(b, cr);
            using (var p = new Pen(Cream, 1.6f))
            {
                g.DrawLine(p, cr.X + 6.5f, cr.Y + 6.5f, cr.Right - 6.5f, cr.Bottom - 6.5f);
                g.DrawLine(p, cr.Right - 6.5f, cr.Y + 6.5f, cr.X + 6.5f, cr.Bottom - 6.5f);
            }

            var one = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center };
            int y = PadTop + ImgH + Gap;
            int tw = W - 2 * Pad;
            using (var f = new Font("Consolas", 11f, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Gold)) g.DrawString(tag.ToUpperInvariant(), f, b, new RectangleF(Pad, y, tw, TagH), one);
            y += TagH;
            using (var f = new Font("Segoe UI Semibold", 17f, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Cream)) g.DrawString(title, f, b, new RectangleF(Pad, y, tw, TitleH), one);
            y += TitleH;
            using (var f = new Font("Segoe UI", 12.5f, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Muted)) g.DrawString(sub, f, b, new RectangleF(Pad, y, tw, SubH), one);

            DrawButton(g, PrimaryRect, primaryText, true, hot == 1);
            if (secondaryText != null) DrawButton(g, SecondaryRect, secondaryText, false, hot == 2);
            g.ResetTransform();
        }

        static void Weave(Graphics g, int y)
        {
            using (var pen = new Pen(Wine, 1.4f))
            using (var dot = new SolidBrush(Color.FromArgb(190, Cream)))
            {
                g.DrawLine(pen, 8, y, W - 8, y);
                for (int x = 20; x < W - 12; x += 22)
                {
                    g.FillPolygon(dot, new[] { new PointF(x, y - 2.5f), new PointF(x + 2.5f, y), new PointF(x, y + 2.5f), new PointF(x - 2.5f, y) });
                    g.DrawPolygon(pen, new[] { new PointF(x, y - 5), new PointF(x + 5, y), new PointF(x, y + 5), new PointF(x - 5, y) });
                }
            }
        }

        static void DrawButton(Graphics g, Rectangle r, string text, bool filled, bool hot)
        {
            using (var path = new GraphicsPath())
            {
                int d = 8;
                path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                if (filled) using (var b = new SolidBrush(hot ? Color.FromArgb(214, 152, 60) : Gold)) g.FillPath(b, path);
                else if (hot) using (var b = new SolidBrush(Color.FromArgb(40, Cream))) g.FillPath(b, path);
                using (var p = new Pen(filled ? Gold : Cream, 1.2f)) g.DrawPath(p, path);
            }
            using (var f = new Font("Segoe UI Semibold", 13f, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(filled ? Bg : Cream))
                g.DrawString(text, f, b, r, new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter });
        }
    }

    // ------------------------------------------------------------------------------
    // Tray icon, schedule and menu.
    // ------------------------------------------------------------------------------
    public class TrayApp : ApplicationContext
    {
        // Local times to check. New free games appear at 19:00 (Istanbul) / 16:00 UTC;
        // 19:31 is a retry in case the store is overloaded right at release.
        static readonly TimeSpan[] Slots = {
            new TimeSpan(1, 1, 0), new TimeSpan(7, 1, 0), new TimeSpan(13, 1, 0),
            new TimeSpan(19, 1, 0), new TimeSpan(19, 31, 0)
        };

        readonly NotifyIcon tray = new NotifyIcon();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly ToolStripMenuItem statusItem = new ToolStripMenuItem("") { Enabled = false };
        readonly ToolStripMenuItem nextItem = new ToolStripMenuItem("") { Enabled = false, Visible = false };
        readonly ToolStripMenuItem pauseItem = new ToolStripMenuItem(L.T("Pause", "Duraklat"));
        readonly ToolStripMenuItem launcherItem = new ToolStripMenuItem(L.T("Open in Epic Games Launcher", "Epic Games Launcher'da aç"));
        readonly ToolStripMenuItem claimedMenu = new ToolStripMenuItem(L.T("I got it", "Aldım"));
        readonly SynchronizationContext ui;

        Dictionary<string, SeenGame> seen;
        List<FreeOffer> current = new List<FreeOffer>();
        DateTime lastCheck, retryAt = DateTime.MaxValue, startupCheckAt, nextUpdateCheck;
        bool paused, checking;

        public TrayApp(bool firstRun, bool updated)
        {
            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            seen = Store.Load();
            Updater.CleanupOld();

            tray.Icon = Icon.ExtractAssociatedIcon(Install.Current);
            tray.Text = "Don't Forget to Take Free Epic Games";
            var menu = new ContextMenuStrip();
            menu.Items.Add(new ToolStripMenuItem("Don't Forget to Take Free Epic Games  v" + Updater.CurrentVersion.ToString(3)) { Enabled = false });
            menu.Items.Add(statusItem);
            menu.Items.Add(nextItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("Show current free game", "Şu anki bedava oyunu göster"), null, delegate { ShowCurrent(); });
            menu.Items.Add(claimedMenu);
            menu.Items.Add(L.T("Check now", "Şimdi kontrol et"), null, delegate { StartCheck(true); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(launcherItem);
            launcherItem.CheckOnClick = true;
            launcherItem.Checked = UseLauncher;
            launcherItem.Enabled = Install.LauncherInstalled;
            launcherItem.CheckedChanged += delegate { Store.SetSetting("launcher", launcherItem.Checked ? "1" : "0"); };
            var langItem = new ToolStripMenuItem(L.T("Türkçe", "English"));
            langItem.Click += delegate
            {
                Store.SetSetting("lang", L.Tr ? "en" : "tr");
                // Menus are built once: restart to redraw them in the other language.
                Process.Start(Install.Exe, "--updated-lang");
                ExitApp();
            };
            menu.Items.Add(langItem);
            menu.Items.Add(pauseItem);
            pauseItem.Click += delegate { TogglePause(); };
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("Exit (starts again at next sign-in)", "Kapat (sonraki açılışta yine başlar)"), null, delegate { ExitApp(); });
            menu.Items.Add(L.T("Uninstall", "Kaldır"), null, delegate { AskUninstall(); });
            menu.Opening += delegate { RefreshClaimedMenu(); };
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowCurrent(); };
            tray.Visible = true;

            lastCheck = DateTime.Now;
            startupCheckAt = DateTime.Now.AddSeconds(firstRun || updated ? 3 : 60);
            nextUpdateCheck = DateTime.Now.AddMinutes(updated ? 60 * 24 : 2);
            timer.Interval = 20000;
            timer.Tick += delegate { Tick(); };
            timer.Start();

            if (firstRun)
                Card(L.T("Installed", "Kuruldu"), L.T("I'm in the tray", "Tepsideyim"),
                     L.T("I start with Windows and show you every free game. Right-click my gift icon for options.",
                         "Windows'la açılırım, her bedava oyunu sana gösteririm. Seçenekler için hediye simgeme sağ tıkla."),
                     null, L.T("OK", "Tamam"), null, 20, null, null);
            if (updated)
                tray.ShowBalloonTip(5000, "Don't Forget to Take Free Epic Games",
                    string.Format(L.T("Updated to v{0}.", "v{0} sürümüne güncellendi."), Updater.CurrentVersion.ToString(3)), ToolTipIcon.Info);
            SetStatus(L.T("Waiting for first check", "İlk kontrol bekleniyor"));
        }

        bool UseLauncher { get { return Install.LauncherInstalled && Store.Setting("launcher", "1") == "1"; } }

        void Tick()
        {
            var now = DateTime.Now;
            if (now >= nextUpdateCheck) { nextUpdateCheck = now.AddHours(24); StartUpdateCheck(); }
            if (paused || checking) return;
            RemindIfEnding();
            if (now >= startupCheckAt) { startupCheckAt = DateTime.MaxValue; StartCheck(false); return; }
            if (now >= retryAt) { retryAt = DateTime.MaxValue; StartCheck(false); return; }
            // Run if a slot passed since the last check (also covers sleep / PC turned on later).
            foreach (var slot in Slots)
            {
                var t = now.Date + slot;
                if (t > now) t = t.AddDays(-1);
                if (t > lastCheck) { StartCheck(false); return; }
            }
        }

        // ---- checking ---------------------------------------------------------------
        void StartCheck(bool manual)
        {
            if (checking) return;
            checking = true;
            SetStatus(L.T("Checking...", "Kontrol ediliyor..."));
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<FreeOffer> cur = null, next = null;
                Exception error = null;
                try { EpicStore.GetFreeGames(out cur, out next); }
                catch (Exception ex) { error = ex; }
                ui.Post(delegate { FinishCheck(cur, next, error, manual); }, null);
            });
        }

        void FinishCheck(List<FreeOffer> cur, List<FreeOffer> next, Exception error, bool manual)
        {
            checking = false;
            lastCheck = DateTime.Now;
            if (error != null)
            {
                // Epic is often overloaded right at release: try again in 5 minutes.
                retryAt = DateTime.Now.AddMinutes(5);
                Store.Log("check failed: " + error.Message);
                SetStatus(string.Format(L.T("Epic did not answer, retrying at {0}", "Epic cevap vermedi, {0}'de tekrar"), retryAt.ToString("HH:mm")));
                return;
            }
            current = cur;
            Store.Log("check ok: free now = [" + string.Join(", ", cur.Select(g => g.Title)) + "], next = [" + string.Join(", ", next.Select(g => g.Title)) + "]");

            nextItem.Visible = next.Count > 0;
            if (next.Count > 0)
                nextItem.Text = Trim(string.Format(L.T("Next: {0} ({1})", "Sıradaki: {0} ({1})"),
                    string.Join(", ", next.Select(g => g.Title)), next[0].EndUtc.ToLocalTime().ToString("ddd HH:mm", L.Fmt)), 70);

            var fresh = cur.Where(g => !seen.ContainsKey(g.Key)).ToList();
            foreach (var g in fresh)
                seen[g.Key] = new SeenGame { Key = g.Key, Title = g.Title, Slug = g.Slug, ImageUrl = g.ImageUrl, EndUtc = g.EndUtc };
            foreach (var g in cur) // keep titles, images and end dates fresh
            {
                SeenGame s;
                if (seen.TryGetValue(g.Key, out s)) { s.Title = g.Title; s.Slug = g.Slug; s.ImageUrl = g.ImageUrl; s.EndUtc = g.EndUtc; }
            }
            Store.Save(seen);

            foreach (var g in fresh)
            {
                OpenGame(g.Slug);
                ShowGameCard(seen[g.Key], L.T("Free game", "Bedava oyun"));
            }

            if (fresh.Count > 0) SetStatus(L.T("New: ", "Yeni: ") + string.Join(", ", fresh.Select(g => g.Title)));
            else SetStatus(string.Format(L.T("Checked {0}", "{0} kontrol edildi"), lastCheck.ToString("HH:mm"))
                + (cur.Count > 0 ? " - " + string.Join(", ", cur.Select(g => g.Title)) : ""));

            if (manual && fresh.Count == 0) ShowCurrent();
        }

        // ---- reminders --------------------------------------------------------------
        void RemindIfEnding()
        {
            var now = DateTime.UtcNow;
            bool changed = false;
            foreach (var g in seen.Values.Where(x => !x.Claimed && !x.Reminded && x.EndUtc > now && x.EndUtc - now <= TimeSpan.FromHours(24)).ToList())
            {
                g.Reminded = true; changed = true;
                ShowGameCard(g, L.T("Ends soon - did you take it?", "Bitiyor - aldın mı?"));
            }
            if (changed) Store.Save(seen);
        }

        // ---- UI ---------------------------------------------------------------------
        void ShowGameCard(SeenGame g, string tag)
        {
            string sub = g.EndUtc > DateTime.UtcNow
                ? string.Format(L.T("Free until {0} · {1}", "{0}'e kadar bedava · {1}"), g.EndUtc.ToLocalTime().ToString("ddd HH:mm", L.Fmt), L.Remaining(g.EndUtc - DateTime.UtcNow))
                : L.T("Free now", "Şu an bedava");
            if (g.Claimed) sub = L.T("You already took this one", "Bunu zaten aldın");
            Card(tag, g.Title, sub, g.ImageUrl,
                L.T("Get it", "Hemen al"), g.Claimed ? null : L.T("I got it", "Aldım"), 0,
                delegate { OpenGame(g.Slug); },
                delegate { MarkClaimed(g.Key); });
        }

        void Card(string tag, string title, string sub, string image, string primary, string secondary, int autoClose, Action onPrimary, Action onSecondary)
        {
            var c = new GameCard(tag, title, sub, image, primary, secondary, autoClose);
            if (onPrimary != null) c.Primary += delegate { onPrimary(); };
            if (onSecondary != null) c.Secondary += delegate { onSecondary(); };
            c.Show();
        }

        void ShowCurrent()
        {
            if (current.Count == 0)
            {
                if (lastCheck == DateTime.MinValue || checking) { StartCheck(true); return; }
                tray.ShowBalloonTip(4000, "Don't Forget to Take Free Epic Games", L.T("No free game right now.", "Şu an bedava oyun yok."), ToolTipIcon.Info);
                return;
            }
            foreach (var g in current)
            {
                SeenGame s;
                if (!seen.TryGetValue(g.Key, out s)) s = new SeenGame { Key = g.Key, Title = g.Title, Slug = g.Slug, ImageUrl = g.ImageUrl, EndUtc = g.EndUtc };
                ShowGameCard(s, L.T("Free now", "Şu an bedava"));
            }
        }

        void RefreshClaimedMenu()
        {
            claimedMenu.DropDownItems.Clear();
            var open = seen.Values.Where(g => !g.Claimed && g.EndUtc > DateTime.UtcNow).ToList();
            claimedMenu.Visible = open.Count > 0;
            foreach (var g in open)
            {
                var key = g.Key;
                claimedMenu.DropDownItems.Add(g.Title, null, delegate { MarkClaimed(key); });
            }
        }

        void MarkClaimed(string key)
        {
            SeenGame g;
            if (seen.TryGetValue(key, out g)) { g.Claimed = true; Store.Save(seen); Store.Log("claimed: " + g.Title); }
        }

        void OpenGame(string slug)
        {
            string web = string.IsNullOrEmpty(slug) ? "https://store.epicgames.com/free-games" : "https://store.epicgames.com/p/" + slug;
            string launcher = string.IsNullOrEmpty(slug) ? "com.epicgames.launcher://store/free-games" : "com.epicgames.launcher://store/p/" + slug;
            if (UseLauncher)
            {
                try { Process.Start(launcher); return; }
                catch (Exception ex) { Store.Log("launcher open failed: " + ex.Message); }
            }
            try { Process.Start(web); } catch (Exception ex) { Store.Log("open failed: " + ex.Message); }
        }

        // ---- updates ----------------------------------------------------------------
        void StartUpdateCheck()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                string path = null;
                try { path = Updater.DownloadIfNewer(); }
                catch (Exception ex) { Store.Log("update check failed: " + ex.Message); }
                if (path != null) ui.Post(delegate { ApplyUpdate(path); }, null);
            });
        }

        void ApplyUpdate(string path)
        {
            if (checking) { nextUpdateCheck = DateTime.Now.AddMinutes(5); return; }
            try
            {
                Store.Log("updating from v" + Updater.CurrentVersion.ToString(3));
                Updater.Apply(path);
                ExitApp();
            }
            catch (Exception ex) { Store.Log("update failed: " + ex.Message); }
        }

        // ---- misc -------------------------------------------------------------------
        void TogglePause()
        {
            paused = !paused;
            pauseItem.Text = paused ? L.T("Resume", "Devam et") : L.T("Pause", "Duraklat");
            SetStatus(paused ? L.T("Paused", "Duraklatıldı") : L.T("Resumed", "Devam ediyor"));
        }

        static string Trim(string s, int n) { return s.Length > n ? s.Substring(0, n - 3) + "..." : s; }

        void SetStatus(string s)
        {
            statusItem.Text = Trim(s, 70);
            tray.Text = Trim("Free Epic Games - " + s, 63); // NotifyIcon limit
        }

        void AskUninstall()
        {
            var r = MessageBox.Show(
                L.T("Remove Don't Forget to Take Free Epic Games from this computer?\n\nIt stops, removes itself from startup and deletes its files.",
                    "Don't Forget to Take Free Epic Games bu bilgisayardan kaldırılsın mı?\n\nDurur, açılıştan çıkar ve dosyalarını siler."),
                L.T("Uninstall", "Kaldır"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
            Install.Uninstall();
            MessageBox.Show(L.T("Removed. You can also delete the file you downloaded.", "Kaldırıldı. İndirdiğin dosyayı da silebilirsin."),
                L.T("Uninstall", "Kaldır"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            ExitApp();
        }

        void ExitApp()
        {
            timer.Stop();
            tray.Visible = false;
            tray.Dispose();
            ExitThread();
        }
    }

    static class Program
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            // Draw at the real screen resolution instead of letting Windows blow up a blurry bitmap.
            try { if (Environment.OSVersion.Version.Major >= 6) SetProcessDPIAware(); } catch { }
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            if (args.Contains("--en")) L.Tr = false;
            if (args.Contains("--tr")) L.Tr = true;

            // Console test modes: print, change nothing.
            if (args.Contains("--dry-run"))
            {
                List<FreeOffer> cur, next;
                EpicStore.GetFreeGames(out cur, out next);
                foreach (var g in cur) Console.WriteLine("NOW   " + g.Title + "  ends " + g.EndUtc.ToString("u") + "  " + g.WebUrl + "  img=" + (g.ImageUrl != null));
                foreach (var g in next) Console.WriteLine("NEXT  " + g.Title + "  starts " + g.EndUtc.ToString("u"));
                Console.WriteLine("launcher installed: " + Install.LauncherInstalled + ", country: " + L.Country + ", turkish: " + L.Tr);
                return 0;
            }
            if (args.Contains("--check-update"))
            {
                Console.WriteLine("current v" + Updater.CurrentVersion);
                Console.WriteLine("verified update: " + (Updater.DownloadIfNewer() ?? "none"));
                return 0;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Contains("--preview-card") || args.Contains("--render-card"))
            {
                List<FreeOffer> cur, next;
                EpicStore.GetFreeGames(out cur, out next);
                var g = cur.First();
                var c = new GameCard(L.T("Free game", "Bedava oyun"), g.Title,
                    string.Format(L.T("Free until {0} · {1}", "{0}'e kadar bedava · {1}"), g.EndUtc.ToLocalTime().ToString("ddd HH:mm", L.Fmt), L.Remaining(g.EndUtc - DateTime.UtcNow)),
                    g.ImageUrl, L.T("Get it", "Hemen al"), L.T("I got it", "Aldım"), 0);
                if (args.Contains("--render-card"))
                {
                    int i = Array.IndexOf(args, "--render-card");
                    string outPath = i + 1 < args.Length ? args[i + 1] : "card.png";
                    c.SavePng(outPath, GameCard.LoadCover(g.ImageUrl), 2f);
                    Console.WriteLine("saved " + outPath);
                    return 0;
                }
                c.FormClosed += delegate { Application.Exit(); };
                Application.Run(c);
                return 0;
            }

            // Double-clicked from Downloads: install (or update) a copy in %LOCALAPPDATA%,
            // start it, and quit this one.
            if (!Install.IsInstalledCopy)
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName(Store.AppName))
                    {
                        if (p.Id == Process.GetCurrentProcess().Id) continue;
                        try { p.Kill(); p.WaitForExit(5000); } catch { }
                    }
                    Install.InstallAndStart();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not install: " + ex.Message, "Don't Forget to Take Free Epic Games",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
                return 0;
            }

            bool created;
            using (var mutex = new Mutex(true, @"Local\DontForgetFreeEpicGames", out created))
            {
                // After a self-update the old instance may still be closing: wait for it.
                if (!created && !((args.Contains("--updated") || args.Contains("--updated-lang")) && mutex.WaitOne(15000))) return 0;
                Application.Run(new TrayApp(args.Contains("--first-run"), args.Contains("--updated")));
            }
            return 0;
        }
    }
}
