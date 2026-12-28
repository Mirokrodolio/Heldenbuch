using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Grafikwahl;

namespace Ancaria.Kern.Startzentrale
{
    public static class Vorsorge
    {
        static int Stelle(FileStream f, out ushort wert)
        {
            wert = 0;
            var k = new byte[0x1000];
            f.Position = 0;
            int n = f.Read(k, 0, k.Length);
            if (n < 0x200 || k[0] != 'M' || k[1] != 'Z')
                return -1;
            int pe = BitConverter.ToInt32(k, 0x3C);
            if (pe <= 0 || pe > n - 0x40 || BitConverter.ToUInt32(k, pe) != 0x4550 || BitConverter.ToUInt16(k, pe + 4) != 0x14C)
                return -1;
            wert = BitConverter.ToUInt16(k, pe + 22);
            return pe + 22;
        }

        public static bool? VierGb(string spiel)
        {
            if (!Spielexe.Bekannt(Spielexe.Art(spiel)))
                return null;
            try
            {
                using (
                    var f = new FileStream(
                        Path.Combine(spiel, "sacred.exe"),
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.ReadWrite | FileShare.Delete
                    )
                )
                    return Stelle(f, out var w) < 0 ? (bool?)null : (w & 0x20) != 0;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static void VierGbSetzen(string spiel, bool an)
        {
            Spiel.MussAusSein(spiel);
            if (VierGb(spiel) == an)
                return;
            var p = Path.Combine(spiel, "sacred.exe");
            if (!Spielexe.Bekannt(Spielexe.Art(spiel)))
                throw new HinweisFehler(
                    T.X("Diese sacred.exe kenne ich nicht, ich lasse sie in Ruhe.", "I do not know this sacred.exe, so I leave it alone.")
                );
            try
            {
                Dateien.Schritt?.Invoke("exe");
                var zeit = File.GetLastWriteTimeUtc(p);
                bool fest = (File.GetAttributes(p) & FileAttributes.ReadOnly) != 0;
                if (fest)
                    File.SetAttributes(p, File.GetAttributes(p) & ~FileAttributes.ReadOnly);
                using (var f = Dateien.Oeffnen(p, FileAccess.ReadWrite, FileShare.Read))
                {
                    int o = Stelle(f, out var w);
                    if (o < 0)
                        throw new HinweisFehler(
                            T.X(
                                "Diese sacred.exe kenne ich nicht, ich lasse sie in Ruhe.",
                                "I do not know this sacred.exe, so I leave it alone."
                            )
                        );
                    w = (ushort)(an ? w | 0x20 : w & ~0x20);
                    f.Position = o;
                    f.Write(BitConverter.GetBytes(w), 0, 2);
                    f.Flush(true);
                }
                File.SetLastWriteTimeUtc(p, zeit);
                if (fest)
                    File.SetAttributes(p, File.GetAttributes(p) | FileAttributes.ReadOnly);
            }
            catch (UnauthorizedAccessException)
            {
                throw new HinweisFehler(
                    T.X(
                        "Windows lässt mich die sacred.exe nicht ändern. Liegt das Spiel unter „Programme“?",
                        "Windows does not let me change sacred.exe. Is the game under “Program Files”?"
                    )
                );
            }
            catch (IOException)
            {
                throw new HinweisFehler(
                    T.X(
                        "Die sacred.exe ist gerade gesperrt. Beende das Spiel und versuch es noch einmal.",
                        "sacred.exe is locked right now. Quit the game and try again."
                    )
                );
            }
        }

        static bool Ja(string w, bool sonst) =>
            string.IsNullOrEmpty(w)
                ? sonst
                : w != "0"
                    && !w.Equals("false", StringComparison.OrdinalIgnoreCase)
                    && !w.Equals("no", StringComparison.OrdinalIgnoreCase)
                    && !w.Equals("off", StringComparison.OrdinalIgnoreCase);

        public static bool? ZeigerVomSpiel(string spiel)
        {
            var p = BildEinstellungen.Pfad(spiel);
            if (!File.Exists(p))
                return null;
            var i = IniDatei.Lesen(p);
            return (i.Wert("DDraw", "Backend") ?? "").Equals("nvrhi", StringComparison.OrdinalIgnoreCase)
                ? !Ja(i.Wert("UI", "HardwareCursor"), true)
                : (bool?)null;
        }

        public static void ZeigerSetzen(string spiel, bool vomSpiel)
        {
            if (ZeigerVomSpiel(spiel) == vomSpiel)
                return;
            Spiel.MussAusSein(spiel);
            var p = BildEinstellungen.Pfad(spiel);
            if (!File.Exists(p))
                return;
            var i = IniDatei.Lesen(p);
            i.Setzen("UI", "HardwareCursor", vomSpiel ? "0" : "1");
            Dateien.Schreiben(p, i.Inhalt());
        }

        public static bool WenigFarben(string spiel)
        {
            if (Spielcfg.Wert(spiel, "GFX32") != "0" || Spielexe.Art(spiel) == Exeart.Cdschutz)
                return false;
            var a = Umschalter.Lesen(spiel).Aktiv;
            return a != Bildart.SacredBild && a != Bildart.SacraAncaria;
        }

        public static void FarbenSetzen(string spiel, bool viele)
        {
            Spiel.MussAusSein(spiel);
            var alt = Spielcfg.Wert(spiel, "GFX32");
            if (alt == null)
                return;
            if (viele)
                Startzettel.Notieren(spiel, z => z.Farben = alt);
            Spielcfg.Setzen(spiel, "GFX32", viele ? "1" : "0");
            if (!viele)
                Startzettel.Aendern(spiel, z => z.Farben = null);
        }

        public static List<string> Offen(string spiel)
        {
            var l = new List<string>();
            if (VierGb(spiel) == false)
                l.Add("speicher");
            if (ZeigerVomSpiel(spiel) == false)
                l.Add("zeiger");
            if (WenigFarben(spiel))
                l.Add("farben");
            return l;
        }

        public static void Beheben(string spiel, string was)
        {
            if (was == "speicher")
                VierGbSetzen(spiel, true);
            else if (was == "zeiger")
                ZeigerSetzen(spiel, true);
            else if (was == "farben")
                FarbenSetzen(spiel, true);
        }
    }
}
