using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Grafikwahl
{
    public static class Modlader
    {
        const string Dll = "ddraw.dll",
            Gear = "SacredGear.dll",
            Kennzeichen = "AncariaLader",
            Bote = "ancaria-start";
        static byte[] inhalt;

        static string P(string spiel) => Path.Combine(spiel, Dll);

        public static byte[] Inhalt
        {
            get
            {
                if (inhalt == null)
                    using (var s = typeof(Modlader).Assembly.GetManifestResourceStream("lader/ddraw.dll"))
                    using (var m = new MemoryStream())
                    {
                        s.CopyTo(m);
                        inhalt = m.ToArray();
                    }
                return inhalt;
            }
        }

        public static bool Ist(string datei)
        {
            try
            {
                return File.Exists(datei) && FileVersionInfo.GetVersionInfo(datei).InternalName == Kennzeichen;
            }
            catch (FileNotFoundException)
            {
                return false;
            }
        }

        public static bool Drin(string spiel) => Ist(P(spiel));

        public static bool Frei(string spiel) => !File.Exists(P(spiel)) || Drin(spiel);

        public static bool Gebraucht(string spiel)
        {
            if (!File.Exists(Path.Combine(spiel, Gear)))
                return false;
            var da = ModListe.VomSpiel(spiel).Where(m => m.Id != Bote).ToList();
            try
            {
                return GearZustand.Lesen(spiel).Angeschaltet(da).Count > 0;
            }
            catch (GesperrtFehler)
            {
                return true;
            }
            catch (HinweisFehler)
            {
                return true;
            }
        }

        public static string Abgleichen(string spiel)
        {
            try
            {
                if (!Spiel.Ordner(spiel) || !Frei(spiel) || SacraLauf.Von(spiel)?.Laeuft == true)
                    return null;
                bool Fertig(out bool soll)
                {
                    soll = false;
                    var l = Umschalter.Lesen(spiel);
                    if (l.Aktiv != Bildart.Original || l.Sacra.Phase == "switching" || l.Sacra.Phase == "removing")
                        return true;
                    soll = Gebraucht(spiel);
                    return soll ? l.Lader && Umschalter.Sha(P(spiel)) == Dateien.Sha(Inhalt) : !l.Lader;
                }
                if (Fertig(out _) || Spiel.Laeuft(spiel))
                    return null;
                using (Umschalter.Allein(spiel))
                {
                    if (Fertig(out bool soll))
                        return null;
                    if (soll)
                        Dateien.Schreiben(P(spiel), Inhalt);
                    else
                        Nehmen(spiel);
                    return null;
                }
            }
            catch (UnauthorizedAccessException)
            {
                return T.X(
                    "Windows lässt mich im Spielordner nichts ändern.",
                    "Windows does not let me change anything in the game folder."
                );
            }
            catch (IOException e)
            {
                return (e.HResult & 0xFFFF) == 225
                    ? T.X(
                        "Der Virenschutz hat die Datei ddraw.dll weggenommen, die deine Mods lädt.",
                        "The virus scanner took the file ddraw.dll that loads your mods."
                    )
                    : T.X(
                        "Die Datei ddraw.dll im Spielordner ist gerade gesperrt.",
                        "The file ddraw.dll in the game folder is locked right now."
                    );
            }
            catch (HinweisFehler e)
            {
                return e.Message;
            }
        }

        static void Nehmen(string spiel)
        {
            var p = P(spiel);
            if (!Ist(p))
                return;
            Dateien.Schritt?.Invoke("loeschen");
            var a = File.GetAttributes(p);
            if ((a & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(p, a & ~FileAttributes.ReadOnly);
            File.Delete(p);
        }

        public static void Weg(string spiel)
        {
            if (!Drin(spiel))
                return;
            using (Umschalter.Allein(spiel))
                Nehmen(spiel);
        }

        public static IDisposable Pause(string spiel)
        {
            Weg(spiel);
            return new Wieder { Spiel = spiel };
        }

        sealed class Wieder : IDisposable
        {
            public string Spiel;

            public void Dispose()
            {
                var s = Spiel;
                Spiel = null;
                if (s != null)
                    Abgleichen(s);
            }
        }
    }
}
