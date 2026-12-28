using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Startzentrale
{
    public static class Umleitung
    {
        const string Fertig = "Ancaria-geholt";
        static readonly string[] Einzeln = { "settings.cfg", "SacredBild.ini" };

        public static string WurzelFuerTest;

        public static string Ordner(string spiel)
        {
            var p = Dateien.Normal(spiel);
            if (p.Length < 4 || p[1] != ':')
                return null;
            if (WurzelFuerTest == null && !p.StartsWith(Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase))
                return null;
            var z = Path.Combine(
                WurzelFuerTest ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VirtualStore"),
                p.Substring(3)
            );
            return Directory.Exists(z) ? z : null;
        }

        public static List<string> Finden(string spiel)
        {
            var l = new List<string>();
            var o = Ordner(spiel);
            if (o == null)
                return l;
            try
            {
                foreach (var a in new[] { Spielart.Alt, Spielart.AltMods, Spielart.Neu, Spielart.NeuMods })
                {
                    var r = Spielart.Rel(a);
                    var s = Path.Combine(o, r);
                    if (Directory.Exists(s))
                        l.AddRange(Directory.GetFiles(s).Where(f => !f.EndsWith(Dateien.Neu)).Select(f => r + "\\" + Path.GetFileName(f)));
                }
                l.AddRange(Einzeln.Where(f => File.Exists(Path.Combine(o, f))));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return l;
        }

        public static int Holen(string spiel)
        {
            Spiel.MussAusSein(spiel);
            var o = Ordner(spiel);
            var l = Finden(spiel);
            if (l.Count == 0)
                return 0;
            var ab = Path.Combine(o, Fertig, DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss"));
            foreach (var rel in l)
            {
                var von = Path.Combine(o, rel);
                var nach = Path.Combine(spiel, rel);
                var d = Dateien.Lesen(von);
                var zeit = File.GetLastWriteTimeUtc(von);
                var alt = File.Exists(nach) ? Dateien.Lesen(nach) : null;
                bool gleich = alt != null && Dateien.Sha(alt) == Dateien.Sha(d);
                if (!gleich && (alt == null || zeit >= File.GetLastWriteTimeUtc(nach)))
                {
                    if (alt != null)
                        Dateien.Schreiben(Path.Combine(ab, "vorher", rel), alt);
                    Dateien.Schreiben(nach, d);
                    File.SetLastWriteTimeUtc(nach, zeit);
                }
                var weg = Path.Combine(ab, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(weg));
                Dateien.Schritt?.Invoke("geholt");
                File.Move(von, weg);
            }
            return l.Count;
        }
    }
}
