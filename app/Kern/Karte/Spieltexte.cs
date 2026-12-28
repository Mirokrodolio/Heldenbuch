using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Ancaria.Kern.Karte
{
    public sealed class Spieltexte
    {
        readonly byte[] daten;
        readonly Dictionary<uint, (int ort, int laenge)> tafel = new Dictionary<uint, (int, int)>();

        public Spieltexte(string spielordner)
        {
            string ordner = Path.Combine(spielordner, "scripts"),
                datei = Path.Combine(ordner, Sprachordner(spielordner), "global.res");
            if (!File.Exists(datei) && Directory.Exists(ordner))
                foreach (var d in Directory.GetDirectories(ordner))
                    if (File.Exists(Path.Combine(d, "global.res")))
                    {
                        datei = Path.Combine(d, "global.res");
                        break;
                    }
            daten = File.Exists(datei) ? File.ReadAllBytes(datei) : new byte[4];
            long n = BitConverter.ToUInt32(daten, 0);
            for (int i = 0, p = 4; i < n && p + 16 <= daten.Length; i++, p += 16)
            {
                long ort = BitConverter.ToUInt32(daten, p + 4) + 4L,
                    laenge = BitConverter.ToUInt32(daten, p + 12);
                if (ort + laenge <= daten.Length)
                    tafel[BitConverter.ToUInt32(daten, p)] = ((int)ort, (int)laenge);
            }
        }

        static string Sprachordner(string spiel)
        {
            try
            {
                foreach (var z in File.ReadLines(Path.Combine(spiel, "settings.cfg"), Encoding.Default))
                {
                    if (!z.TrimStart().StartsWith("LANGUAGE", StringComparison.OrdinalIgnoreCase))
                        continue;
                    int p = z.IndexOf(':');
                    if (p < 0)
                        p = z.IndexOf('=');
                    string w = p < 0 ? "" : z.Substring(p + 1).Trim().Trim('"');
                    if (w.Length > 0 && w.Length < 12 && w.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !w.Contains("."))
                        return w;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return "us";
        }

        public static uint Schluessel(string name)
        {
            int h = 0;
            foreach (byte c0 in Encoding.GetEncoding(1252).GetBytes(name))
            {
                int c = c0 >= 0x61 && c0 <= 0x7A ? c0 - 0x20 : c0;
                h = unchecked(c + h * 113) % 999999991;
            }
            return (uint)h & 0x7FFFFFFF;
        }

        public string Hole(string verweis)
        {
            if (string.IsNullOrEmpty(verweis))
                return null;
            if (verweis.StartsWith("res:", StringComparison.OrdinalIgnoreCase))
                verweis = verweis.Substring(4);
            uint k = uint.TryParse(verweis, out uint nummer) ? nummer : Schluessel(verweis);
            if (!tafel.TryGetValue(k, out var e))
                return null;
            string t = Encoding.Unicode.GetString(daten, e.ort, e.laenge & ~1).Replace('\0', ' ').Replace("<n>", " ").Trim();
            return t.Length == 0 ? null : t;
        }
    }
}
