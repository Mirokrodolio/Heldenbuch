using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public static class Selbst
    {
        public const string Projekt = "https://github.com/Mirokrodolio/Heldenbuch",
            Exe = "Ancaria-Zentrale.exe";
        const string Werk = ".neu",
            Liste = "dateien.txt";
        public static string Fassung => typeof(Selbst).Assembly.GetName().Version.ToString(3);

        public static string Frisch { get; private set; }

        public static Angebot Suchen(IHoler h, CancellationToken ct)
        {
            string url;
            try
            {
                url = h.Holen(Projekt + "/releases/latest", null, 4 << 20, ct).GetAwaiter().GetResult().EndUrl;
            }
            catch (NetzFehler e) when (e.Status == 404)
            {
                return null;
            }
            var m = Regex.Match(url ?? "", @"/releases/tag/([^/?#]+)\z");
            if (!m.Success)
                return null;
            var nr = Regex.Replace(Uri.UnescapeDataString(m.Groups[1].Value), @"\A[vV](?=\d)", "");
            if (!(Versionen.Vergleiche(nr, Fassung) > 0))
                return null;
            try
            {
                var a = new GitHub()
                    .Lesen(Projekt, null, h, ct)
                    .GetAwaiter()
                    .GetResult()
                    .Angebote.FirstOrDefault(x =>
                        x.DateiName != null
                        && Regex.IsMatch(x.DateiName, @"\AHeldenbuch-[\d.]+\.zip\z")
                        && Versionen.Vergleiche(x.Version, nr) == 0
                    );
                if (a != null)
                {
                    a.Version = nr;
                    return a;
                }
            }
            catch (HinweisFehler) { }
            return new Angebot
            {
                Version = nr,
                Seite = url,
                NurBrowser = true,
            };
        }

        public static Action Erneuern(string p, Angebot a, Holer h, Action<string, double> sagen, Action fest, CancellationToken ct)
        {
            p = Dateien.Normal(p);
            var w = Path.Combine(p, Werk);
            if (!File.Exists(Path.Combine(p, Exe)))
                throw new HinweisFehler(T.X("Ich finde meinen eigenen Ordner nicht.", "I cannot find my own folder."));
            try
            {
                Weg(w);
                Directory.CreateDirectory(w);
                File.SetAttributes(w, FileAttributes.Directory | FileAttributes.Hidden);
            }
            catch (UnauthorizedAccessException e)
            {
                throw new HinweisFehler(
                    T.X(
                        "In meinem eigenen Ordner darf ich nichts ändern. Lade die neue Fassung bitte selbst von der Seite: ",
                        "I am not allowed to change anything in my own folder. Please download the new version from the page yourself: "
                    ) + Projekt,
                    e
                );
            }
            bool gut = false;
            try
            {
                var zip = Path.Combine(w, "paket.zip");
                var neu = Path.Combine(w, "neu");
                var satz = T.X("Heldenbuch ", "Heldenbuch ") + a.Version + T.X(" wird geladen …", ": downloading …");
                sagen(satz, 0);
                var sha = h.Laden(a.PaketUrl, zip, 400L << 20, (n, soll) => sagen(satz, soll > 0 ? .8 * n / soll : -1), ct);
                if (!sha.Equals(a.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new HinweisFehler(
                        T.X("Die Datei ist beschädigt angekommen. Versuch es noch einmal.", "The file arrived damaged. Please try again.")
                    );
                List<string> namen;
                using (var z = new Archiv(zip))
                {
                    var e = z.Dateien.Where(x => x.Name.Split('/').Last() == Exe).ToList();
                    if (e.Count != 1 || e[0].Name.Split('/').Length > 2)
                        throw Falsch();
                    var wurzel = e[0].Name.Substring(0, e[0].Name.Length - Exe.Length);
                    var l = z.Unter(wurzel).ToList();
                    if (
                        l.Count != z.Dateien.Count
                        || l.All(x => x.Key != "buch/index.html")
                        || l.Any(x => x.Key.StartsWith(Werk + "/", StringComparison.OrdinalIgnoreCase))
                    )
                        throw Falsch();
                    for (int i = 0; i < l.Count; i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        z.Auspacken(l[i].Value, Path.Combine(neu, l[i].Key.Replace('/', '\\')));
                        if (i % 20 == 0)
                            sagen(T.X("Wird ausgepackt …", "Unpacking …"), .8 + .15 * i / l.Count);
                    }
                    namen = l.Select(x => x.Key).ToList();
                }
                if (Versionen.Vergleiche(AssemblyName.GetAssemblyName(Path.Combine(neu, Exe)).Version.ToString(3), a.Version) != 0)
                    throw Falsch();
                ct.ThrowIfCancellationRequested();
                fest();
                sagen(T.X("Einen Moment …", "One moment …"), .97);
                var zurueck = Tauschen(p, w, namen);
                gut = true;
                return zurueck;
            }
            finally
            {
                if (!gut)
                    try
                    {
                        Weg(w);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
        }

        static HinweisFehler Falsch() =>
            new HinweisFehler(
                T.X(
                    "Das Paket sieht nicht wie das Heldenbuch aus. Ich habe nichts geändert.",
                    "The package does not look like the Heldenbuch. I changed nothing."
                )
            );

        static Action Tauschen(string p, string w, List<string> namen)
        {
            string neu = Path.Combine(w, "neu"),
                alt = Path.Combine(w, "alt");
            string Ort(string o, string n) => Path.Combine(o, n.Replace('/', '\\'));
            var getan = new List<string[]>();
            void Hin(string von, string nach)
            {
                Dateien.Schritt?.Invoke("tauschen");
                Directory.CreateDirectory(Path.GetDirectoryName(nach));
                Dateien.Schieben(von, nach);
                getan.Add(new[] { von, nach });
            }
            void Zurueck()
            {
                for (int i = getan.Count - 1; i >= 0; i--)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(getan[i][0]));
                    Dateien.Schieben(getan[i][1], getan[i][0]);
                }
                getan.Clear();
            }
            var bisher = new List<string>();
            var liste = Path.Combine(p, Liste);
            if (File.Exists(liste))
                bisher = File.ReadAllLines(liste).Select(x => x.Trim()).Where(x => Archiv.NameSchlecht(x) == null).ToList();
            var hier = new HashSet<string>(namen, StringComparer.OrdinalIgnoreCase);
            try
            {
                Directory.CreateDirectory(alt);
                File.WriteAllLines(Path.Combine(w, "dazu.txt"), namen.Where(x => !File.Exists(Ort(p, x))));
                foreach (var n in bisher.Where(x => !hier.Contains(x) && File.Exists(Ort(p, x))))
                    Hin(Ort(p, n), Ort(alt, n));
                foreach (
                    var n in namen.OrderBy(x =>
                        x == Exe ? 2
                        : x.IndexOf('/') < 0 ? 1
                        : 0
                    )
                )
                {
                    string z = Ort(p, n),
                        q = Ort(neu, n);
                    if (File.Exists(z))
                    {
                        if (Gleich(z, q))
                        {
                            File.Delete(q);
                            continue;
                        }
                        Hin(z, Ort(alt, n));
                    }
                    Hin(q, z);
                }
            }
            catch
            {
                Zurueck();
                throw;
            }
            File.WriteAllText(Path.Combine(w, "fertig.txt"), AssemblyName.GetAssemblyName(Ort(p, Exe)).Version.ToString(3));
            return () =>
            {
                File.Delete(Path.Combine(w, "fertig.txt"));
                Zurueck();
            };
        }

        static bool Gleich(string a, string b)
        {
            var x = new FileInfo(a);
            var y = new FileInfo(b);
            return x.Length == y.Length && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
        }

        public static void Aufraeumen(string p)
        {
            var w = Path.Combine(Dateien.Normal(p), Werk);
            if (!Directory.Exists(w))
                return;
            string fertig = Path.Combine(w, "fertig.txt"),
                alt = Path.Combine(w, "alt");
            try
            {
                if (File.Exists(fertig))
                {
                    Frisch = File.ReadAllText(fertig).Trim();
                    Anmelden(p);
                }
                else if (Dateien.Alle(Path.Combine(w, "neu")).Any())
                {
                    string Ort(string n) => Path.Combine(Dateien.Normal(p), n.Replace('/', '\\'));
                    void Beiseite(string z)
                    {
                        if (!File.Exists(z))
                            return;
                        var h = Path.Combine(w, "halb", Guid.NewGuid().ToString("N"));
                        Directory.CreateDirectory(Path.GetDirectoryName(h));
                        File.Move(z, h);
                    }
                    var dazu = Path.Combine(w, "dazu.txt");
                    if (File.Exists(dazu) && Directory.Exists(alt))
                        foreach (var n in File.ReadAllLines(dazu).Where(x => Archiv.NameSchlecht(x) == null))
                            Beiseite(Ort(n));
                    foreach (var d in Dateien.Alle(alt).ToList())
                    {
                        Beiseite(Ort(d.Key));
                        File.Move(d.Value, Ort(d.Key));
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return;
            }
            if (File.Exists(fertig))
                try
                {
                    File.Delete(fertig);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            new Thread(() =>
            {
                for (int i = 0; i < 20; i++)
                    try
                    {
                        Weg(w);
                        return;
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                    {
                        Thread.Sleep(1000);
                    }
            })
            {
                IsBackground = true,
                Name = "Aufraeumen",
            }.Start();
        }

        static void Anmelden(string p)
        {
            try
            {
                using (
                    var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{7C2E1B64-9A5D-4F0B-8E37-51D0C6A4F2B9}_is1",
                        true
                    )
                )
                {
                    if (
                        k == null
                        || !Dateien
                            .Normal(k.GetValue("InstallLocation") as string ?? "?")
                            .Equals(Dateien.Normal(p), StringComparison.OrdinalIgnoreCase)
                    )
                        return;
                    k.SetValue("DisplayVersion", Fassung);
                    k.SetValue("DisplayName", "Heldenbuch " + Fassung);
                }
            }
            catch (Exception e)
                when (e is IOException
                    || e is UnauthorizedAccessException
                    || e is System.Security.SecurityException
                    || e is ArgumentException
                    || e is NotSupportedException
                ) { }
        }

        static void Weg(string w)
        {
            if (Directory.Exists(w))
                Directory.Delete(w, true);
        }
    }

    public sealed partial class Buchdienst
    {
        static Angebot buchneu;
        static DateTime buchgefragt;
        static bool frischgesagt;

        public string Programmordner = AppDomain.CurrentDomain.BaseDirectory;
        public Action<string> Neustarten = a =>
            Process.Start(new ProcessStartInfo(Assembly.GetEntryAssembly().Location, a) { UseShellExecute = false })?.Dispose();

        static void Selbstnetz(bool jetzt)
        {
            if (!jetzt && DateTime.UtcNow - buchgefragt < TimeSpan.FromHours(3))
                return;
            buchgefragt = DateTime.UtcNow;
            try
            {
                using (var c = new CancellationTokenSource(20000))
                    buchneu = Selbst.Suchen(new Holer(), c.Token);
            }
            catch (Exception e) when (e is HinweisFehler || e is OperationCanceledException) { }
        }

        static string Frischsatz()
        {
            if (Selbst.Frisch == null || frischgesagt)
                return null;
            frischgesagt = true;
            return T.X("Das Heldenbuch ist jetzt auf Fassung ", "The Heldenbuch is now on version ") + Selbst.Frisch + ".";
        }

        object Selbsterneuern(Arbeitsgang g)
        {
            if (buchneu == null)
            {
                g.Text = T.X("Ich sehe nach …", "Checking …");
                Selbstnetz(true);
            }
            var a = buchneu;
            if (a == null)
            {
                g.Meldung(T.X("Du hast schon die neueste Fassung.", "You already have the newest version."));
                return null;
            }
            bool kann = !a.NurBrowser && a.PaketUrl != null && a.Sha256 != null;
            var neues = (a.Aenderungen ?? "").Trim();
            if (neues.Length > 900)
                neues = neues.Substring(0, 900).TrimEnd() + " …";
            var text =
                T.X("Du hast ", "You have ")
                + Selbst.Fassung
                + T.X(". Deine Spielstände, Mods und Einstellungen bleiben.", ". Your saves, mods and settings stay.")
                + (neues == "" ? "" : "\n\n" + neues);
            var knoepfe = new List<string> { T.X("Später", "Later"), T.X("Auf GitHub ansehen", "View on GitHub") };
            if (kann)
                knoepfe.Add(T.X("Holen und neu öffnen", "Get it and reopen"));
            int n = g.Auswahl("Heldenbuch " + a.Version, text, knoepfe.ToArray());
            if (n == 0)
                return null;
            if (n == 1)
            {
                Oeffnen(a.Seite ?? Selbst.Projekt);
                return null;
            }
            if (Spielordner != null && Spiel.Laeuft(Spielordner))
                throw new HinweisFehler(
                    T.X("Beende erst Sacred. Danach hole ich die neue Fassung.", "Quit Sacred first. Then I get the new version.")
                );
            if (Beschaeftigt)
                throw new HinweisFehler(
                    T.X(
                        "Deine Partie mit Freunden oder die Karte auf dem Handy ist noch offen. Beende sie zuerst.",
                        "Your game with friends or the map on your phone is still open. Close it first."
                    )
                );
            var zurueck = Selbst.Erneuern(
                Programmordner,
                a,
                new Holer(),
                (t, x) =>
                {
                    g.Text = t;
                    g.Anteil = x;
                },
                () => g.Fest = true,
                g.Halt.Token
            );
            try
            {
                Neustarten(
                    string.Join(
                        " ",
                        Environment
                            .GetCommandLineArgs()
                            .Skip(1)
                            .Where(x => x != "--neustart")
                            .Concat(new[] { "--neustart" })
                            .Select(x => "\"" + x.TrimEnd('\\') + "\"")
                    )
                );
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException)
            {
                zurueck();
                throw new HinweisFehler(
                    T.X(
                        "Die neue Fassung ließ sich nicht starten. Es bleibt bei der alten.",
                        "The new version could not be started. The old one stays."
                    ),
                    e
                );
            }
            buchneu = null;
            Zumachen();
            return T1("neustart", true);
        }
    }
}
