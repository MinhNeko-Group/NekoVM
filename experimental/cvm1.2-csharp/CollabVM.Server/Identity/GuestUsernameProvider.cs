using System.Security.Cryptography;

namespace CollabVM.Server.Identity;

public class GuestUsernameProvider {
    public string GenerateGuestUsername() {
        return string.Format("guest{0}", RandomNumberGenerator.GetInt32(10000, 100000));
    }
}