using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Forms;

namespace CollabnetCertInstaller
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // Download certificate
            byte[] certBytes;
            using (WebClient wc = new WebClient())
            {
                certBytes = wc.DownloadData("http://router.collabnet.local/cert/collabnet.pem");
            }
            X509Certificate2 cert = new X509Certificate2(certBytes);
            // Get TRCA store
            var trca = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
            trca.Open(OpenFlags.ReadWrite);
            trca.Add(cert);
            trca.Close();
            MessageBox.Show("Successfully installed the CollabNet certificate.", "CollabNet Installer", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
