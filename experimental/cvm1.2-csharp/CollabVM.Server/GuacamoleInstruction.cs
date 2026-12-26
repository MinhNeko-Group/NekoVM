using System.Collections.ObjectModel;
using System.Text;
using CollabVM.Server.Exceptions;

namespace CollabVM.Server;

public class GuacamoleDecodePolicy {
    public int MaxInstructionSize { get; set; }
    public int MaxElementSize { get; set; }
    public GuacamoleDecodePolicy(int maxInstructionSize, int maxElementSize) {
        MaxInstructionSize = maxInstructionSize;
        MaxElementSize = maxElementSize;
    }

    public static GuacamoleDecodePolicy DefaultDecodePolicy =>
        new(12288, 4096);
}

public static class GuacamoleInstruction {
    /// <summary>Encode the given list of elements into a guacamole instruction string</summary>
    public static string Encode(params string[] args) {
        var strBuilder = new StringBuilder();
        foreach (var arg in args) {
            strBuilder.Append(arg.Length);
            strBuilder.Append('.');
            strBuilder.Append(arg);
            strBuilder.Append(',');
        }
        strBuilder[^1] = ';';
        return strBuilder.ToString();
    }

    /// <summary>Decode the given guacamole instruction string into a list of elements</summary>
    public static ReadOnlyCollection<string> Decode(string instr, GuacamoleDecodePolicy? policy = null) {
        policy ??= GuacamoleDecodePolicy.DefaultDecodePolicy;

        if (policy.MaxInstructionSize > 0 && policy.MaxInstructionSize < instr.Length) {
            throw GuacamoleLengthExceedsPolicyException.Instruction(instr.Length, policy.MaxInstructionSize);
        }

        var elements = new List<string>();
        var position = 0;
        // Loop and collect elements
        var continueScanning = true;
        while (continueScanning) {
            // Ensure current position is not out of bounds
            if (position >= instr.Length) {
                throw GuacamoleInvalidFormatException.UnexpectedEOL(position);
            }
            // Get position of separator
            var separatorPosition = instr.IndexOf('.', position);
            // Read and validate element length
            if (
                !int.TryParse(instr.AsSpan(position, separatorPosition - position), out var elementLength) ||
                elementLength < 0 ||
                elementLength > instr.Length - separatorPosition - 1
                ) {
                throw new GuacamoleInvalidElementLengthException(position);
            }
            position = separatorPosition + 1;

            if (policy.MaxElementSize > 0 && policy.MaxElementSize < elementLength) {
                throw GuacamoleLengthExceedsPolicyException.Element(elementLength, policy.MaxElementSize);
            }

            // Collect element
            var element = instr.Substring(position, elementLength);

            position += elementLength;

            elements.Add(element);

            // Check separator
            if (position >= instr.Length) {
                throw GuacamoleInvalidFormatException.UnexpectedEOL(position);
            }

            switch (instr[position]) {
                case ',':
                    position += 1;
                    break;
                case ';':
                    continueScanning = false;
                    break;
                default:
                    throw GuacamoleInvalidFormatException.UnexpectedCharacter(instr[position], position);
            }
        }

        return elements.AsReadOnly();
    }
}
