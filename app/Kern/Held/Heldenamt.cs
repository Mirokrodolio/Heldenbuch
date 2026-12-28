using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Spielstand;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Held
{
    public static class Heldenamt
    {
        public static string Pfad(string spiel, string datei)
        {
            if (
                datei == null
                || datei != Path.GetFileName(datei)
                || !System.Text.RegularExpressions.Regex.IsMatch(datei, @"\A(?i:GAME\d+\.PAK|HERO\d+\.PAX)\z")
            )
                throw new LeseFehler(T.X("Das ist kein Spielstand: ", "This is not a save: ") + datei);
            return Path.Combine(Spielart.Ordner(spiel), datei);
        }

        public static Dictionary<string, object> Lesen(string spiel, string datei)
        {
            var roh = SacredDatei.Roh(Pfad(spiel, datei));
            var t = Heil(() => Tafel(new Heldenwerk(roh, spiel)));
            t["abdruck"] = Dateien.Sha(roh);
            return t;
        }

        static E Heil<E>(Func<E> tu)
        {
            try
            {
                return tu();
            }
            catch (Exception e)
                when (e is InvalidDataException
                    || e is EndOfStreamException
                    || e is ArgumentException
                    || e is IndexOutOfRangeException
                    || e is OverflowException
                    || e is KeyNotFoundException
                    || e is InvalidOperationException
                    || e is OutOfMemoryException
                )
            {
                throw SacredDatei.Kaputt(e);
            }
        }

        static readonly Dictionary<string, bool> geprueft = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        public static string Schaden(string spiel, string datei)
        {
            try
            {
                var i = new FileInfo(Pfad(spiel, datei));
                var k = i.FullName + "|" + i.Length + "|" + i.LastWriteTimeUtc.Ticks;
                bool kaputt;
                lock (geprueft)
                    if (geprueft.TryGetValue(k, out kaputt))
                        return kaputt ? SacredDatei.Kaputt().Message : null;
                try
                {
                    Lesen(spiel, datei);
                }
                catch (LeseFehler e)
                {
                    if (e.Message != SacredDatei.Kaputt().Message)
                        return null;
                    kaputt = true;
                }
                lock (geprueft)
                    geprueft[k] = kaputt;
                return kaputt ? SacredDatei.Kaputt().Message : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static Dictionary<string, object> Tafel(Heldenwerk h) =>
            new Dictionary<string, object>
            {
                ["held"] = h.IstHeld,
                ["name"] = h.Name,
                ["klasse"] = h.Klasse,
                ["stufe"] = h.Stufe,
                ["ep"] = h.Erfahrung,
                ["gold"] = h.Gold,
                ["attr"] = h.Attribute,
                ["portale"] = h.Portale,
                ["rucksack"] = h.Rucksack().Select(k => new[] { k.Nr, k.Typ, k.X, k.Y, k.B, k.H }).ToArray(),
                ["eigen"] = h.Eigenwerte(),
                ["schmuck"] = h.Schmuck(),
                ["faeh"] = h.Faehigkeiten.Select(k => new[] { k.Key, k.Value }).ToArray(),
                ["traegt"] = h.Traegt()
                    .ToDictionary(
                        k => k.Key,
                        k =>
                            (object)
                                new Dictionary<string, object>
                                {
                                    ["i"] = k.Value.Typ,
                                    ["nr"] = k.Value.Nr,
                                    ["s"] = k.Value.Schaden,
                                    ["r"] = k.Value.Wider,
                                    ["a"] = k.Value.Angriff,
                                    ["v"] = k.Value.Schutz,
                                }
                    ),
            };

        public static Dictionary<string, object> Speichern(string spiel, string datei, Heldwunsch w, bool laufend = false)
        {
            if (!laufend)
                Spiel.MussAusSein(spiel);
            var p = Pfad(spiel, datei);
            var roh = SacredDatei.Roh(p);
            if (w.Abdruck != null && w.Abdruck != Dateien.Sha(roh))
                return Veraltet(spiel, datei);
            var neu = Heil(() => Machen(roh, spiel, w));
            Sicherungen.Anlegen(spiel, "aendern", T.X("Vor dem Ändern von ", "Before changing ") + datei);
            if (!laufend)
                Spiel.MussAusSein(spiel);
            if (Dateien.Sha(SacredDatei.Roh(p)) != Dateien.Sha(roh))
                return Veraltet(spiel, datei);
            Dateien.Schreiben(p, neu);
            try
            {
                if (Directory.GetFiles(Sicherungen.Ordner, "*_aendern*.zip").Length > 20)
                    Sicherungen.Aufraeumen(spiel);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return Lesen(spiel, datei);
        }

        static Dictionary<string, object> Veraltet(string spiel, string datei)
        {
            var j = Lesen(spiel, datei);
            j["veraltet"] = true;
            return j;
        }

        public static byte[] Machen(byte[] alt, string spiel, Heldwunsch w)
        {
            var h = new Heldenwerk(alt, spiel);
            h.Aendern(w);
            var neu = h.Bauen();
            var q = new Heldenwerk(neu, spiel);
            var hat = q.Traegt();
            if (w.Traegt != null)
                foreach (var t in w.Traegt)
                    if ((hat.TryGetValue(t.Key, out var x) ? x.Typ : 0) != t.Value.Typ)
                        throw new LeseFehler(
                            T.X(
                                "Die Prüfung nach dem Ändern ist fehlgeschlagen. Es wurde nichts gespeichert.",
                                "The check after changing failed. Nothing was saved."
                            )
                        );
            if (q.Stufe != h.Stufe || q.Gold != h.Gold)
                throw new LeseFehler(
                    T.X(
                        "Die Prüfung nach dem Ändern ist fehlgeschlagen. Es wurde nichts gespeichert.",
                        "The check after changing failed. Nothing was saved."
                    )
                );
            Zaehlen(new Heldenwerk(alt, spiel), q, w.Weg ?? new int[0], h.Neue);
            return neu;
        }

        static void Zaehlen(Heldenwerk alt, Heldenwerk neu, int[] weg, List<int> neue)
        {
            var a = alt.Besitz();
            var b = neu.Besitz();
            bool gut =
                a.Keys.All(n => weg.Contains(n) || b.ContainsKey(n) && neu.Art(n) == alt.Art(n))
                && b.All(n => neue.Contains(n.Key) ? n.Value == 1 : a.TryGetValue(n.Key, out int k) && n.Value <= k)
                && neue.All(b.ContainsKey);
            if (!gut)
                throw new LeseFehler(
                    T.X(
                        "Beim Nachzählen fehlte ein Gegenstand oder war doppelt. Es wurde nichts gespeichert.",
                        "When counting again, an item was missing or there twice. Nothing was saved."
                    )
                );
        }
    }

    public sealed class HeldBefehl : IBefehl
    {
        public string Name => "held";
        public string Hilfe =>
            T.X(
                "held --spiel ORDNER --datei GAME04.PAK [--aendern JSON-DATEI [--nach DATEI]]  Held ansehen oder ändern",
                "held --spiel FOLDER --datei GAME04.PAK [--aendern JSON-FILE [--nach FILE]]  show or change a hero"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string N(string n)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
            var s = N("--spiel");
            var d = N("--datei");
            if (s == null || d == null)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            var w = N("--aendern");
            if (w == null)
            {
                aus.WriteLine(Js.Schreiben(Heldenamt.Lesen(s, d)));
                return 0;
            }
            var wunsch = Js.Als<Heldwunsch>(File.ReadAllText(w));
            var z = N("--nach");
            if (z == null)
            {
                aus.WriteLine(Js.Schreiben(Heldenamt.Speichern(s, d, wunsch)));
                return 0;
            }
            var neu = Heldenamt.Machen(SacredDatei.Roh(Heldenamt.Pfad(s, d)), s, wunsch);
            File.WriteAllBytes(z, neu);
            aus.WriteLine(Js.Schreiben(Heldenamt.Tafel(new Heldenwerk(neu, s))));
            return 0;
        }
    }
}
