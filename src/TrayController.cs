using System;
using System.Drawing;
using WinForms = System.Windows.Forms;

namespace EyePet
{
    public sealed class TrayController : IDisposable
    {
        private readonly WinForms.NotifyIcon icon;
        private readonly WinForms.ToolStripMenuItem statusItem;
        private readonly WinForms.ToolStripMenuItem pauseItem;
        private readonly WinForms.ToolStripMenuItem petItem;
        private readonly WinForms.ToolStripMenuItem autoItem;
        private Icon trayIcon;

        public event Action BreakNowRequested;
        public event Action PauseRequested;
        public event Action SettingsRequested;
        public event Action PetToggleRequested;
        public event Action AutoStartRequested;
        public event Action ExitRequested;

        public TrayController(bool autoStart, bool petVisible)
        {
            trayIcon = Icon.ExtractAssociatedIcon(Native.ExePath) ?? (Icon)SystemIcons.Application.Clone();

            icon = new WinForms.NotifyIcon();
            icon.Icon = trayIcon;
            icon.Text = AppInfo.Name;
            icon.Visible = true;
            icon.DoubleClick += delegate { if (BreakNowRequested != null) BreakNowRequested(); };

            WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();
            menu.ShowImageMargin = false;

            statusItem = new WinForms.ToolStripMenuItem("下次休息 --:--");
            statusItem.Enabled = false;
            menu.Items.Add(statusItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());

            WinForms.ToolStripMenuItem brk = new WinForms.ToolStripMenuItem("现在休息一下");
            brk.Click += delegate { if (BreakNowRequested != null) BreakNowRequested(); };
            menu.Items.Add(brk);

            pauseItem = new WinForms.ToolStripMenuItem("暂停计时");
            pauseItem.Click += delegate { if (PauseRequested != null) PauseRequested(); };
            menu.Items.Add(pauseItem);

            petItem = new WinForms.ToolStripMenuItem(petVisible ? "隐藏桌宠" : "显示桌宠");
            petItem.Click += delegate { if (PetToggleRequested != null) PetToggleRequested(); };
            menu.Items.Add(petItem);

            autoItem = new WinForms.ToolStripMenuItem("开机自动启动");
            autoItem.CheckOnClick = false;
            autoItem.Checked = autoStart;
            autoItem.Click += delegate { if (AutoStartRequested != null) AutoStartRequested(); };
            menu.Items.Add(autoItem);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            WinForms.ToolStripMenuItem settings = new WinForms.ToolStripMenuItem("设置…");
            settings.Click += delegate { if (SettingsRequested != null) SettingsRequested(); };
            menu.Items.Add(settings);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            WinForms.ToolStripMenuItem exit = new WinForms.ToolStripMenuItem("退出" + AppInfo.Name);
            exit.Click += delegate { if (ExitRequested != null) ExitRequested(); };
            menu.Items.Add(exit);

            icon.ContextMenuStrip = menu;
        }

        public void SetStatus(string text)
        {
            statusItem.Text = text;
            string t = AppInfo.Name + " · " + text;
            if (t.Length > 62) t = t.Substring(0, 62);
            try { icon.Text = t; }
            catch { }
        }

        public void SetPaused(bool paused)
        {
            pauseItem.Text = paused ? "继续计时" : "暂停计时";
        }

        public void SetPetVisible(bool visible)
        {
            petItem.Text = visible ? "隐藏桌宠" : "显示桌宠";
        }

        public void SetAutoStart(bool on)
        {
            autoItem.Checked = on;
        }

        public void Dispose()
        {
            try
            {
                icon.Visible = false;
                icon.Dispose();
            }
            catch { }
            if (trayIcon != null)
            {
                try { trayIcon.Dispose(); }
                catch { }
                trayIcon = null;
            }
        }
    }
}
