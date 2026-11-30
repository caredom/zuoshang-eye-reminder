using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;

namespace EyePet
{
    public sealed class TrayController : IDisposable
    {
        private const uint AddIcon = 0;
        private const uint ModifyIcon = 1;
        private const uint DeleteIcon = 2;
        private const uint SetIconVersion = 4;
        private const uint IconVersion = 4;
        private const uint TooltipFlag = 0x4 | 0x80; // NIF_TIP | NIF_SHOWTIP
        private const int IconCallback = 0x8001; // WM_APP + 1
        private const int ContextMenuMessage = 0x007B;
        private const int LeftDoubleClick = 0x0203;
        private const int RightButtonUp = 0x0205;
        private static readonly int TaskbarCreated = RegisterWindowMessage("TaskbarCreated");

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NotifyIconData
        {
            public uint Size;
            public IntPtr Window;
            public uint Id;
            public uint Flags;
            public uint CallbackMessage;
            public IntPtr Icon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string Tooltip;
            public uint State;
            public uint StateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string Info;
            public uint Version;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string InfoTitle;
            public uint InfoFlags;
            public Guid Guid;
            public IntPtr BalloonIcon;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern bool Shell_NotifyIcon(uint message, ref NotifyIconData data);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterWindowMessage(string message);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hwnd);

        private readonly HwndSource callbackWindow;
        private readonly WinForms.ContextMenuStrip menu;
        private readonly DispatcherTimer registrationRetry;
        private readonly WinForms.ToolStripMenuItem statusItem;
        private readonly WinForms.ToolStripMenuItem pauseItem;
        private readonly WinForms.ToolStripMenuItem petItem;
        private readonly WinForms.ToolStripMenuItem autoItem;
        private readonly Icon trayIcon;
        private string tooltip = AppInfo.Name;
        private bool registered;
        private bool usingSystemIcon;
        private bool version4;
        private bool disposed;

        public string RegistrationStatus
        {
            get
            {
                if (!registered)
                    return "托盘图标未注册，程序正在重试。可从任务栏打开设置。";
                return usingSystemIcon
                    ? "托盘图标：已注册，正在使用 Windows 备用图标"
                    : "托盘图标：Windows 已接受注册";
            }
        }

        public bool IsRegistered { get { return registered; } }
        public event Action RegistrationChanged;
        public event Action BreakNowRequested;
        public event Action PauseRequested;
        public event Action SettingsRequested;
        public event Action PetToggleRequested;
        public event Action AutoStartRequested;
        public event Action ExitRequested;

        public TrayController(bool autoStart, bool petVisible)
        {
            trayIcon = LoadTrayIcon();

            menu = new WinForms.ContextMenuStrip();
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

            // Keep a hidden top-level window so Explorer can broadcast TaskbarCreated.
            HwndSourceParameters windowParameters = new HwndSourceParameters(AppInfo.Name);
            windowParameters.WindowStyle = 0;
            callbackWindow = new HwndSource(windowParameters);
            callbackWindow.AddHook(OnWindowMessage);
            registrationRetry = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            registrationRetry.Tick += delegate { RegisterIcon(); };
            RegisterIcon();
        }

        private NotifyIconData CreateIconData()
        {
            return new NotifyIconData
            {
                Size = (uint)Marshal.SizeOf(typeof(NotifyIconData)),
                Window = callbackWindow.Handle,
                Id = 1,
                Tooltip = tooltip
            };
        }

        private void RegisterIcon()
        {
            if (disposed) return;

            NotifyIconData data = CreateIconData();
            data.Flags = TooltipFlag | 0x1 | 0x2; // NIF_MESSAGE | NIF_ICON
            data.CallbackMessage = IconCallback;
            data.Icon = trayIcon.Handle;
            bool previouslyRegistered = registered;
            registered = Shell_NotifyIcon(AddIcon, ref data);
            usingSystemIcon = false;
            if (!registered)
            {
                data.Icon = SystemIcons.Application.Handle;
                registered = Shell_NotifyIcon(AddIcon, ref data);
                usingSystemIcon = registered;
            }
            if (!registered)
            {
                if (!registrationRetry.IsEnabled)
                    EyePetApp.Log("Windows rejected both the custom and system tray icons. Retrying.");
                registrationRetry.Start();
            }
            else
            {
                data.Version = IconVersion;
                version4 = Shell_NotifyIcon(SetIconVersion, ref data);
                registrationRetry.Stop();
                EyePetApp.Log(usingSystemIcon
                    ? "Windows registered the system tray icon."
                    : "Windows registered the custom tray icon.");
            }

            if (registered != previouslyRegistered && RegistrationChanged != null)
                RegistrationChanged();
        }

        private IntPtr OnWindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (disposed) return IntPtr.Zero;
            if (message == TaskbarCreated)
            {
                if (registered)
                {
                    // Explorer also broadcasts this on some display changes.
                    NotifyIconData data = CreateIconData();
                    Shell_NotifyIcon(DeleteIcon, ref data);
                }
                RegisterIcon();
            }
            else if (message == IconCallback)
            {
                int mouseEvent = (int)(lParam.ToInt64() & 0xFFFF);
                if (mouseEvent == (version4 ? ContextMenuMessage : RightButtonUp))
                {
                    Point position = WinForms.Cursor.Position;
                    if (version4)
                    {
                        long packedPoint = wParam.ToInt64();
                        position = new Point(unchecked((short)packedPoint), unchecked((short)(packedPoint >> 16)));
                    }
                    SetForegroundWindow(hwnd);
                    menu.Show(position);
                    handled = true;
                }
                else if (mouseEvent == LeftDoubleClick)
                {
                    if (BreakNowRequested != null) BreakNowRequested();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private static Icon LoadTrayIcon()
        {
            try
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("EyePet.Tray.ico"))
                {
                    if (stream != null)
                    {
                        using (Icon embedded = new Icon(stream, WinForms.SystemInformation.SmallIconSize))
                        using (Icon decoded = Icon.FromHandle(embedded.Handle))
                            return (Icon)decoded.Clone();
                    }
                }
            }
            catch { }

            try
            {
                Icon extracted = Icon.ExtractAssociatedIcon(Native.ExePath);
                if (extracted != null) return extracted;
            }
            catch { }

            return (Icon)SystemIcons.Application.Clone();
        }

        public void SetStatus(string text)
        {
            statusItem.Text = text;
            string nextTooltip = AppInfo.Name + " · " + text;
            if (nextTooltip == tooltip) return;
            tooltip = nextTooltip;
            if (!registered) return;

            NotifyIconData data = CreateIconData();
            data.Flags = TooltipFlag;
            if (!Shell_NotifyIcon(ModifyIcon, ref data))
                RegisterIcon();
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
            if (disposed) return;
            disposed = true;
            registrationRetry.Stop();
            NotifyIconData data = CreateIconData();
            Shell_NotifyIcon(DeleteIcon, ref data);
            callbackWindow.Dispose();
            menu.Dispose();
            trayIcon.Dispose();
        }
    }
}
