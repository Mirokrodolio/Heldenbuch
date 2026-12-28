using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Ancaria.Kern.Packer
{
    static class Modeingabe
    {
        static bool Ist(string d) => File.Exists(Path.Combine(d, "mod.lua"));

        public static string Finde(string pfad, string temp)
        {
            if (Directory.Exists(pfad))
            {
                if (Ist(pfad))
                    return pfad;
                var u = Directory.GetDirectories(pfad);
                return u.Length == 1 && Directory.GetFiles(pfad).Length == 0 && Ist(u[0]) ? u[0] : null;
            }
            if (!File.Exists(pfad) || !pfad.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                return null;
            try
            {
                using (var z = ZipFile.OpenRead(pfad))
                {
                    var ml = z
                        .Entries.Where(x => x.Name.Equals("mod.lua", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(x => x.FullName.Length)
                        .FirstOrDefault();
                    if (ml == null)
                        return null;
                    var vor = ml.FullName.Substring(0, ml.FullName.Length - ml.Name.Length);
                    if (vor.Trim('/', '\\').IndexOfAny(new[] { '/', '\\' }) >= 0)
                        return null;
                    var l = z.Entries.Where(x => x.Name.Length > 0 && x.FullName.StartsWith(vor, StringComparison.Ordinal)).ToList();
                    if (l.Sum(x => x.Length) > 2L << 30)
                        return null;
                    var wurzel = Path.GetFullPath(temp) + "\\";
                    foreach (var x in l)
                    {
                        var ziel = Path.GetFullPath(wurzel + x.FullName.Substring(vor.Length).Replace('/', '\\'));
                        if (!ziel.StartsWith(wurzel, StringComparison.OrdinalIgnoreCase))
                            continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(ziel));
                        x.ExtractToFile(ziel, true);
                    }
                    return temp;
                }
            }
            catch (InvalidDataException)
            {
                return null;
            }
        }

        public static Quelle Ausbreiten(Quelle alt, Quelle neu, List<string> mods, string temp, Aenderung hinweise)
        {
            foreach (var mod in mods)
            {
                bool eigener = File.Exists(Path.Combine(mod, Modordner.Paketdatei));
                foreach (var k in Modordner.Lies(mod).Skripte.Values.Where(k => k.HatEinrichten || k.InLua.Length > 0))
                {
                    new Skriptsatz
                    {
                        Funktionen = k.Funktionen,
                        HatQuests = k.Questsaetze.Count > 0,
                        Questsaetze = k.Questsaetze,
                    }.Tabellen(out var code, out var tab);
                    foreach (
                        var d in new[]
                        {
                            new { n = "StartCode.bin", d = k.Start },
                            new { n = "FunkCode.bin", d = code },
                            new { n = "Vectoren.bin", d = tab },
                        }
                    )
                        Bin.SchreibeDatei(Path.Combine(temp, k.Ordner, d.n), d.d);
                }
                var fehlt = new List<string>();
                Mischer.Flicken(alt, mod, temp, fehlt.Add);
                if (fehlt.Count > 0)
                    hinweise.Melde(
                        Stufe.Fehler,
                        "Diese Regeln aus overlay.txt kann ich nicht übernehmen, sie fehlen im neuen Mod: "
                            + string.Join(", ", fehlt.Take(6)),
                        "I cannot carry over these rules of overlay.txt; they are missing in the new mod: "
                            + string.Join(", ", fehlt.Take(6))
                    );
                if (eigener)
                    neu.Uebrig.RemoveAll(n => ("\\" + n).IndexOf("\\daten\\", StringComparison.OrdinalIgnoreCase) >= 0);
                else if (
                    Directory
                        .GetFiles(mod, "*.lua", SearchOption.AllDirectories)
                        .Any(f =>
                            !Path.GetFileName(f).Equals("mod.lua", StringComparison.OrdinalIgnoreCase) && new FileInfo(f).Length > 200
                        )
                )
                    hinweise.Melde(
                        Stufe.Warnung,
                        "Dieser Mod hat eigene Lua-Programme. Der Packer übernimmt nur seine Spieldaten, die Programme fehlen im neuen Mod.",
                        "This mod has Lua programs of its own. The packer only takes its game data; the programs are missing in the new mod."
                    );
            }
            return neu.Darueber(temp);
        }
    }
}
