namespace CollabVM.Server.Exceptions;

public class GuacamoleLengthExceedsPolicyException : GuacamoleException {
    public GuacamoleLengthExceedsPolicyException(string message)
        : base(message) { }

    public static GuacamoleLengthExceedsPolicyException Instruction(int instructionLength, int policyLength) {
        return new GuacamoleLengthExceedsPolicyException($"Guacamole instruction length {instructionLength} exceeds maximum {policyLength} defined by policy.");
    }

    public static GuacamoleLengthExceedsPolicyException Element(int elementLength, int policyLength) {
        return new GuacamoleLengthExceedsPolicyException($"Guacamole instruction element length {elementLength} exceeds maximum {policyLength} defined by policy.");
    }
}
