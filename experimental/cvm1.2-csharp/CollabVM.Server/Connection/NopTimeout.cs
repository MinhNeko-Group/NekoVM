
using Timer = System.Timers.Timer;

namespace CollabVM.Server.Connection;

public class NopTimeout : INopTimeout {
    public event EventHandler SendNop;
    public event EventHandler Timeout;
    private readonly Timer _timer;
    private bool _danger;
    public NopTimeout() {
        _timer = new Timer(TimeSpan.FromSeconds(5));
        _timer.AutoReset = true;
        _timer.Elapsed += OnTimerElapsed;
        _danger = false;

        SendNop += delegate {};
        Timeout += delegate {};
    }

    private void OnTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e) {
        if (_danger) {
            Stop();
            Timeout.Invoke(this, EventArgs.Empty);
        } else {
            _danger = true;
            SendNop.Invoke(this, EventArgs.Empty);
        }
    }

    public void MessageReceived() {
        if ((!_danger) && _timer.Enabled) {
            _timer.Stop();
            _timer.Start();
        }
    }

    public void NopReceived() {
        _danger = false;
        if (_timer.Enabled) {
            _timer.Stop();
            _timer.Start();
        }
    }

    public void Start() {
        _timer.Start();
    }

    public void Stop() {
        _timer.Stop();
    }
}