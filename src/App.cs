using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace EyePet
{
    public sealed class EyePetApp : Application
    {
        private readonly string[] startupArgs;
        private AppConfig cfg;
        private TimerEngine engine;
        private PetWindow pet;
        private BreakOverlay overlay;
        private TrayController tray;
        private Window taskbarEntry;
        private bool exiting;

        public EyePetApp(string[] args)
        {
            startupArgs = args ?? new string[0];
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            DispatcherUnhandledException += OnDispatcherError;

            string renderDir = FindRenderArg();
            if (renderDir != null)
            {
                try { DevRender.Run(renderDir); }
                catch (Exception ex) { Log(ex.ToString()); throw; }
                Shutdown();
                return;
            }

            cfg = AppConfig.Load();
            if (cfg.AutoStart) Native.SetAutoStart(true);
            if (cfg.NeedsAutoStartMigration) cfg.Save();

            overlay = new BreakOverlay(cfg);
            pet = new PetWindow(cfg);
            engine = new TimerEngine(cfg);
            tray = new TrayController(cfg.AutoStart, !cfg.PetHidden);

            overlay.SkipRequested += delegate { engine.SkipRest(); };

            pet.BreakNowRequested += delegate { engine.BreakNow(); };
            pet.PauseRequested += TogglePause;
            pet.SettingsRequested += OpenSettings;
            pet.HideRequested += TogglePet;
            pet.ExitRequested += ExitApp;

            tray.BreakNowRequested += delegate { engine.BreakNow(); };
            tray.PauseRequested += TogglePause;
            tray.SettingsRequested += OpenSettings;
            tray.PetToggleRequested += TogglePet;
            tray.AutoStartRequested += delegate
            {
                cfg.AutoStart = !cfg.AutoStart;
                Native.SetAutoStart(cfg.AutoStart);
                cfg.Save();
                tray.SetAutoStart(cfg.AutoStart);
            };
            tray.ExitRequested += ExitApp;
            tray.RegistrationChanged += UpdateTaskbarEntry;

            engine.Tick += OnTick;
            engine.BreakStarted += OnBreakStart;
            engine.BreakEnded += OnBreakEnd;

            if (!cfg.PetHidden) pet.Show();
            UpdateTaskbarEntry();
            engine.Start();
            OnTick();

            if (!File.Exists(AppConfig.FilePath))
            {
                cfg.Save();
                pet.Say("你来晚了，赶紧开始罢！", 9);
            }

            Log("started v1.0");

            string testPath = FindArgValue("--selftest");
            if (testPath != null) BeginSelfTest(testPath);
        }

        private void OnTick()
        {
            if (engine == null) return;

            if (engine.Phase == Phase.Resting)
            {
                overlay.Update(engine.Remaining, engine.Progress);
                tray.SetStatus("休息中 · " + engine.Remaining + " 秒");
                pet.TickStatus("事已至此，我无话可说……休息罢！");
            }
            else if (engine.Phase == Phase.Paused)
            {
                tray.SetStatus("计时已暂停");
                pet.TickStatus("我的一切计划都已成功，而你是我唯一无法也不愿以计策突破的一环。");
            }
            else
            {
                string left = Mmss(engine.Remaining);
                tray.SetStatus("下次休息 " + left);
                pet.TickStatus("距离休息还有 " + left);
                if (engine.Remaining == 60)
                {
                    pet.Say("还有 1 分钟，我将重塑武林，再造影境！", 5);
                }
            }
        }

        private void OnBreakStart()
        {
            overlay.Show(cfg.RestSeconds);
            overlay.Update(engine.Remaining, engine.Progress);
            pet.SetResting(true);
            pet.HopOnce();
            pet.Say("时间到，我并不是要来说服你的。", 6);
            tray.SetPaused(false);
            if (cfg.Sound) System.Media.SystemSounds.Exclamation.Play();
        }

        private void OnBreakEnd()
        {
            overlay.Hide();
            pet.SetResting(false);
            pet.Say("只有这样才能真正拯救这个影境，使它免于被吞噬。", 4);
            if (cfg.Sound) System.Media.SystemSounds.Asterisk.Play();
        }

        private void TogglePause()
        {
            engine.TogglePause();
            bool paused = engine.Phase == Phase.Paused;
            pet.SetPaused(paused);
            tray.SetPaused(paused);
            if (paused) pet.Say("你没必要心存遗憾，休息吧。", 3);
            else pet.Say("我有个小问题——你当时为何要选择毒心之术？", 3);
            OnTick();
        }

        private void TogglePet()
        {
            if (pet.IsVisible)
            {
                pet.Hide();
                cfg.PetHidden = true;
                tray.SetPetVisible(false);
            }
            else
            {
                pet.Show();
                cfg.PetHidden = false;
                tray.SetPetVisible(true);
            }
            cfg.Save();
        }

        private void OpenSettings()
        {
            SettingsWindow w = new SettingsWindow(cfg, tray.RegistrationStatus);
            w.ShowDialog();
            if (!w.Saved) return;

            Native.SetAutoStart(cfg.AutoStart);
            tray.SetAutoStart(cfg.AutoStart);
            pet.ApplyScale(cfg.PetScale);
            pet.SetPaused(false);
            tray.SetPaused(false);
            engine.RestartCycle();
            cfg.Save();
            OnTick();
        }

        private void UpdateTaskbarEntry()
        {
            if (exiting) return;
            if (tray.IsRegistered)
            {
                if (taskbarEntry != null)
                {
                    Window entry = taskbarEntry;
                    taskbarEntry = null;
                    entry.Close();
                }
                return;
            }

            if (taskbarEntry != null) return;

            System.Windows.Controls.Button settings = Ui.Btn("打开设置", true);
            settings.HorizontalAlignment = HorizontalAlignment.Center;
            settings.VerticalAlignment = VerticalAlignment.Center;
            settings.Click += delegate { OpenSettings(); };

            Window fallback = new Window
            {
                Title = AppInfo.Name,
                Content = settings,
                FontFamily = Ui.Font,
                Width = 300,
                Height = 140,
                ResizeMode = ResizeMode.CanMinimize,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ShowActivated = false,
                WindowState = WindowState.Minimized
            };
            fallback.Closed += delegate
            {
                if (taskbarEntry != fallback) return;
                taskbarEntry = null;
                ExitApp();
            };
            taskbarEntry = fallback;
            fallback.Show();
        }

        private void ExitApp()
        {
            if (exiting) return;
            exiting = true;

            try { engine.Stop(); } catch { }
            try { overlay.Hide(); } catch { }
            cfg.Save();
            try { tray.Dispose(); } catch { }
            Shutdown();
        }

        private void OnDispatcherError(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Log(e.Exception.ToString());
            e.Handled = true;
        }

        private void BeginSelfTest(string path)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            DispatcherTimer first = new DispatcherTimer();
            first.Interval = TimeSpan.FromSeconds(1.5);
            first.Tick += delegate
            {
                first.Stop();
                sb.AppendLine("pet.mode=" + pet.Mode);
                sb.AppendLine("pet.visible=" + pet.IsVisible);
                sb.AppendLine("pet.size=" + pet.Width + "x" + pet.Height);
                sb.AppendLine("pet.pos=" + (int)pet.Left + "," + (int)pet.Top);
                sb.AppendLine("phase=" + engine.Phase);
                sb.AppendLine("work.remaining=" + engine.Remaining + "/" + engine.Total);

                engine.BreakNow();
                sb.AppendLine("break.phase=" + engine.Phase);
                sb.AppendLine("break.overlay.open=" + overlay.IsOpen);
                sb.AppendLine("break.remaining=" + engine.Remaining + "/" + engine.Total);

                DispatcherTimer second = new DispatcherTimer();
                second.Interval = TimeSpan.FromSeconds(1.3);
                second.Tick += delegate
                {
                    second.Stop();
                    sb.AppendLine("after1s.overlay.open=" + overlay.IsOpen);
                    sb.AppendLine("after1s.remaining=" + engine.Remaining);
                    engine.SkipRest();
                    sb.AppendLine("afterSkip.phase=" + engine.Phase);
                    sb.AppendLine("afterSkip.overlay.open=" + overlay.IsOpen);
                    sb.AppendLine("afterSkip.remaining=" + engine.Remaining);

                    SettingsWindow sw = new SettingsWindow(cfg);
                    sw.Show();
                    DispatcherTimer third = new DispatcherTimer();
                    third.Interval = TimeSpan.FromMilliseconds(900);
                    third.Tick += delegate
                    {
                        third.Stop();
                        sb.AppendLine("settings.shown=" + sw.IsVisible);
                        try { sw.Close(); } catch { }

                        sb.AppendLine("petmenu.open=" + pet.OpenMenuForTest());
                        DispatcherTimer fourth = new DispatcherTimer();
                        fourth.Interval = TimeSpan.FromMilliseconds(700);
                        fourth.Tick += delegate
                        {
                            fourth.Stop();
                            sb.AppendLine("petmenu.stillOpen=" + pet.IsMenuOpen);
                            pet.CloseMenuForTest();
                            try { File.WriteAllText(path, sb.ToString()); } catch { }
                            ExitApp();
                        };
                        fourth.Start();
                    };
                    third.Start();
                };
                second.Start();
            };
            first.Start();
        }

        private string FindArgValue(string name)
        {
            for (int i = 0; i < startupArgs.Length; i++)
            {
                if (startupArgs[i] == name)
                {
                    if (i + 1 < startupArgs.Length && !startupArgs[i + 1].StartsWith("--"))
                        return startupArgs[i + 1];
                    return "1";
                }
            }
            return null;
        }

        private string FindRenderArg()
        {
            for (int i = 0; i < startupArgs.Length; i++)
            {
                if (startupArgs[i] == "--render")
                {
                    if (i + 1 < startupArgs.Length && !startupArgs[i + 1].StartsWith("--"))
                        return startupArgs[i + 1];
                    return "render";
                }
            }
            return null;
        }

        public static string Mmss(int seconds)
        {
            if (seconds < 0) seconds = 0;
            return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }

        public static void Log(string message)
        {
            try
            {
                Directory.CreateDirectory(AppConfig.Folder);
                string path = Path.Combine(AppConfig.Folder, "eye-pet.log");
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + "\r\n");
            }
            catch { }
        }
    }
}
