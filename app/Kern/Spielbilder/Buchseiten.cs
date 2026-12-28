using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Buch;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Spielbilder
{
    public sealed class Buchseiten
    {
        public readonly string Paket,
            Ziel;
        static readonly string[] nurPaket =  { "bauplan.json", "paket.txt" },
            geholt =  { "tex", "bildchen" };

        public static string Offen;

        public Buchseiten(string paket, string ziel = null)
        {
            Paket = Path.GetFullPath(paket);
            Ziel = ziel ?? Path.Combine(Ablage.Einstellungen, "buchseiten");
        }

        public bool AllesDabei => File.Exists(Path.Combine(Paket, "alles.bin"));
        public string Ordner => AllesDabei ? Paket : Ziel;
        string Stand => Path.Combine(Ziel, "stand.txt");

        string[] Stempel()
        {
            var z = File.ReadAllLines(Path.Combine(Paket, "paket.txt"));
            return new[] { z[0], z[1] + "." + Bildholer.Fassung };
        }

        int Zahl() =>
            geholt.Sum(o => Directory.Exists(Path.Combine(Ziel, o)) ? Directory.EnumerateFiles(Path.Combine(Ziel, o)).Count() : 0);

        public bool Fertig()
        {
            if (AllesDabei)
                return true;
            try
            {
                if (!File.Exists(Stand))
                    return false;
                var s = File.ReadAllLines(Stand);
                var p = Stempel();
                if (
                    s.Length < 3
                    || s[1] != p[1]
                    || !File.Exists(Path.Combine(Ziel, "alles.bin"))
                    || !File.Exists(Path.Combine(Ziel, "alles.json"))
                    || Zahl().ToString() != s[2]
                )
                    return false;
                if (s[0] == p[0] && File.Exists(Path.Combine(Ziel, "index.html")))
                    return true;
                Kopieren();
                Abschluss();
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        IEnumerable<string> Paketdateien() =>
            Directory
                .EnumerateFiles(Paket, "*", SearchOption.AllDirectories)
                .Select(f => f.Substring(Paket.Length + 1))
                .Where(f => !nurPaket.Contains(f) && !f.StartsWith("roh\\") || f == "roh\\deckel.webp");

        void Kopieren()
        {
            Directory.CreateDirectory(Ziel);
            var neu = Paketdateien().ToList();
            var liste = Path.Combine(Ziel, "dateien.txt");
            if (File.Exists(liste))
                foreach (var f in File.ReadAllLines(liste).Except(neu))
                {
                    var z = Path.GetFullPath(Path.Combine(Ziel, f));
                    if (z.StartsWith(Path.GetFullPath(Ziel) + "\\", StringComparison.OrdinalIgnoreCase))
                        File.Delete(z);
                }
            foreach (var o in neu.Select(Path.GetDirectoryName).Distinct())
                Directory.CreateDirectory(Path.Combine(Ziel, o));
            Parallel.ForEach(neu, new ParallelOptions { MaxDegreeOfParallelism = 4 }, f =>
            {
                var z = Path.Combine(Ziel, f);
                if (File.Exists(z))
                    File.SetAttributes(z, FileAttributes.Normal);
                File.Copy(Path.Combine(Paket, f), z, true);
                File.SetAttributes(z, FileAttributes.Normal);
            });
            File.WriteAllLines(liste, neu);
        }

        public List<string> Holen(string spiel, Action<double> fort, CancellationToken halt)
        {
            if (File.Exists(Stand))
                File.Delete(Stand);
            Kopieren();
            foreach (var o in geholt)
            {
                var z = Path.Combine(Ziel, o);
                if (Directory.Exists(z))
                    foreach (var f in Directory.EnumerateFiles(z))
                        File.Delete(f);
            }
            var h = new Bildholer(spiel, Paket, Ziel, fort, halt);
            h.Los();
            return h.Fehlt;
        }

        public void Bildchen(int nr, byte[] b)
        {
            if (nr < 0 || nr > 99999 || b.Length < 16 || b.Length > 1 << 20 || b[0] != 'R' || b[1] != 'I' || b[8] != 'W' || b[9] != 'E')
                return;
            File.WriteAllBytes(Path.Combine(Ziel, "bildchen", nr + ".webp"), b);
        }

        public void Abschluss()
        {
            var p = Stempel();
            File.WriteAllLines(Stand, new[] { p[0], p[1], Zahl().ToString() });
        }
    }
}

namespace Ancaria.Kern.Buch
{
    using Ancaria.Kern.Spielbilder;

    public sealed partial class Buchdienst
    {
        public Buchseiten Seiten;
        public Action<string> Umziehen = o => { };
        public Action Einfach = () => { };
        readonly object einriegel = new object();
        CancellationTokenSource einhalt;
        Task einlauf;
        double einteil;
        string einfehler;

        object Einrichten(string tu, Dictionary<string, object> d)
        {
            if (Seiten == null)
                throw new HinweisFehler("?");
            switch (tu)
            {
                case "einricht":
                    return T1(
                        "spiel",
                        Spielordner,
                        "mangel",
                        Mangel(),
                        "teil",
                        Math.Round(einteil, 3),
                        "laeuft",
                        einlauf != null && !einlauf.IsCompleted,
                        "fehler",
                        einfehler,
                        "da",
                        einlauf != null && einlauf.IsCompleted && einfehler == null
                    );
                case "einrichtlos":
                    lock (einriegel)
                    {
                        if (Mangel() != null || einlauf != null && !einlauf.IsCompleted)
                            return null;
                        einfehler = null;
                        einteil = 0;
                        if (einhalt == null)
                        {
                            einhalt = new CancellationTokenSource();
                            aufraeumen.Add(() =>
                            {
                                einhalt.Cancel();
                                try
                                {
                                    einlauf?.Wait(3000);
                                }
                                catch (AggregateException) { }
                            });
                        }
                        var o = Spielordner;
                        einlauf = Task.Run(() =>
                        {
                            try
                            {
                                var weg = Seiten.Holen(o, x => einteil = x, einhalt.Token);
                                Buchordner = Seiten.Ziel;
                                Umziehen(Seiten.Ziel);
                                if (weg.Count > 0)
                                    try
                                    {
                                        File.WriteAllLines(Path.Combine(Seiten.Ziel, "fehlt.txt"), weg);
                                    }
                                    catch (IOException) { }
                            }
                            catch (OperationCanceledException)
                            {
                                einfehler = "";
                            }
                            catch (AggregateException e)
                                when (e.Flatten().InnerExceptions.Any(x => x is IOException || x is UnauthorizedAccessException))
                            {
                                einfehler = Dateigrund(
                                    e.Flatten().InnerExceptions.First(x => x is IOException || x is UnauthorizedAccessException)
                                );
                            }
                            catch (Exception e) when (e is IOException && !(e is InvalidDataException) || e is UnauthorizedAccessException)
                            {
                                einfehler = Dateigrund(e);
                            }
                            catch (Exception e)
                            {
                                einfehler =
                                    T.X(
                                        "Mit den Dateien in diesem Ordner komme ich nicht zurecht: ",
                                        "I cannot make sense of the files in this folder: "
                                    ) + (e.InnerException ?? e).Message;
                            }
                        });
                    }
                    return null;
                case "einrichtbild":
                    foreach (var x in L(d, "l"))
                    {
                        var p = ((System.Collections.IEnumerable)x).Cast<object>().ToArray();
                        Seiten.Bildchen(Convert.ToInt32(p[0]), Convert.FromBase64String((string)p[1]));
                    }
                    return null;
                case "einrichtfertig":
                    Seiten.Abschluss();
                    Buchseiten.Offen = Seiten.Ordner;
                    return Startseite;
                case "einrichteinfach":
                    Einfach();
                    return null;
                default:
                    throw new HinweisFehler("?");
            }
        }

        object Mangel()
        {
            var m = Spiel.Ordner(Spielordner) ? Bildholer.Mangel(Spielordner) : "ordner";
            return m;
        }
    }
}
