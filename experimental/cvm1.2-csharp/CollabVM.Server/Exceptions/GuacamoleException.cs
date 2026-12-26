namespace CollabVM.Server.Exceptions;

public class GuacamoleException : Exception {
    public GuacamoleException(string message)
        : base(message) { }
}
