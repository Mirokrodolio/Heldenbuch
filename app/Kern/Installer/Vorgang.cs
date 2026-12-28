using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Installer
{
    public sealed class Vorgang
    {
        public sealed class Schritt
        {
            public string Art { get; set; }
            public string Neu { get; set; }
            public string Ziel { get; set; }
            public string Weg { get; set; }
            public string Alt { get; set; }
        }

        public string Kennung { get; set; }
        public string Was { get; set; }
        public string Lage { get; set; }
        public string Zeit { get; set; }
        public List<Schritt> Schritte { get; set; } = new List<Schritt>();
        string spiel;
        const string Wurzel = "Ancaria-Werkstatt/installer";
        public const string Rueckweg = "Ancaria-Rueckweg";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool MoveFileExW(string von, string nach, int wie);

        public static string Ort(string spiel, string rel)
        {
            var p = Path.Combine(spiel, rel.Replace('/', '\\'));
            return rel.StartsWith("Ancaria-") ? Lang(p) : p;
        }

        static string Lang(string p) => p.StartsWith(@"\\") ? p : @"\\?\" + Path.GetFullPath(p);

        public static string Heim(string spiel) => Ort(spiel, Wurzel);

        static string Protokoll(string spiel) => Path.Combine(Heim(spiel), "vorgang.json");

        public string Arbeit => Wurzel + "/arbeit/" + Kennung;

        public static Vorgang Neu(string spiel, string was)
        {
            var v = new Vorgang
            {
                spiel = spiel,
                Kennung = Guid.NewGuid().ToString("N").Substring(0, 12),
                Was = was,
                Lage = "vorbereitet",
                Zeit = DateTime.Now.ToString("s"),
            };
            Dateien.Schritt?.Invoke("arbeit");
            Directory.CreateDirectory(Ort(spiel, v.Arbeit));
            return v;
        }

        public void Ordner(string neu, string ziel, string weg) =>
            Schritte.Add(
                new Schritt
                {
                    Art = "ordner",
                    Neu = neu,
                    Ziel = ziel,
                    Weg = weg,
                }
            );

        public void Datei(string neu, string ziel, string alt = null)
        {
            var z = Ort(spiel, ziel);
            var s = new Schritt
            {
                Art = "datei",
                Neu = neu,
                Ziel = ziel,
            };
            if (File.Exists(z))
            {
                s.Alt = alt ?? Arbeit + "/alt/" + ziel;
                Dateien.Schritt?.Invoke("sichern");
                if (!File.Exists(Ort(spiel, s.Alt)))
                    Kopie(z, Ort(spiel, s.Alt));
            }
            if (neu == null)
                s.Weg = Arbeit + "/weg/" + ziel;
            Schritte.Add(s);
        }

        public void Text(string ziel, string inhalt)
        {
            var n = Arbeit + "/neu/" + ziel;
            Directory.CreateDirectory(Path.GetDirectoryName(Ort(spiel, n)));
            Dateien.Daneben(Ort(spiel, n), new System.Text.UTF8Encoding(false).GetBytes(inhalt));
            Datei(n, ziel);
        }

        public static void Kopie(string von, string nach)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(nach));
            using (var a = new FileStream(von, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var b = new FileStream(nach, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                a.CopyTo(b);
                b.Flush(true);
            }
            File.SetLastWriteTimeUtc(nach, File.GetLastWriteTimeUtc(von));
        }

        public void Ausfuehren()
        {
            Schreiben("tauscht");
            try
            {
                foreach (var s in Schritte)
                    Tun(s);
            }
            catch (Exception e) when (Normal(e))
            {
                try
                {
                    Zurueck();
                }
                catch (Exception x) when (Normal(x))
                {
                    throw new HinweisFehler(
                        T.X(
                            "Der Einbau hat nicht geklappt, und ich konnte noch nicht alles zurückstellen: ",
                            "The installation failed and I could not undo everything yet: "
                        )
                            + x.Message
                            + T.X(
                                " Schließ andere Programme und öffne die Zentrale noch einmal. Dann mache ich weiter.",
                                " Close other programs and open this program again. I will then continue."
                            ),
                        x
                    );
                }
                throw new HinweisFehler(
                    Grund(e, spiel) + T.X("\n\nEs ist alles wieder wie vorher.", "\n\nEverything is back to how it was."),
                    e
                );
            }
            try
            {
                Fertig();
            }
            catch (Exception e) when (Normal(e)) { }
        }

        public static string Grund(Exception e, string spiel = null)
        {
            int c = (e.InnerException as Win32Exception)?.NativeErrorCode ?? e.HResult & 0xFFFF;
            if (e is HinweisFehler)
                return e.Message;
            if (c == 112 || c == 39)
                return T.X("Auf dem Laufwerk des Spiels ist kein Platz mehr.", "There is no space left on the game's drive.");
            if (c == 17)
                return T.X(
                    "Ein Ordner deines Spiels, zum Beispiel PAK oder mods, ist nur eine Verknüpfung auf ein anderes Laufwerk. Dort kann ich nicht sicher einbauen. Leg den Ordner wieder richtig in den Spielordner und versuch es noch einmal.",
                    "A folder of your game, for example PAK or mods, is only a link to another drive. I cannot install there safely. Put the real folder back into the game folder and try again."
                );
            if ((c == 5 || e is UnauthorizedAccessException) && spiel != null && !Grafikwahl.SacraPruefung.Schreibbar(spiel))
                return Geschuetzt;
            if (c == 32 || c == 33 || c == 5 || e is UnauthorizedAccessException)
                return T.X(
                        "Eine Datei ist gerade in Benutzung oder gesperrt. Schließ das Spiel, den Explorer-Ordner und andere Mod-Programme und versuch es noch einmal. ",
                        "A file is in use or locked. Close the game, its Explorer window and other mod programs, then try again. "
                    )
                    + "("
                    + e.Message.Trim()
                    + ")";
            return T.X("Der Einbau hat nicht geklappt: ", "The installation failed: ") + e.Message;
        }

        public static string Geschuetzt =>
            T.X(
                "Windows lässt mich in deinem Spielordner nichts ändern. Auf der Startseite kannst du das Programm mit Erlaubnis neu starten.",
                "Windows does not let me change anything in your game folder. On the start page you can restart the program with permission."
            );

        static bool Normal(Exception e) =>
            e is IOException || e is UnauthorizedAccessException || e is HinweisFehler || e is Win32Exception;

        void Schreiben(string lage)
        {
            Lage = lage;
            Dateien.Schreiben(Protokoll(spiel), Js.Schreiben(this));
        }

        void Fertig()
        {
            Dateien.Schritt?.Invoke("fertig");
            File.Delete(Protokoll(spiel));
            Leeren(spiel);
        }

        string P(string rel) => rel == null ? null : Ort(spiel, rel);

        void Tun(Schritt s)
        {
            string n = P(s.Neu),
                z = P(s.Ziel),
                w = P(s.Weg);
            if (s.Art == "ordner")
            {
                if (w != null && Directory.Exists(z) && !Directory.Exists(w))
                    Schieben(z, w);
                if (n == null || !Directory.Exists(n))
                    return;

                if (Directory.Exists(z))
                {
                    var x = P(Arbeit + "/zwischen/" + Path.GetFileName(z));
                    if (Directory.Exists(x))
                        throw new IOException(z);
                    foreach (var d in Dateien.Alle(z).Where(d => Bestand.IstEigenes(d.Key)).ToList())
                        Kopie(d.Value, Path.Combine(n, d.Key.Replace('/', '\\')));
                    Schieben(z, x);
                }
                Schieben(n, z);
                return;
            }
            if (n != null)
            {
                if (File.Exists(n))
                    Ersetzen(n, z);
            }
            else if (File.Exists(z))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(w));
                Ersetzen(z, w);
            }
        }

        void Zurueck()
        {
            Schreiben("zurueck");
            foreach (var s in Enumerable.Reverse(Schritte))
            {
                string n = P(s.Neu),
                    z = P(s.Ziel),
                    w = P(s.Weg),
                    a = P(s.Alt);
                if (s.Art == "ordner")
                {
                    if (n != null && !Directory.Exists(n) && Directory.Exists(z))
                        Schieben(z, n);
                    if (w != null && Directory.Exists(w) && !Directory.Exists(z))
                        Schieben(w, z);
                    continue;
                }
                if (n == null)
                {
                    if (File.Exists(w))
                        Ersetzen(w, z);
                    continue;
                }
                if (File.Exists(n))
                    continue;
                if (a == null)
                {
                    Dateien.Schritt?.Invoke("loeschen");
                    File.Delete(z);
                    continue;
                }
                var t = P(Arbeit + "/zurueck/" + s.Ziel);
                Dateien.Schritt?.Invoke("sichern");
                Kopie(a, t);
                Ersetzen(t, z);
            }
            Fertig();
        }

        static void Schieben(string von, string nach) =>
            Geduldig(() =>
            {
                Dateien.Schritt?.Invoke("ordner");
                Directory.CreateDirectory(Path.GetDirectoryName(nach));
                if (!MoveFileExW(von, nach, 8))
                    throw new IOException(
                        T.X("Ordner ist gesperrt: ", "Folder is locked: ") + von,
                        new Win32Exception(Marshal.GetLastWin32Error())
                    );
            });

        static void Ersetzen(string von, string nach) =>
            Geduldig(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(nach));
                Dateien.Einsetzen(von, nach);
            });

        static void Geduldig(Action tu)
        {
            for (int i = 0; ; i++)
                try
                {
                    tu();
                    return;
                }
                catch (IOException e)
                    when (i < 6
                        && e.InnerException is Win32Exception w
                        && (w.NativeErrorCode == 5 || w.NativeErrorCode == 32 || w.NativeErrorCode == 33)
                    )
                {
                    Thread.Sleep(100 + 50 * i);
                }
        }

        public static Vorgang Offen(string spiel)
        {
            var p = Protokoll(spiel);
            if (!File.Exists(p))
                return null;
            try
            {
                var v = Js.Als<Vorgang>(Dateien.TextLesen(p));
                if (
                    v?.Schritte == null
                    || v.Kennung == null
                    || !System.Text.RegularExpressions.Regex.IsMatch(v.Kennung, @"\A[0-9a-f]{12}\z")
                )
                    throw new FormatException();
                foreach (var s in v.Schritte)
                foreach (var x in new[] { s.Neu, s.Ziel, s.Weg, s.Alt })
                    if (x != null && Archiv.NameSchlecht(x) != null && x.Length <= Archiv.Namenlaenge)
                        throw new FormatException();
                v.spiel = spiel;
                return v;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is FormatException)
            {
                File.Move(p, p + ".kaputt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                throw new HinweisFehler(
                    T.X(
                        "Das Protokoll eines unterbrochenen Einbaus ist nicht lesbar. Bitte sieh auf der Seite Mods nach, ob alles da ist. Alte Fassungen liegen im Spielordner unter Ancaria-Rueckweg.",
                        "The log of an interrupted installation cannot be read. Please check on the Mods page that everything is there. Old versions are in the game folder under Ancaria-Rueckweg."
                    ),
                    e
                );
            }
        }

        public static string Erholen(string spiel)
        {
            var v = Offen(spiel);
            if (v == null)
            {
                Leeren(spiel);
                return null;
            }
            Spiel.MussAusSein(spiel);
            if (v.Lage == "tauscht")
                try
                {
                    foreach (var s in v.Schritte)
                        v.Tun(s);
                    v.Fertig();
                    return T.X("Ein unterbrochener Einbau ist jetzt zu Ende gebracht: ", "An interrupted installation is now finished: ")
                        + v.Was;
                }
                catch (Exception e) when (Normal(e)) { }
            try
            {
                v.Zurueck();
            }
            catch (Exception e) when (Normal(e))
            {
                throw new HinweisFehler(
                    T.X("Ein unterbrochener Einbau wartet noch. ", "An interrupted installation is still waiting. ") + Grund(e),
                    e
                );
            }
            return T.X(
                    "Ein unterbrochener Einbau ist zurückgenommen, alles ist wie vorher: ",
                    "An interrupted installation was undone, everything is as before: "
                ) + v.Was;
        }

        static void Leeren(string spiel)
        {
            var a = Path.Combine(Heim(spiel), "arbeit");
            try
            {
                File.Delete(Protokoll(spiel) + Dateien.Neu);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            try
            {
                if (Directory.Exists(a))
                    Weg(a);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            foreach (var o in new[] { Heim(spiel), Ort(spiel, "Ancaria-Werkstatt"), Ort(spiel, Rueckweg) })
                try
                {
                    if (Directory.Exists(o) && !Directory.EnumerateFileSystemEntries(o).Any())
                        Directory.Delete(o);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        public static void Weg(string ordner)
        {
            ordner = Lang(ordner);
            if ((File.GetAttributes(ordner) & FileAttributes.ReparsePoint) != 0)
            {
                Directory.Delete(ordner);
                return;
            }
            foreach (var f in Directory.GetFiles(ordner))
            {
                var a = File.GetAttributes(f);
                if ((a & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(f, a & ~FileAttributes.ReadOnly);
                File.Delete(f);
            }
            foreach (var o in Directory.GetDirectories(ordner))
                if ((File.GetAttributes(o) & FileAttributes.ReparsePoint) != 0)
                    Directory.Delete(o);
                else
                    Weg(o);
            Directory.Delete(ordner);
        }

        public static void Verwerfen(string spiel)
        {
            if (!File.Exists(Protokoll(spiel)))
                Leeren(spiel);
        }

        public static bool Reste(string spiel) => File.Exists(Protokoll(spiel)) || Directory.Exists(Path.Combine(Heim(spiel), "arbeit"));

        public static IDisposable Allein(string spiel, int ms)
        {
            var m = new Mutex(false, @"Local\Ancaria-Einbau-" + Ablage.Kennung(spiel));
            bool da;
            try
            {
                da = m.WaitOne(ms);
            }
            catch (AbandonedMutexException)
            {
                da = true;
            }
            if (!da)
            {
                m.Dispose();
                throw new HinweisFehler(
                    T.X("Es wird gerade schon etwas eingebaut. Warte einen Moment.", "Something is already being installed. Wait a moment.")
                );
            }
            return new Riegel { m = m };
        }

        sealed class Riegel : IDisposable
        {
            public Mutex m;

            public void Dispose()
            {
                if (m == null)
                    return;
                try
                {
                    m.ReleaseMutex();
                }
                catch (ApplicationException) { }
                m.Dispose();
                m = null;
            }
        }
    }
}
