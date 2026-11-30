using System;
using System.Windows.Threading;

namespace EyePet
{
    public enum Phase
    {
        Working,
        Resting,
        Paused
    }

    public sealed class TimerEngine
    {
        private readonly AppConfig cfg;
        private readonly DispatcherTimer timer;
        private Phase phase = Phase.Working;
        private int remaining;
        private int total;
        private int pausedRemaining;

        public event Action Tick;
        public event Action BreakStarted;
        public event Action BreakEnded;

        public TimerEngine(AppConfig config)
        {
            cfg = config;
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += OnTimer;
        }

        public Phase Phase { get { return phase; } }
        public int Remaining { get { return remaining; } }
        public int Total { get { return total; } }

        public double Progress
        {
            get
            {
                if (total <= 0) return 0;
                double p = (double)remaining / (double)total;
                if (p < 0) p = 0;
                if (p > 1) p = 1;
                return p;
            }
        }

        public void Start()
        {
            phase = Phase.Working;
            total = cfg.WorkMinutes * 60;
            remaining = total;
            timer.Start();
            RaiseTick();
        }

        public void Stop()
        {
            timer.Stop();
        }

        public void RestartCycle()
        {
            phase = Phase.Working;
            total = cfg.WorkMinutes * 60;
            remaining = total;
            if (!timer.IsEnabled) timer.Start();
            RaiseTick();
        }

        public void Pause()
        {
            if (phase == Phase.Paused || phase == Phase.Resting) return;
            pausedRemaining = remaining;
            phase = Phase.Paused;
            RaiseTick();
        }

        public void Resume()
        {
            if (phase != Phase.Paused) return;
            phase = Phase.Working;
            remaining = pausedRemaining;
            RaiseTick();
        }

        public void TogglePause()
        {
            if (phase == Phase.Paused) Resume();
            else Pause();
        }

        public void BreakNow()
        {
            if (phase == Phase.Resting) return;
            StartBreak();
        }

        public void SkipRest()
        {
            if (phase != Phase.Resting) return;
            EndBreak();
        }

        private void StartBreak()
        {
            phase = Phase.Resting;
            total = cfg.RestSeconds;
            remaining = total;
            if (BreakStarted != null) BreakStarted();
            RaiseTick();
        }

        private void EndBreak()
        {
            phase = Phase.Working;
            total = cfg.WorkMinutes * 60;
            remaining = total;
            if (BreakEnded != null) BreakEnded();
            RaiseTick();
        }

        private void OnTimer(object sender, EventArgs e)
        {
            if (phase == Phase.Paused) return;

            if (phase == Phase.Working && Native.IdleSeconds() > 150.0)
            {
                // 人不在电脑前：暂停本轮计时，回来以后重新开始一整轮
                remaining = total;
                RaiseTick();
                return;
            }

            remaining--;

            if (remaining <= 0)
            {
                if (phase == Phase.Working) StartBreak();
                else EndBreak();
                return;
            }

            RaiseTick();
        }

        private void RaiseTick()
        {
            if (Tick != null) Tick();
        }
    }
}
