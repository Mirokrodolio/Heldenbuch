using System;
using System.Security.Cryptography;
using System.Text;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("EinladungTest")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("EinladungBild")]

namespace Ancaria.Kern.Netz
{
    internal static class Krypto
    {
        static readonly RandomNumberGenerator zufall = RandomNumberGenerator.Create();

        internal static byte[] Zufall(int n)
        {
            var b = new byte[n];
            lock (zufall)
                zufall.GetBytes(b);
            return b;
        }

        internal static byte[] Hmac(byte[] schluessel, params byte[][] teile)
        {
            using (var h = new HMACSHA256(schluessel))
            {
                foreach (var t in teile)
                    h.TransformBlock(t, 0, t.Length, null, 0);
                h.TransformFinalBlock(new byte[0], 0, 0);
                return h.Hash;
            }
        }

        internal static byte[] Teil(byte[] schluessel, string wofuer) =>
            Hmac(schluessel, Encoding.ASCII.GetBytes("Ancaria-Einladung 1 " + wofuer));

        internal static byte[] Strecken(ulong geheimnis)
        {
            var s = new byte[8];
            for (int i = 0; i < 8; i++)
                s[i] = (byte)(geheimnis >> 8 * i);
            using (var p = new Rfc2898DeriveBytes(s, Encoding.ASCII.GetBytes("Ancaria-Einladung 1"), 150000, HashAlgorithmName.SHA256))
                return p.GetBytes(32);
        }

        internal static bool Gleich(byte[] a, int ia, byte[] b, int ib, int n)
        {
            int f = 0;
            for (int i = 0; i < n; i++)
                f |= a[ia + i] ^ b[ib + i];
            return f == 0;
        }
    }

    internal sealed class Tausch : IDisposable
    {
        internal const int Laenge = 64;
        static readonly byte[] kopf = { 0x45, 0x43, 0x4B, 0x31, 32, 0, 0, 0 };
        readonly ECDiffieHellmanCng e = new ECDiffieHellmanCng(256)
        {
            KeyDerivationFunction = ECDiffieHellmanKeyDerivationFunction.Hash,
            HashAlgorithm = CngAlgorithm.Sha256,
        };
        internal readonly byte[] Oeffentlich = new byte[Laenge];

        internal Tausch()
        {
            Array.Copy(e.PublicKey.ToByteArray(), 8, Oeffentlich, 0, Laenge);
        }

        internal byte[] Gemeinsam(byte[] fremd, int ab)
        {
            var b = new byte[8 + Laenge];
            kopf.CopyTo(b, 0);
            Array.Copy(fremd, ab, b, 8, Laenge);
            try
            {
                using (var k = ECDiffieHellmanCngPublicKey.FromByteArray(b, CngKeyBlobFormat.EccPublicBlob))
                    return e.DeriveKeyMaterial(k);
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        public void Dispose() => e.Dispose();
    }
}
