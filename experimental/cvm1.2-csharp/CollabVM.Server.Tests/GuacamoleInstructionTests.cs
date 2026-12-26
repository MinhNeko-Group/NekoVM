using CollabVM.Server.Exceptions;

namespace CollabVM.Server.Tests;

[TestClass]
public class GuacamoleInstructionTests {
    [TestMethod]
    public void TestEncodeBasic() {
        const string expected = "7.connect,6.vm0b0t;";
        var actual = GuacamoleInstruction.Encode("connect", "vm0b0t");
        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void TestDecodeBasic() {
        string[] expected = ["connect", "vm1"];
        var actual = GuacamoleInstruction.Decode("7.connect,3.vm1;");
        CollectionAssert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void TestDecodeLongElement() {
        string[] expected = ["connect", "VmNameWithALongerLengthAbcdefg"];
        var actual = GuacamoleInstruction.Decode("7.connect,30.VmNameWithALongerLengthAbcdefg;");
        CollectionAssert.AreEqual(expected, actual);
    }

    [TestMethod]
    [ExpectedException(typeof(GuacamoleInvalidFormatException))]
    public void TestDecodeUnterminated() {
        GuacamoleInstruction.Decode("7.connect,3.vm1");
    }

    [TestMethod]
    [ExpectedException(typeof(GuacamoleInvalidElementLengthException))]
    public void TestDecodeBadLength() {
        GuacamoleInstruction.Decode("700.connect,3.vm1;");
    }

    [TestMethod]
    public void TestGeneralCodec() {
        string[] instruction = ["connect", "vm1"];
        const string instructionExpected = "7.connect,3.vm1;";
        var instructionEncoded = GuacamoleInstruction.Encode(instruction);

        Assert.AreEqual(instructionExpected, instructionEncoded);

        var instructionDecoded = GuacamoleInstruction.Decode(instructionEncoded);
        CollectionAssert.AreEqual(instruction, instructionDecoded);
    }

    [TestMethod]
    [ExpectedException(typeof(GuacamoleLengthExceedsPolicyException))]
    public void TestInstructionTooLong() {
        GuacamoleInstruction.Decode(new string('a', 12289));
    }

    [TestMethod]
    [ExpectedException(typeof(GuacamoleLengthExceedsPolicyException))]
    public void TestElementTooLong() {
        GuacamoleInstruction.Decode($"7.connect,4097.{new string('a', 4097)};");
    }
}
