using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

namespace EdgeBridge {
    internal sealed class GameSession {
        private DateTime? missingSince;
        public bool Active { get; private set; }
        public bool Update(bool running, DateTime now) {
            if (running) {
                missingSince = null;
                if (Active) return false;
                Active = true;
                return true;
            }
            if (Active) {
                if (!missingSince.HasValue) missingSince = now;
                if (now - missingSince.Value >= TimeSpan.FromSeconds(12)) Active = false;
            }
            return false;
        }
    }

    internal sealed class Watcher : ApplicationContext {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Entry = "EdgeBridge.SilverPalace";
        const string Owner = @"Local\EdgeBridge.Watch.1";
        internal const string Request = @"Local\EdgeBridge.StartXbox.1";
        static readonly int Session = Process.GetCurrentProcess().SessionId;
        static string Command => "\"" + Application.ExecutablePath + "\" --watch";
        readonly GameSession game = new GameSession();
        readonly Timer timer = new Timer { Interval = 1500 };
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly NotifyIcon tray = new NotifyIcon();

        internal static bool Enabled {
            get {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                    return String.Equals(key?.GetValue(Entry) as string, Command, StringComparison.OrdinalIgnoreCase);
            }
        }
        internal static void SetEnabled(bool enable) {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey)) {
                if (enable) {
                    if (key.GetValue(Entry) != null && !Enabled)
                        throw new InvalidOperationException("Turn off Silver Palace startup in your previous copy of EdgeBridge first.");
                    if (Command.Length > 259) throw new InvalidOperationException("Move EdgeBridge to a shorter folder path first.");
                    key.SetValue(Entry, Command, RegistryValueKind.String);
                    try { Launch("--watch"); }
                    catch { key.DeleteValue(Entry, false); throw; }
                } else if (Enabled) key.DeleteValue(Entry, false);
            }
        }
        internal static void Run() {
            bool first;
            using (var single = new Mutex(true, Owner, out first)) {
                if (!first || !Enabled) return;
                using (var watcher = new Watcher()) Application.Run(watcher);
            }
        }
        static void Launch(string option) {
            using (Process.Start(new ProcessStartInfo(Application.ExecutablePath, option) {
                UseShellExecute = false, WorkingDirectory = Application.StartupPath
            })) {}
        }
        static bool Running(string name) {
            bool found = false;
            foreach (var proc in Process.GetProcessesByName(name)) {
                using (proc) {
                    try { if (proc.SessionId == Session) found = true; }
                    catch (InvalidOperationException) {}
                    catch (System.ComponentModel.Win32Exception) {}
                }
            }
            return found;
        }
        internal static bool InGame() {
            return Running("SilverPalaceClient-Win64-Shipping") || Running("SilverPalaceClient");
        }
        Watcher() {
            menu.Items.Add("Open EdgeBridge", null, (s,e) => Launch(""));
            menu.Items.Add("Disable Silver Palace startup", null, (s,e) => {
                try { SetEnabled(false); ExitThread(); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "EdgeBridge"); }
            });
            menu.Items.Add("Exit watcher until next sign-in", null, (s,e) => ExitThread());
            tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
            tray.Text = "EdgeBridge • Watching for Silver Palace";
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += (s,e) => Launch("");
            tray.Visible = true;
            timer.Tick += (s,e) => Poll();
            timer.Start();
            Poll();
        }
        void Poll() {
            try {
                if (!Enabled) { ExitThread(); return; }
                if (game.Update(InGame(), DateTime.UtcNow)) Launch("--auto");
            } catch (Exception ex) {
                tray.ShowBalloonTip(5000, "EdgeBridge", ex.Message, ToolTipIcon.Warning);
            }
        }
        protected override void Dispose(bool disposing) {
            if (disposing) {
                timer.Dispose();
                tray.Visible = false;
                tray.Dispose();
                menu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
