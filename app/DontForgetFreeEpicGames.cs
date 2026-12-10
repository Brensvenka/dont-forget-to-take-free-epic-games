// Don't Forget to Take Free Epic Games
// A small tray app: checks the Epic Games Store for the weekly free game and opens its
// checkout page in your browser. You press "Place Order". Nothing else to install.
//
// Targets .NET Framework 4.x, which ships with Windows 10 and 11, so the exe has no
// dependencies. Built with the C# compiler that comes with Windows (see build.cmd).
// Written in C# 5 because that is what that compiler supports.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Don't Forget to Take Free Epic Games")]
[assembly: AssemblyProduct("Don't Forget to Take Free Epic Games")]
[assembly: AssemblyDescription("Opens the weekly free Epic Games Store game for you to claim.")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace DontForgetFreeEpicGames
{
    public class FreeOffer
    {
        public string Title;
        public string Namespace;
        public string OfferId;
        public string PageUrl;
        public string Key { get { return Namespace + "-" + OfferId; } }
    }

    // ------------------------------------------------------------------------------
    // Talks to Epic. Only public store endpoints: no account, no login, no token.
    // ------------------------------------------------------------------------------
    public static class EpicStore
    {
        // Public, unauthenticated feed the store's free-games section is built from.
        const string PromotionsUrl = "https://store-site-backend-static.ak.epicgames.com/freeGamesPromotions";
        const string UserAgent = "DontForgetFreeEpicGames/2.0 (+https://github.com/Brensvenka/dont-forget-to-take-free-epic-games)";

        static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        static string Get(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = UserAgent;
            req.Accept = "application/json";
            req.Timeout = 60000;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return reader.ReadToEnd();
        }

        static object Path(object node, params string[] keys)
        {
            foreach (var k in keys)
            {
                var d = node as IDictionary<string, object>;
                if (d == null || !d.ContainsKey(k)) return null;
                node = d[k];
            }
            return node;
        }

        static IEnumerable<object> List(object node)
        {
            var a = node as IEnumerable;
            if (a == null || node is string) yield break;
            foreach (var x in a) yield return x;
        }

        static string Str(object node, params string[] keys)
        {
            var v = Path(node, keys);
            return v == null ? null : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static List<FreeOffer> GetCurrentFreeGames()
        {
            string country = "US";
            try { country = RegionInfo.CurrentRegion.TwoLetterISORegionName; } catch { }
            string url = PromotionsUrl + "?locale=en-US&country=" + country + "&allowCountries=" + country;
            var root = Json.DeserializeObject(Get(url));
            var now = DateTime.UtcNow;
            var result = new List<FreeOffer>();

            foreach (var game in List(Path(root, "data", "Catalog", "searchStore", "elements")))
            {
                bool freeNow = false;
                foreach (var group in List(Path(game, "promotions", "promotionalOffers")))
                    foreach (var offer in List(Path(group, "promotionalOffers")))
                    {
                        DateTime start, end;
                        bool okStart = DateTime.TryParse(Str(offer, "startDate"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out start);
                        bool okEnd = DateTime.TryParse(Str(offer, "endDate"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out end);
                        if (okStart && okEnd && start <= now && now <= end && Str(offer, "discountSetting", "discountPercentage") == "0")
                            freeNow = true;
                    }
                if (!freeNow) continue;

                // The store page of the game. The listed id can be a placeholder
                // (e.g. "Mystery Game"), but the page always shows the real offer.
                string slug = null;
                foreach (var m in List(Path(game, "catalogNs", "mappings")))
                    if (Str(m, "pageType") == "productHome") { slug = Str(m, "pageSlug"); break; }
                if (string.IsNullOrEmpty(slug)) slug = Str(game, "productSlug");
                if (string.IsNullOrEmpty(slug)) slug = Str(game, "urlSlug");

                var item = new FreeOffer
                {
                    Title = Str(game, "title"),
                    Namespace = Str(game, "namespace"),
                    OfferId = Str(game, "id"),
                    PageUrl = string.IsNullOrEmpty(slug)
                        ? "https://store.epicgames.com/free-games"
                        : "https://store.epicgames.com/p/" + slug
                };
                if (!result.Any(r => r.Key == item.Key)) result.Add(item);
            }
            return result;
        }

    }

    // ------------------------------------------------------------------------------
    // Install location, startup entry, remembered games.
    // ------------------------------------------------------------------------------
    public static class Install
    {
        public const string AppName = "DontForgetFreeEpicGames";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static string Dir { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName); } }
        public static string Exe { get { return System.IO.Path.Combine(Dir, AppName + ".exe"); } }
        public static string StateFile { get { return System.IO.Path.Combine(Dir, "opened.txt"); } }
        public static string LogFile { get { return System.IO.Path.Combine(Dir, "log.txt"); } }
        public static string Current { get { return Application.ExecutablePath; } }

        public static bool IsInstalledCopy
        {
            get { return string.Equals(System.IO.Path.GetFullPath(Current), System.IO.Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase); }
        }

        // Copies the exe to %LOCALAPPDATA% and adds it to startup, so the download can be deleted.
        public static void InstallAndStart()
        {
            Directory.CreateDirectory(Dir);
            File.Copy(Current, Exe, true);
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                k.SetValue(AppName, "\"" + Exe + "\"");
            Process.Start(Exe, "--first-run");
        }

        public static void Uninstall()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (k != null) k.DeleteValue(AppName, false);
            // The running exe cannot delete itself: let cmd remove the folder after we exit.
            var psi = new ProcessStartInfo("cmd.exe",
                "/c timeout /t 2 /nobreak >nul & rmdir /s /q \"" + Dir + "\"")
            { CreateNoWindow = true, UseShellExecute = false };
            Process.Start(psi);
        }

        public static HashSet<string> LoadOpened()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(StateFile)) foreach (var l in File.ReadAllLines(StateFile)) if (l.Trim() != "") set.Add(l.Trim());
            return set;
        }

        public static void SaveOpened(IEnumerable<string> keys)
        {
            Directory.CreateDirectory(Dir);
            File.AppendAllLines(StateFile, keys);
        }

        public static void Log(string line)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + Environment.NewLine);
                var fi = new FileInfo(LogFile);
                if (fi.Length > 200 * 1024) // keep the log small
                {
                    var lines = File.ReadAllLines(LogFile);
                    File.WriteAllLines(LogFile, lines.Skip(lines.Length / 2));
                }
            }
            catch { }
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
        readonly ToolStripMenuItem statusItem = new ToolStripMenuItem("Starting...") { Enabled = false };
        readonly ToolStripMenuItem pauseItem = new ToolStripMenuItem("Pause");
        readonly SynchronizationContext ui;

        DateTime lastCheck = DateTime.MinValue;
        DateTime retryAt = DateTime.MaxValue;
        DateTime startupCheckAt;
        bool paused, checking;
        List<string> lastUrls = new List<string>();

        public TrayApp(bool firstRun)
        {
            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

            tray.Icon = Icon.ExtractAssociatedIcon(Install.Current);
            tray.Text = "Don't Forget to Take Free Epic Games";
            var menu = new ContextMenuStrip();
            menu.Items.Add(new ToolStripMenuItem("Don't Forget to Take Free Epic Games") { Enabled = false });
            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Check now", null, delegate { StartCheck(true); });
            menu.Items.Add("Open free games page", null, delegate { Open("https://store.epicgames.com/free-games"); });
            menu.Items.Add(pauseItem);
            pauseItem.Click += delegate { TogglePause(); };
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit (starts again at next sign-in)", null, delegate { ExitApp(); });
            menu.Items.Add("Uninstall", null, delegate { AskUninstall(); });
            tray.ContextMenuStrip = menu;
            tray.BalloonTipClicked += delegate { OpenLast(); };
            tray.DoubleClick += delegate { OpenLast(); };
            tray.Visible = true;

            // Give the network a moment after sign-in, then check once. That check also
            // covers every slot missed while the PC was off.
            lastCheck = DateTime.Now;
            startupCheckAt = DateTime.Now.AddSeconds(firstRun ? 3 : 60);
            timer.Interval = 20000;
            timer.Tick += delegate { Tick(); };
            timer.Start();

            if (firstRun)
                tray.ShowBalloonTip(8000, "Installed",
                    "I'm in the tray and start with Windows. When a free game appears, its checkout page opens. Right-click me for options.",
                    ToolTipIcon.Info);
            SetStatus("Waiting for first check");
        }

        void Tick()
        {
            if (paused || checking) return;
            var now = DateTime.Now;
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

        void StartCheck(bool manual)
        {
            if (checking) return;
            checking = true;
            SetStatus("Checking...");
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<FreeOffer> games = null;
                Exception error = null;
                try { games = EpicStore.GetCurrentFreeGames(); }
                catch (Exception ex) { error = ex; }
                ui.Post(delegate { FinishCheck(games, error, manual); }, null);
            });
        }

        void FinishCheck(List<FreeOffer> games, Exception error, bool manual)
        {
            checking = false;
            if (error != null)
            {
                // Epic is often overloaded right at release: try again in 5 minutes.
                retryAt = DateTime.Now.AddMinutes(5);
                lastCheck = DateTime.Now;
                Install.Log("check failed: " + error.Message);
                SetStatus("Epic did not answer, retrying at " + retryAt.ToString("HH:mm"));
                if (manual) tray.ShowBalloonTip(5000, "Epic did not answer", "I'll try again in 5 minutes.", ToolTipIcon.Warning);
                return;
            }
            lastCheck = DateTime.Now;
            var opened = Install.LoadOpened();
            var fresh = games.Where(g => !opened.Contains(g.Key)).ToList();
            Install.Log("check ok: free now = [" + string.Join(", ", games.Select(g => g.Title)) + "], new = " + fresh.Count);

            if (fresh.Count > 0)
            {
                lastUrls = fresh.Select(g => g.PageUrl).Distinct().ToList();
                foreach (var u in lastUrls) Open(u);
                Install.SaveOpened(fresh.Select(g => g.Key));
                string names = string.Join(", ", fresh.Select(g => g.Title));
                tray.ShowBalloonTip(15000, "Free game ready", names + "\nIn your browser: press \"Get\", then \"Place Order\".", ToolTipIcon.Info);
                SetStatus("Opened: " + names);
            }
            else
            {
                string names = games.Count == 0 ? "none" : string.Join(", ", games.Select(g => g.Title));
                SetStatus("Checked " + lastCheck.ToString("HH:mm") + " - free now: " + names);
                if (manual)
                    tray.ShowBalloonTip(5000, "Nothing new",
                        games.Count == 0 ? "No free game right now." : "Already opened: " + names + ". Double-click the icon to open it again.",
                        ToolTipIcon.Info);
                if (lastUrls.Count == 0) lastUrls = games.Select(g => g.PageUrl).Distinct().ToList();
            }
        }

        void TogglePause()
        {
            paused = !paused;
            pauseItem.Text = paused ? "Resume" : "Pause";
            SetStatus(paused ? "Paused" : "Resumed");
        }

        void SetStatus(string s)
        {
            statusItem.Text = s.Length > 60 ? s.Substring(0, 57) + "..." : s;
            string tip = "Free Epic Games - " + s;
            tray.Text = tip.Length > 63 ? tip.Substring(0, 60) + "..." : tip; // NotifyIcon limit
        }

        void OpenLast()
        {
            if (lastUrls.Count == 0) Open("https://store.epicgames.com/free-games");
            else foreach (var u in lastUrls) Open(u);
        }

        static void Open(string url)
        {
            try { Process.Start(url); } catch (Exception ex) { Install.Log("open failed: " + ex.Message); }
        }

        void AskUninstall()
        {
            var r = MessageBox.Show(
                "Remove Don't Forget to Take Free Epic Games from this computer?\n\nIt stops, removes itself from startup and deletes its files.",
                "Uninstall", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
            Install.Uninstall();
            MessageBox.Show("Removed. You can also delete the file you downloaded.", "Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        [STAThread]
        static int Main(string[] args)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            // Console test mode: prints what would be opened, changes nothing.
            if (args.Contains("--dry-run"))
            {
                var games = EpicStore.GetCurrentFreeGames();
                foreach (var g in games) Console.WriteLine(g.Title + "  " + g.Key + "  " + g.PageUrl);
                return 0;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Double-clicked from Downloads: install (or update) a copy in %LOCALAPPDATA%,
            // start it, and quit this one.
            if (!Install.IsInstalledCopy)
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName(Install.AppName))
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
                if (!created) return 0; // already running in the tray
                Application.Run(new TrayApp(args.Contains("--first-run")));
            }
            return 0;
        }
    }
}
