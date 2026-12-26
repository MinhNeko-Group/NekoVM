using System.Text.RegularExpressions;
using CollabVM.Server.Identity;

namespace CollabVM.Server.Tests;

[TestClass]
public partial class IdentityTests {
    [GeneratedRegex("^guest[0-9]{5}$")]
    private static partial Regex GuestUsernameRegex();
    [TestMethod]
    public void TestGuestUsernameGen() {
        var guestUsernameProv = new GuestUsernameProvider();

        for (var i = 0; i < 10; i++) {
            var username = guestUsernameProv.GenerateGuestUsername();
            Console.WriteLine(username);
            Assert.IsTrue(GuestUsernameRegex().IsMatch(username));
        }
    }
}