namespace CollabVM.Server.Exceptions;

public class GuacamoleInvalidElementLengthException : GuacamoleException {
    public GuacamoleInvalidElementLengthException(int position)
        : base($"Invalid element length in guacamole instruction at character {position}") { }
}
