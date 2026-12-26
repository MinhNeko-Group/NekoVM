namespace CollabVM.Server.Connection;
public interface INopTimeout {
    public void Start();
    public void Stop();
    public void MessageReceived();
    public void NopReceived();
    public event EventHandler SendNop;
    public event EventHandler Timeout;
}