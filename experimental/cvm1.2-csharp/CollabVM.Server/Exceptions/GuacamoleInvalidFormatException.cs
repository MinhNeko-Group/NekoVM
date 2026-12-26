namespace CollabVM.Server.Exceptions;

public class GuacamoleInvalidFormatException : GuacamoleException {
    public GuacamoleInvalidFormatException(string message)
        : base(message) { }

    public static GuacamoleInvalidFormatException UnexpectedCharacter(char unexpected, int position) {
        return new($"Unexpected '{unexpected}' in guacamole format string at position {position}.");
    }

    public static GuacamoleInvalidFormatException UnexpectedEOL(int position) {
        return new($"Unexpected end-of-line in guacamole format string at position {position}.");
    }
}
