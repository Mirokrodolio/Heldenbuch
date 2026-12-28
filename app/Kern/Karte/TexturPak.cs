using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Ancaria.Kern.Karte
{
    public sealed class TexturPak : IDisposable
    {
        struct Eintrag
        {
            public uint Art,
                Ort,
                Groesse;
        }

        readonly FileStream datei;
        readonly Dictionary<string, Eintrag> verzeichnis = new Dictionary<string, Eintrag>(StringComparer.OrdinalIgnoreCase);

        public TexturPak(string pfad, params string[] gebraucht)
        {
            datei = new FileStream(
                pfad,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                4096,
                FileOptions.RandomAccess
            );
            try
            {
                var kopf = Lies(0, 0x100);
                if (kopf[0] != 'T' || kopf[1] != 'E' || kopf[2] != 'X')
                    throw new InvalidDataException(
                        T.X("PAK\\texture.pak hat ein unbekanntes Format.", "PAK\\texture.pak has an unknown format.")
                    );
                long anzahl = BitConverter.ToUInt32(kopf, 4);
                if (anzahl > 200000 || 0x100 + anzahl * 12 > datei.Length)
                    throw new InvalidDataException(T.X("PAK\\texture.pak ist beschädigt.", "PAK\\texture.pak is damaged."));
                var tafel = Lies(0x100, (int)anzahl * 12);
                for (int i = 0; i < anzahl; i++)
                {
                    var e = new Eintrag
                    {
                        Art = BitConverter.ToUInt32(tafel, i * 12),
                        Ort = BitConverter.ToUInt32(tafel, i * 12 + 4),
                        Groesse = BitConverter.ToUInt32(tafel, i * 12 + 8),
                    };
                    if (e.Ort == 0 || e.Ort + 80L > datei.Length)
                        continue;
                    var n = Lies(e.Ort, 64);
                    int l = Array.IndexOf(n, (byte)0);
                    string name = Encoding.ASCII.GetString(n, 0, l < 0 ? 64 : l);
                    foreach (var g in gebraucht)
                        if (name.StartsWith(g, StringComparison.OrdinalIgnoreCase))
                        {
                            verzeichnis[name] = e;
                            break;
                        }
                }
            }
            catch
            {
                datei.Dispose();
                throw;
            }
        }

        public bool Hat(string name) => verzeichnis.ContainsKey(name);

        public ICollection<string> Namen => verzeichnis.Keys;

        public byte[] Bild(string name, int punkte, out uint art)
        {
            art = 0;
            if (!verzeichnis.TryGetValue(name, out var e))
                return null;
            art = e.Art;
            int noetig = punkte * (e.Art == 4 ? 2 : 4);
            if (e.Art != 4 && e.Art != 6)
                return null;

            var roh = Lies(e.Ort + 80L, (int)Math.Min(datei.Length - e.Ort - 80, Math.Min(e.Groesse, 8u << 20) + 4096L));
            if (e.Art == 6)
                return roh.Length >= noetig ? roh : null;
            var aus = new byte[noetig];
            int da = 0;
            try
            {
                using (var z = new DeflateStream(new MemoryStream(roh, 2, roh.Length - 2), CompressionMode.Decompress))
                    while (da < noetig)
                    {
                        int n = z.Read(aus, da, noetig - da);
                        if (n <= 0)
                            break;
                        da += n;
                    }
            }
            catch (InvalidDataException)
            {
                return null;
            }
            return da == noetig ? aus : null;
        }

        byte[] Lies(long ort, int anzahl)
        {
            var b = new byte[anzahl];
            int da = 0;
            lock (datei)
            {
                datei.Position = ort;
                while (da < anzahl)
                {
                    int n = datei.Read(b, da, anzahl - da);
                    if (n <= 0)
                        break;
                    da += n;
                }
            }
            if (da < anzahl)
                Array.Resize(ref b, da);
            return b;
        }

        public void Dispose() => datei.Dispose();
    }
}
