using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Baukasten
{
    public static class Spiel
    {
        static bool Gehoert(string rel)
        {
            string e = Path.GetExtension(rel).ToLowerInvariant(),
                o = rel.Replace('/', '\\').ToLowerInvariant();
            return e != ".alt"
                && e != ".tmp"
                && e != ".bak"
                && e != Startzentrale.Dateien.Neu
                && !o.StartsWith("saves\\")
                && !o.StartsWith("cache\\");
        }

        static IEnumerable<string> Dateien(string o) =>
            Directory.GetFiles(o, "*", SearchOption.AllDirectories).Select(f => f.Substring(o.TrimEnd('\\').Length + 1)).Where(Gehoert);

        public static bool HatGear(string spiel) =>
            File.Exists(Path.Combine(spiel, "SacredGear.dll")) || File.Exists(Path.Combine(spiel, "SacredGear.asi"));

        public static string Kopiere(string mod, string spiel)
        {
            if (!Spieldaten.IstSpielordner(spiel))
                throw new InvalidOperationException(
                    T.X("In diesem Ordner liegt kein Sacred Gold: ", "This folder does not hold Sacred Gold: ") + spiel
                );
            string ziel = Path.Combine(spiel, "mods", Path.GetFileName(mod.TrimEnd('\\')));
            if (string.Equals(Path.GetFullPath(ziel), Path.GetFullPath(mod), StringComparison.OrdinalIgnoreCase))
                return ziel;
            if (Directory.Exists(ziel) && File.Exists(Path.Combine(ziel, "mod.lua")) && !File.Exists(Path.Combine(ziel, Bauer.Merkzettel)))
                throw new InvalidOperationException(
                    T.X(
                        "Im Spiel gibt es schon einen anderen Mod mit diesem Ordnernamen: ",
                        "The game already has another mod with this folder name: "
                    )
                        + Path.GetFileName(ziel)
                        + T.X(
                            ". Klick auf „Neuen Mod bauen“ und gib deinem einen anderen Namen.",
                            ". Click “Build another mod” and give yours another name."
                        )
                );
            Directory.CreateDirectory(ziel);

            var alt = Bauer.Lies(ziel);
            var neu = Dateien(mod).ToList();
            if (alt != null)
                foreach (
                    var s in alt.Summen.Keys.Where(k =>
                        Bauer.Drin(k) && !neu.Contains(k, StringComparer.OrdinalIgnoreCase) && File.Exists(Path.Combine(ziel, k))
                    )
                )
                    File.Delete(Path.Combine(ziel, s));
            foreach (var r in neu)
            {
                string z = Path.Combine(ziel, r);
                Directory.CreateDirectory(Path.GetDirectoryName(z));
                if (r == Bauer.Merkzettel)
                    Startzentrale.Dateien.Schreiben(z, File.ReadAllBytes(Path.Combine(mod, r)));
                else
                    File.Copy(Path.Combine(mod, r), z, true);
            }
            return ziel;
        }

        public static bool? Eingeschaltet(string spiel, string id)
        {
            string f = Path.Combine(spiel, "mods", "gear_mods.json");
            if (!File.Exists(f))
                return null;
            try
            {
                var j = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(f)) as Dictionary<string, object>;
                if (j == null || !j.TryGetValue("mods", out var m) || !(m is Dictionary<string, object> d) || !d.TryGetValue(id, out var e))
                    return null;
                return e is Dictionary<string, object> x && x.TryGetValue("enabled", out var an) && an is bool b ? b : (bool?)null;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is IOException)
            {
                return null;
            }
        }

        public static bool ErsterStart(string spiel) => !File.Exists(Path.Combine(spiel, "mods", "gear_mods.json"));

        public static bool Laeuft(string spiel)
        {
            foreach (var n in new[] { "sacred", Startzentrale.Spiel.Kopie, "SacredReborn" })
            foreach (var p in Process.GetProcessesByName(n))
                using (p)
                    try
                    {
                        if (
                            string.Equals(
                                Path.GetDirectoryName(p.MainModule.FileName),
                                spiel.TrimEnd('\\'),
                                StringComparison.OrdinalIgnoreCase
                            )
                        )
                            return true;
                    }
                    catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException) { }
            return false;
        }

        public static void Starte(string spiel)
        {
            if (!Spieldaten.IstSpielordner(spiel))
                throw new InvalidOperationException(
                    T.X("In diesem Ordner liegt kein Sacred Gold: ", "This folder does not hold Sacred Gold: ") + spiel
                );
            if (Laeuft(spiel))
                throw new InvalidOperationException(
                    T.X(
                        "Das Spiel läuft schon. Drück im Spiel F11 und schalte den Mod aus und wieder ein, dann lädt es ihn neu.",
                        "The game is running already. Press F11 in the game and switch the mod off and on again to reload it."
                    )
                );
            Process
                .Start(new ProcessStartInfo(Path.Combine(spiel, "sacred.exe")) { WorkingDirectory = spiel, UseShellExecute = true })
                ?.Dispose();
        }

        public static void Packe(string mod, string zip, bool deutsch)
        {
            string id = Path.GetFileName(mod.TrimEnd('\\')),
                tmp = zip + ".tmp";
            if (File.Exists(tmp))
                File.Delete(tmp);
            using (var a = ZipFile.Open(tmp, ZipArchiveMode.Create, Encoding.UTF8))
            {
                foreach (var r in Dateien(mod).Where(r => r != Bauer.Merkzettel).OrderBy(r => r, StringComparer.Ordinal))
                    a.CreateEntryFromFile(Path.Combine(mod, r), "mods/" + id + "/" + r.Replace('\\', '/'), CompressionLevel.Optimal);
                using (var s = new StreamWriter(a.CreateEntry(deutsch ? "LIESMICH.txt" : "README.txt").Open(), new UTF8Encoding(true)))
                    s.Write(
                        (
                            deutsch
                                ? "So kommt der Mod ins Spiel:\n\n1. Diese ZIP in den Ordner von Sacred Gold entpacken (dort, wo sacred.exe liegt).\n2. Spiel starten, F11 drücken und nachsehen, ob der Mod eingeschaltet ist: "
                                    + id
                                    + "\n\nDu brauchst dafür Sacred Gear (SacredGear.dll im Spielordner).\nWieder loswerden: den Ordner mods\\"
                                    + id
                                    + " löschen.\n"
                                : "How to install:\n\n1. Extract this ZIP into the folder of Sacred Gold (where sacred.exe is).\n2. Start the game, press F11 and check that the mod is on: "
                                    + id
                                    + "\n\nYou need Sacred Gear (SacredGear.dll in the game folder).\nTo remove it, delete the folder mods\\"
                                    + id
                                    + ".\n"
                        ).Replace("\n", "\r\n")
                    );
            }
            if (File.Exists(zip))
                File.Delete(zip);
            File.Move(tmp, zip);
        }
    }
}
