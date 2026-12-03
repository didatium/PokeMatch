using System;
using System.Windows.Threading;

namespace PokeMatch.WPF.Services
{
    /// <summary>
    /// Bộ đếm nhịp 1 giây cho HUD. Tách thành interface để unit test không cần Dispatcher thật.
    /// </summary>
    public interface IGameClock : IDisposable
    {
        event Action? Tick;
        bool IsRunning { get; }
        void Start();
        void Stop();
    }

    /// <summary>Hẹn giờ chạy một lần (vd: 250ms trước khi xoá cặp ô). Huỷ bằng cách Dispose kết quả trả về.</summary>
    public interface IDelayScheduler
    {
        IDisposable Schedule(TimeSpan delay, Action action);
    }

    /// <summary><see cref="IGameClock"/> dùng <see cref="DispatcherTimer"/>, Tick chạy trên UI thread.</summary>
    public sealed class DispatcherGameClock : IGameClock
    {
        private readonly DispatcherTimer _timer;
        private bool _disposed;

        public event Action? Tick;

        public bool IsRunning => _timer.IsEnabled;

        public DispatcherGameClock(TimeSpan? interval = null)
        {
            _timer = new DispatcherTimer(DispatcherPriority.Normal)
            {
                Interval = interval ?? TimeSpan.FromSeconds(1)
            };
            _timer.Tick += OnTick;
        }

        public void Start()
        {
            if (!_disposed) _timer.Start();
        }

        public void Stop() => _timer.Stop();

        private void OnTick(object? sender, EventArgs e) => Tick?.Invoke();

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _timer.Stop();
            _timer.Tick -= OnTick;
            Tick = null;
        }
    }

    /// <summary><see cref="IDelayScheduler"/> dùng một <see cref="DispatcherTimer"/> cho mỗi lần hẹn.</summary>
    public sealed class DispatcherDelayScheduler : IDelayScheduler
    {
        public IDisposable Schedule(TimeSpan delay, Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            return new OneShot(delay, action);
        }

        private sealed class OneShot : IDisposable
        {
            private readonly DispatcherTimer _timer;
            private readonly Action _action;
            private bool _done;

            public OneShot(TimeSpan delay, Action action)
            {
                _action = action;
                _timer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = delay };
                _timer.Tick += OnTick;
                _timer.Start();
            }

            private void OnTick(object? sender, EventArgs e)
            {
                if (_done) return;
                Dispose();
                _action();
            }

            public void Dispose()
            {
                if (_done) return;
                _done = true;
                _timer.Stop();
                _timer.Tick -= OnTick;
            }
        }
    }
}
