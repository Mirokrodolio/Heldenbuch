using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Grafikwahl
{
    public sealed class SacraStand
    {
        public const string Lager = "Sacra Ancaria - backup",
            Aus = ".spento";

        public sealed class Eintrag
        {
            public string Pfad,
                Art,
                Sha,
                AltSha;
            public bool GabEs;
        }

        public bool Unlesbar,
            VonHand;
        public string Phase,
            Version,
            Sprache;
        public List<Eintrag> Dateien = new List<Eintrag>();
        public Dictionary<string, long> Bloecke = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        public bool Da => Phase != null || Unlesbar || VonHand;
        public bool Eingebaut => Phase == "installed";
        public bool Halb => Phase != null && !Eingebaut;

        public static string Spielsprache(string spiel)
        {
            var s = Lesen(spiel).Sprache;
            if (!string.IsNullOrEmpty(s))
                return s;
            s = Spiel.Ordner(spiel) ? Spiel.Info(spiel).Sprache : null;
            return string.IsNullOrEmpty(s)
                ? T.Deutsch
                    ? "de"
                    : "en"
                : s;
        }

        public static string Tagebuch(string spiel) => Path.Combine(spiel, Lager, "state.json");

        public static string Alt(string spiel, string datei) => Path.Combine(spiel, Lager, "old", datei);

        public Eintrag Schalter(string datei) =>
            Dateien.FirstOrDefault(e => e.Art == "switch" && e.Pfad.Equals(datei, StringComparison.OrdinalIgnoreCase));

        public static SacraStand Lesen(string spiel)
        {
            var s = new SacraStand();
            var p = Tagebuch(spiel);
            if (!File.Exists(p))
            {
                s.VonHand = File.Exists(Path.Combine(spiel, "remaster", "sacred_motore.ini"));
                return s;
            }
            for (int i = 0; ; i++)
                try
                {
                    var t = Js.Lesen(Klar(p));
                    s.Phase = t["phase"] as string;
                    s.Version = t.TryGetValue("version", out var v) ? v as string : null;
                    s.Sprache = t.TryGetValue("lang", out var sp) ? sp as string : null;
                    if (s.Phase == null)
                        throw new FormatException("phase");
                    foreach (var e in t.Liste("files").OfType<Dictionary<string, object>>())
                    {
                        string W(string n) => e.TryGetValue(n, out var x) ? x as string : null;
                        if (W("path") != null)
                            s.Dateien.Add(
                                new Eintrag
                                {
                                    Pfad = W("path"),
                                    Art = W("kind") ?? "",
                                    Sha = W("sha"),
                                    AltSha = W("oldSha"),
                                    GabEs = e.TryGetValue("had", out var h) && h is bool b && b,
                                }
                            );
                    }
                    if (t.Tafel("done") is Dictionary<string, object> d)
                        foreach (var x in d)
                            s.Bloecke[x.Key] = Convert.ToInt64(x.Value);
                    return s;
                }
                catch (FileNotFoundException)
                {
                    return s;
                }
                catch (DirectoryNotFoundException)
                {
                    return s;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    if (i >= 8)
                    {
                        s.Unlesbar = true;
                        return s;
                    }
                    System.Threading.Thread.Sleep(60);
                }
                catch (Exception e)
                    when (e is ArgumentException
                        || e is FormatException
                        || e is InvalidOperationException
                        || e is KeyNotFoundException
                        || e is InvalidCastException
                        || e is OverflowException
                    )
                {
                    s.Phase = null;
                    s.Unlesbar = true;
                    return s;
                }
        }

        static string Klar(string p)
        {
            using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var r = new StreamReader(f, Encoding.UTF8))
                return r.ReadToEnd();
        }
    }
}
