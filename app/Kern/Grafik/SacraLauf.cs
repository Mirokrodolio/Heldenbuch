using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Grafikwahl
{
    public enum LaufBefehl
    {
        Einbauen,
        Aktualisieren,
        Reparieren,
        Entfernen,
    }

    public enum LaufEnde
    {
        Laeuft,
        Fertig,
        Angehalten,
        Fehler,
    }

    public sealed class SacraLauf
    {
        public sealed class Notiz
        {
            public int Pid { get; set; }
            public long Start { get; set; }
            public string Befehl { get; set; }
            public string Spiel { get; set; }
            public string Protokoll { get; set; }
            public string Version { get; set; }
            public long Anfang { get; set; }
            public long Gesamt { get; set; }
            public bool Pruefen { get; set; }
            public bool NurNeues { get; set; }
            public bool Angehalten { get; set; }
        }

        static readonly Dictionary<string, SacraLauf> laeufe = new Dictionary<string, SacraLauf>();
        static readonly object riegel = new object();

        static string Notizdatei(string spiel) => Path.Combine(SacraQuelle.Lager, "lauf_" + Ablage.Kennung(spiel) + ".json");

        readonly Notiz n;
        readonly Process p;
        readonly SacraListe liste;
        volatile bool stopp;
        public LaufBefehl Befehl { get; }
        public string Version => n.Version;
        public LaufEnde Ende { get; private set; } = LaufEnde.Laeuft;
        public bool Laeuft => Ende == LaufEnde.Laeuft;

        public string Text { get; private set; } = "";
        public string Schluessel { get; private set; } = "";
        public List<string> Hinweise { get; } = new List<string>();
        public string Protokoll => n.Protokoll;
        public long Getan { get; private set; }
        public long Gesamt => n.Gesamt;
        public double Anteil => n.Gesamt <= 0 ? 0 : Math.Min(1, (double)Getan / n.Gesamt);
        public double JeSekunde { get; private set; }
        public string Lage { get; private set; } = "";
        public TimeSpan? Rest => JeSekunde > 1000 && Getan < Gesamt ? TimeSpan.FromSeconds((Gesamt - Getan) / JeSekunde) : (TimeSpan?)null;

        SacraLauf(Notiz notiz, Process prozess, SacraListe l)
        {
            n = notiz;
            p = prozess;
            liste = l;
            Befehl = (LaufBefehl)Enum.Parse(typeof(LaufBefehl), n.Befehl);
            Lage = p == null ? "" : Anfangstext();
        }

        bool nurGelesen = true;

        string Anfangstext() =>
            Befehl == LaufBefehl.Entfernen ? T.X("Das Spiel wird zurückgestellt …", "The game is being put back …")
            : n.Pruefen || n.Anfang > 0 && nurGelesen ? T.X("Vorhandene Dateien werden geprüft …", "Checking the files that are there …")
            : T.X("Der Einrichter lädt …", "The installer is downloading …");

        public static SacraLauf Von(string spiel)
        {
            if (spiel == null)
                return null;
            lock (riegel)
            {
                var k = Ablage.Kennung(spiel);
                if (laeufe.TryGetValue(k, out var l))
                    return l;
                var d = Notizdatei(spiel);
                if (!File.Exists(d))
                    return null;
                try
                {
                    var n = Js.Als<Notiz>(Dateien.TextLesen(d));
                    if (n?.Befehl == null || !Enum.IsDefined(typeof(LaufBefehl), n.Befehl) || n.Protokoll == null)
                    {
                        File.Delete(d);
                        return null;
                    }
                    var a = SacraQuelle.Bereit().FirstOrDefault(x => x.Version == n.Version);
                    var pr = Finden(n);
                    l = new SacraLauf(n, pr, a == null ? null : SacraQuelle.Inhalt(a));
                    laeufe[k] = l;
                    if (pr != null)
                        l.Beobachten();
                    else
                        l.Auswerten(null);
                    return l;
                }
                catch (Exception e)
                    when (e is IOException
                        || e is UnauthorizedAccessException
                        || e is ArgumentException
                        || e is InvalidOperationException
                        || e is FormatException
                    )
                {
                    return null;
                }
            }
        }

        public static void Vergessen(string spiel)
        {
            lock (riegel)
            {
                var k = Ablage.Kennung(spiel);
                if (laeufe.TryGetValue(k, out var l) && l.Laeuft)
                    return;
                laeufe.Remove(k);
                try
                {
                    File.Delete(Notizdatei(spiel));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
        }

        static Process Finden(Notiz n)
        {
            try
            {
                var p = Process.GetProcessById(n.Pid);
                if (!p.HasExited && Math.Abs(p.StartTime.Ticks - n.Start) < TimeSpan.TicksPerSecond)
                    return p;
                p.Dispose();
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is Win32Exception) { }
            return null;
        }

        public static bool AnderesFenster(string spiel)
        {
            var eigen = Von(spiel);
            foreach (var name in new[] { "SacraAncaria", "Sacra Ancaria" })
            foreach (var p in Process.GetProcessesByName(name))
                using (p)
                    if (eigen == null || !eigen.Laeuft || p.Id != eigen.n.Pid)
                        return true;
            return false;
        }

        public static SacraLauf Starten(string spiel, LaufBefehl was, SacraAusgabe ausgabe)
        {
            spiel = Dateien.Normal(spiel);
            Spiel.MussAusSein(spiel);
            lock (riegel)
            {
                var alt = Von(spiel);
                if (alt != null && alt.Laeuft)
                    throw new HinweisFehler(T.X("Der Einrichter läuft schon.", "The installer is already running."));
                if (AnderesFenster(spiel))
                    throw new HinweisFehler(
                        T.X(
                            "Sacra Ancaria ist gerade in einem eigenen Fenster offen. Schließ es zuerst.",
                            "Sacra Ancaria is open in a window of its own. Close it first."
                        )
                    );
                var exe = SacraQuelle.Exe(ausgabe);
                var liste = SacraQuelle.Inhalt(ausgabe);
                var stand = SacraStand.Lesen(spiel);
                Directory.CreateDirectory(SacraQuelle.Lager);
                var stamm = "einrichter_" + Ablage.Kennung(spiel) + "_";
                foreach (
                    var x in Directory
                        .GetFiles(SacraQuelle.Lager, stamm + "*.log")
                        .OrderByDescending(x => x, StringComparer.Ordinal)
                        .Skip(5)
                )
                    try
                    {
                        File.Delete(x);
                    }
                    catch (IOException) { }
                long modelle = Laenge(Path.Combine(spiel, "PAK", "models.pak"));
                var sprache = SacraStand.Spielsprache(spiel);
                var no = new Notiz
                {
                    Befehl = was.ToString(),
                    Spiel = spiel,
                    Protokoll = Path.Combine(SacraQuelle.Lager, stamm + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".log"),
                    Version = ausgabe.Version,
                    Gesamt = was == LaufBefehl.Entfernen ? 0 : (liste?.Summe(sprache) ?? SacraPruefung.DateienUngefaehr) + modelle,
                    Pruefen = stand.Eingebaut,
                };
                if (was == LaufBefehl.Aktualisieren)
                {
                    long neu = SacraPruefung.Zuladen(spiel, liste, sprache);
                    if (neu > 50000000 || SacraPruefung.ZuladenFuerTest != null)
                    {
                        no.Gesamt = neu;
                        no.NurNeues = true;
                    }
                }
                no.Anfang = stand.Phase == "installing" ? Notiert(stand, liste, sprache) : 0;
                var befehl =
                    was == LaufBefehl.Entfernen ? "--remove"
                    : was == LaufBefehl.Reparieren ? "--repair"
                    : "--install";
                Process p;
                if (was == LaufBefehl.Entfernen)
                    Spielartwerk.VorEntfernen(spiel);
                using (Umschalter.Allein(spiel))
                using (var fest = new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    using (var h = System.Security.Cryptography.SHA256.Create())
                        if (string.Concat(h.ComputeHash(fest).Select(b => b.ToString("x2"))) != ausgabe.Sha)
                            throw new HinweisFehler(
                                T.X(
                                    "Der Einrichter auf der Platte wurde verändert. Ich starte ihn nicht.",
                                    "The installer on the disk was changed. I will not start it."
                                )
                            );
                    try
                    {
                        p = Process.Start(
                            new ProcessStartInfo(
                                exe,
                                befehl + " --game \"" + spiel + "\" --lang " + sprache + " --log \"" + no.Protokoll + "\""
                            )
                            {
                                UseShellExecute = true,
                                WorkingDirectory = Path.GetDirectoryName(exe),
                            }
                        );
                    }
                    catch (Win32Exception e)
                    {
                        throw Startfehler(e);
                    }
                }
                if (p == null)
                    throw new HinweisFehler(T.X("Windows hat den Einrichter nicht gestartet.", "Windows did not start the installer."));
                try
                {
                    no.Pid = p.Id;
                    no.Start = p.StartTime.Ticks;
                }
                catch (Exception e) when (e is InvalidOperationException || e is Win32Exception) { }
                Dateien.Schreiben(Notizdatei(spiel), Js.Schreiben(no));
                var l = new SacraLauf(no, p, liste);
                laeufe[Ablage.Kennung(spiel)] = l;
                l.Beobachten();
                return l;
            }
        }

        public static void FensterOeffnen(string spiel, SacraAusgabe a)
        {
            if (Von(spiel)?.Laeuft == true)
                throw new HinweisFehler(
                    T.X("Der Einrichter arbeitet gerade. Warte, bis er fertig ist.", "The installer is working. Wait until it is done.")
                );
            try
            {
                Process
                    .Start(
                        new ProcessStartInfo(
                            SacraQuelle.Exe(a),
                            "--game \"" + Dateien.Normal(spiel) + "\" --lang " + SacraStand.Spielsprache(spiel)
                        )
                        {
                            UseShellExecute = true,
                        }
                    )
                    ?.Dispose();
            }
            catch (Win32Exception e)
            {
                throw Startfehler(e);
            }
        }

        public static HinweisFehler Startfehler(Win32Exception e) =>
            new HinweisFehler(
                e.NativeErrorCode == 1223
                        ? T.X(
                            "Windows hat den Start abgebrochen. Es wurde nichts verändert.",
                            "Windows canceled the start. Nothing was changed."
                        )
                    : e.NativeErrorCode == 4551 || e.NativeErrorCode == 1260
                        ? T.X(
                            "Windows lässt dieses Programm nicht zu, weil es keine bezahlte Signatur hat (Intelligente App-Steuerung). Es wurde nichts verändert. Den Schutz dafür auszuschalten empfehle ich nicht.",
                            "Windows does not allow this program because it has no paid signature (Smart App Control). Nothing was changed. I do not recommend turning that protection off."
                        )
                    : e.NativeErrorCode == 225 || e.NativeErrorCode == 226
                        ? T.X(
                            "Dein Virenschutz hat den Einrichter gestoppt. Es wurde nichts verändert. Frag auf der Projektseite nach, bevor du eine Ausnahme machst.",
                            "Your antivirus stopped the installer. Nothing was changed. Ask on the project page before you make an exception."
                        )
                    : T.X("Windows konnte den Einrichter nicht starten: ", "Windows could not start the installer: ") + e.Message,
                e
            );

        public void Anhalten()
        {
            if (!Laeuft || p == null || Befehl == LaufBefehl.Entfernen)
                return;
            stopp = true;
            n.Angehalten = true;
            try
            {
                Dateien.Schreiben(Notizdatei(n.Spiel), Js.Schreiben(n));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        static bool Abschiessbar(SacraStand s) => !s.Unlesbar && (s.Phase == null || s.Phase == "installing");

        [DllImport("kernel32.dll")]
        static extern uint SetThreadExecutionState(uint f);

        [StructLayout(LayoutKind.Sequential)]
        struct Zaehler
        {
            public ulong a,
                b,
                c,
                Gelesen,
                Geschrieben,
                d;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetProcessIoCounters(IntPtr h, out Zaehler z);

        void Beobachten()
        {
            try
            {
                var _ = p.Handle;
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException) { }
            new Thread(Schauen) { IsBackground = true, Name = "Einrichter" }.Start();
        }

        void Schauen()
        {
            SetThreadExecutionState(0x80000001);
            var uhr = Stopwatch.StartNew();
            var punkte = new Queue<KeyValuePair<double, long>>();
            try
            {
                while (!Vorbei(400))
                {
                    var s = SacraStand.Lesen(n.Spiel);
                    Fortschritt(s);
                    if (Vorbei(0))
                        break;
                    var t = uhr.Elapsed.TotalSeconds;
                    punkte.Enqueue(new KeyValuePair<double, long>(t, Getan));
                    while (punkte.Count > 2 && t - punkte.Peek().Key > 20)
                        punkte.Dequeue();
                    if (t > 4)
                        JeSekunde = Math.Max(0, (Getan - punkte.Peek().Value) / Math.Max(0.5, t - punkte.Peek().Key));
                    Sagen(s);
                    if (stopp && Abschiessbar(s))
                    {
                        try
                        {
                            p.Kill();
                            p.WaitForExit(10000);
                        }
                        catch (Exception e) when (e is Win32Exception || e is InvalidOperationException) { }
                        break;
                    }
                }
                int? code = null;
                try
                {
                    p.WaitForExit(10000);
                    code = p.ExitCode;
                }
                catch (Exception e) when (e is Win32Exception || e is InvalidOperationException) { }
                Auswerten(code);
            }
            catch (Exception e)
            {
                Text = e.Message;
                Ende = LaufEnde.Fehler;
            }
            finally
            {
                SetThreadExecutionState(0x80000000);
                p.Dispose();
            }
        }

        bool Vorbei(int ms)
        {
            try
            {
                return p.WaitForExit(ms);
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException)
            {
                Thread.Sleep(ms);
                return Finden(n) == null;
            }
        }

        static long Notiert(SacraStand s, SacraListe l, string sprache)
        {
            if (l == null)
                return 0;
            long g = 0;
            foreach (var t in l.Fuer(sprache))
            {
                if (s.Bloecke.TryGetValue(t.Pfad, out var b))
                    g += Math.Min(t.Groesse, b * l.Block);
                else if (t.Art == "data" && s.Dateien.Any(e => e.Pfad.Equals(t.Pfad, StringComparison.OrdinalIgnoreCase) && e.Sha == t.Sha))
                    g += t.Groesse;
            }
            return g;
        }

        bool zuKlein;

        void Fortschritt(SacraStand s)
        {
            if (Befehl == LaufBefehl.Entfernen)
                return;
            long g = n.Pruefen ? 0 : Notiert(s, liste, s.Sprache ?? SacraStand.Spielsprache(n.Spiel));
            try
            {
                if (GetProcessIoCounters(p.Handle, out var z))
                {
                    nurGelesen = z.Geschrieben < 1 << 20;
                    g = n.NurNeues ? (long)z.Geschrieben : Math.Max(g, n.Anfang + (long)z.Geschrieben + (n.Pruefen ? (long)z.Gelesen : 0));
                }
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException) { }
            if (n.NurNeues && liste != null && !s.Unlesbar && s.Phase == "installing" && (zuKlein || g > n.Gesamt * 1.02))
            {
                long offen = SacraPruefung.Offen(s, liste, s.Sprache ?? SacraStand.Spielsprache(n.Spiel));
                if (offen > 0)
                {
                    if (!zuKlein)
                    {
                        zuKlein = true;
                        Getan = 0;
                    }
                    n.Gesamt = g + offen;
                }
            }
            Getan = Math.Max(Getan, Math.Min(g, (long)(n.Gesamt * 0.995)));
        }

        static readonly Regex Zeile = new Regex(@"\A\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\s+(.*)\z");

        List<string> Zeilen()
        {
            try
            {
                using (var f = new FileStream(n.Protokoll, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(f, Encoding.UTF8))
                {
                    if (f.Length > 1 << 20)
                        f.Seek(-(1 << 20), SeekOrigin.End);
                    return r.ReadToEnd()
                        .Split('\n')
                        .Select(x => Zeile.Match(x.TrimEnd('\r')))
                        .Where(m => m.Success)
                        .Select(m => m.Groups[1].Value)
                        .ToList();
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return new List<string>();
            }
        }

        void Sagen(SacraStand s)
        {
            if (stopp)
            {
                Lage = T.X("Ich halte an …", "Stopping …");
                return;
            }
            var z = Zeilen().LastOrDefault() ?? "";
            if (Befehl == LaufBefehl.Entfernen)
                return;
            Lage =
                s.Phase == "switching"
                    ? T.X("Letzter Schritt: Die neuen Dateien kommen an ihren Platz …", "Last step: the new files are being put in place …")
                : z.StartsWith("download of ") && z.EndsWith(", again")
                    ? T.X(
                        "Die Verbindung hakt. Der Einrichter versucht es von allein weiter …",
                        "The connection is unsteady. The installer keeps trying by itself …"
                    )
                : Gesamt > 0 && Getan >= Gesamt * 0.96
                    ? T.X(
                        "Fast fertig: Dateien aus deinem Spiel werden vorbereitet …",
                        "Almost done: files from your game are being prepared …"
                    )
                : n.NurNeues ? T.X("Neues wird geladen, Vorhandenes nur geprüft …", "Downloading what is new, checking the rest …")
                : n.Pruefen ? T.X("Vorhandenes wird geprüft, Neues geladen …", "Checking what is there, downloading what is new …")
                : Anfangstext();
        }

        void Auswerten(int? code)
        {
            var z = Zeilen();
            var letzte = z.LastOrDefault(x => x.StartsWith("OK ") || x.StartsWith("NOT DONE: ")) ?? "";
            foreach (var h in z.Where(x => x.StartsWith("note ")).Select(x => x.Substring(5)).Distinct())
            {
                var t = Bemerkung(h);
                if (t != null)
                    Hinweise.Add(t);
            }
            var s = SacraStand.Lesen(n.Spiel);
            bool gut = letzte.StartsWith("OK ") && (code ?? 0) == 0 && (Befehl == LaufBefehl.Entfernen ? !s.Da : s.Eingebaut);
            if (gut)
            {
                if (Befehl == LaufBefehl.Entfernen)
                    try
                    {
                        Umschalter.NachEntfernen(n.Spiel);
                    }
                    catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
                    {
                        Hinweise.Add(e.Message);
                    }
                Getan = Gesamt;
                Text =
                    Befehl == LaufBefehl.Entfernen
                        ? T.X(
                            "Sacra Ancaria ist entfernt. Das Spiel ist wieder wie vorher.",
                            "Sacra Ancaria is removed. The game is as it was before."
                        )
                    : Befehl == LaufBefehl.Reparieren ? T.X("Geprüft und in Ordnung.", "Checked and in order.")
                    : T.X("Sacra Ancaria ", "Sacra Ancaria ")
                        + n.Version
                        + T.X(
                            " ist drin. Der erste Start dauert laut Autor etwa eine Minute länger.",
                            " is in. The author says the first start takes about a minute longer."
                        );
                Ende = LaufEnde.Fertig;
                return;
            }
            if (n.Angehalten && letzte == "")
            {
                Text = T.X(
                    "Angehalten. Was schon geladen ist, bleibt liegen. Dein Spiel läuft solange wie vorher.",
                    "Stopped. What was downloaded stays. Until then your game runs as before."
                );
                Ende = LaufEnde.Angehalten;
                return;
            }
            if (letzte.StartsWith("NOT DONE: "))
            {
                var m = Regex.Match(letzte, @"\ANOT DONE: (?:\[(\w+)\] )?(.*)\z");
                Schluessel = m.Groups[1].Value;
                Text = Uebersetzt(Schluessel) ?? T.X("Der Einrichter sagt: ", "The installer says: ") + Kurz(m.Groups[2].Value);
            }
            else
                Text = T.X(
                    "Der Einrichter wurde mittendrin beendet. Du kannst einfach fortsetzen.",
                    "The installer was ended in the middle. You can simply continue."
                );
            Ende = LaufEnde.Fehler;
        }

        static string Kurz(string s) => s.Length <= 300 ? s : s.Substring(0, 300) + "…";

        static long Laenge(string p)
        {
            var i = new FileInfo(p);
            return i.Exists ? i.Length : 0;
        }

        static string Bemerkung(string h) =>
            h == "new_skipped"
                ? T.X(
                    "Die neuen Tiere und volleren Städte wurden weggelassen, weil Dateien deines Spiels anders sind als erwartet. Die Welt wie früher geht.",
                    "The new animals and fuller towns were left out because files of your game are different than expected. The world as it used to be works."
                )
            : h.StartsWith("left_saves")
                ? T.X(
                    "Deine Spielstände mit den neuen Tieren sind noch da. Baust du Sacra Ancaria wieder ein, geht es dort weiter.",
                    "Your saves with the new animals are still there. If you install Sacra Ancaria again, you can go on there."
                )
            : h.StartsWith("left|")
                ? T.X("In diesem Ordner liegen noch fremde Dateien, er bleibt: ", "This folder still has files from others, it stays: ")
                    + h.Substring(5)
            : null;

        static string Uebersetzt(string k)
        {
            switch (k)
            {
                case "running":
                    return T.X(
                        "Zum Schluss muss das Spiel zu sein. Beende Sacred und klick auf Fortsetzen, das dauert dann nicht mehr lange.",
                        "The game must be closed for the last step. Quit Sacred and click Continue, it will not take long."
                    );
                case "no_space":
                    return T.X(
                        "Auf dem Laufwerk ist zu wenig Platz. Mach Platz und klick auf Fortsetzen.",
                        "There is not enough space on the drive. Free some space and click Continue."
                    );
                case "no_network":
                    return T.X(
                        "Die Verbindung ist abgebrochen. Was schon geladen ist, bleibt. Klick später auf Fortsetzen.",
                        "The connection was lost. What was downloaded stays. Click Continue later."
                    );
                case "not_online":
                    return T.X(
                        "Eine Datei gibt es auf der offiziellen Seite gerade nicht. Vielleicht kommt dort eben eine neue Ausgabe. Versuch es später noch einmal.",
                        "A file is not on the official site right now. Maybe a new release is on its way. Try again later."
                    );
                case "no_rights":
                    return T.X(
                        "Windows lässt den Einrichter nicht in den Spielordner schreiben. Öffne das Fenster von Sacra Ancaria, es fragt Windows einmal um Erlaubnis.",
                        "Windows does not let the installer write into the game folder. Open the window of Sacra Ancaria, it asks Windows for permission once."
                    );
                case "twice":
                    return T.X("Es läuft schon ein Einrichter für dieses Spiel.", "An installer is already running for this game.");
                case "unknown_exe":
                    return T.X(
                        "Diese Fassung von Sacred kennt der Einrichter nicht. Es wurde nichts verändert.",
                        "The installer does not know this version of Sacred. Nothing was changed."
                    );
                case "copy_changed":
                    return T.X(
                        "Eine Datei in „Sacra Ancaria - backup“ wurde verändert. Deshalb hat der Einrichter nichts entfernt.",
                        "A file in “Sacra Ancaria - backup” was changed. That is why the installer removed nothing."
                    );
                case "fat32":
                    return T.X(
                        "Dieses Laufwerk (FAT32) kann keine Dateien über 4 GB speichern.",
                        "This drive (FAT32) cannot store files over 4 GB."
                    );
                default:
                    return null;
            }
        }
    }
}
