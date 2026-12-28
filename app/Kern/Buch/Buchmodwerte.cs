using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        static string Halb(string s) => Ancaria.Kern.Werkbank.Veroeffentlicher.Haelfte(s, T.Deutsch) ?? "";

        ModInfo Modmitwerten(string id, out List<LuaTafel> felder)
        {
            var m = Mods().FirstOrDefault(x => x.Id == id && !x.Kaputt)
                ?? throw new HinweisFehler(T.X("Diesen Mod gibt es nicht mehr.", "This mod no longer exists."));
            var t = LuaTafel.Lesen(Dateien.TextLesen(Path.Combine(m.Pfad, "mod.lua")));
            felder =
                t.Felder.TryGetValue("settings", out var s) && s is LuaTafel st
                    ? st.Liste.OfType<LuaTafel>().Take(LuaTafel.Hoechstens).Where(x => Kennunggut(x.Text("id"))).ToList()
                    : new List<LuaTafel>();
            return m;
        }

        static bool Kennunggut(string s) =>
            s != null && s.Length <= 100 && System.Text.RegularExpressions.Regex.IsMatch(s, @"\A[A-Za-z0-9_.-]+\z");

        static double Zahlwert(object o, double sonst)
        {
            if (o == null || o is string || o is bool || o is LuaTafel)
                return sonst;
            try
            {
                return Convert.ToDouble(o, CultureInfo.InvariantCulture);
            }
            catch (Exception e) when (e is FormatException || e is InvalidCastException)
            {
                return sonst;
            }
        }

        static object Teil(LuaTafel f, string n) => f.Felder.TryGetValue(n, out var v) ? v : null;

        static double Unten(LuaTafel f) => Zahlwert(Teil(f, "min"), 0);

        static double Oben(LuaTafel f) => Zahlwert(Teil(f, "max"), 100);

        static double Schritt(LuaTafel f)
        {
            double s = Zahlwert(Teil(f, "step"), 1);
            return s > 0 ? s : 1;
        }

        static int Laenge(LuaTafel f)
        {
            double l = Zahlwert(Teil(f, "max_length"), 0);
            return l >= 1 ? (int)Math.Min(l, 100000) : 120;
        }

        static List<object> Auswahl(LuaTafel f) =>
            Teil(f, "choices") is LuaTafel c
                ? c.Liste.Select(q => q is LuaTafel p ? Teil(p, "value") : q).Where(q => q is string || q is double).ToList()
                : new List<object>();

        static object Gilt(LuaTafel f, object w)
        {
            switch (f.Text("type") ?? "bool")
            {
                case "bool":
                    return w as bool?;
                case "number":
                {
                    double u = Unten(f),
                        o = Oben(f),
                        s = Schritt(f),
                        z = Zahlwert(w, double.NaN);
                    if (double.IsNaN(z))
                        return null;
                    z = Math.Max(u, Math.Min(o, z));
                    z = Math.Max(u, Math.Min(o, u + Math.Floor((z - u) / s + 0.5) * s));
                    z = double.Parse(z.ToString("G10", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                    return z == Math.Floor(z) && Math.Abs(z) < 1e9 ? (int)z : (object)z;
                }
                case "choice":
                {
                    var t =
                        w == null
                            ? null
                            : Auswahl(f)
                                .FirstOrDefault(q =>
                                    Convert.ToString(q, CultureInfo.InvariantCulture) == Convert.ToString(w, CultureInfo.InvariantCulture)
                                );
                    return t is double n && n == Math.Floor(n) && Math.Abs(n) < 1e9 ? (int)n : t;
                }
                case "text":
                    return w is string x && Encoding.UTF8.GetByteCount(x) <= Laenge(f) ? x : null;
            }
            return null;
        }

        static object Vorgabe(LuaTafel f) =>
            Gilt(f, Teil(f, "default"))
            ?? (
                f.Text("type") == "number" ? Gilt(f, Unten(f))
                : f.Text("type") == "choice" ? Gilt(f, Auswahl(f).FirstOrDefault())
                : f.Text("type") == "text" ? ""
                : f.Text("type") == "color" ? null
                : (object)false
            );

        void Modwertwerkzeuge()
        {
            werkzeuge["modwerte"] = d =>
            {
                var m = Modmitwerten(S(d, "id"), out var felder);
                var jetzt = GearZustand.Lesen(O).Einstellungen(m.Id);
                return T1(
                    "id",
                    m.Id,
                    "n",
                    ModTexte.Name(m.Id) ?? Halb(m.Name),
                    "laeuft",
                    Spiel.Laeuft(O),
                    "mehr",
                    m.EinstellungenUnklar,
                    "felder",
                    felder
                        .Select(x =>
                        {
                            var id = x.Text("id");
                            var art = x.Text("type") ?? "bool";
                            var vor = Vorgabe(x);
                            bool zahl = art == "number";
                            return T1(
                                "id",
                                id,
                                "art",
                                art,
                                "gr",
                                Halb(Teil(x, "section") as string),
                                "n",
                                Halb(x.Text("label") ?? id),
                                "h",
                                Halb(x.Text("tooltip")),
                                "w",
                                (jetzt.TryGetValue(id, out var j) ? Gilt(x, j) : null) ?? vor,
                                "vor",
                                vor,
                                "min",
                                zahl ? Unten(x) : (object)null,
                                "max",
                                zahl ? Oben(x) : (object)null,
                                "schritt",
                                zahl ? Schritt(x) : (object)null,
                                "laenge",
                                Laenge(x),
                                "wahl",
                                Teil(x, "choices") is LuaTafel c
                                    ? c
                                        .Liste.Take(LuaTafel.Hoechstens)
                                        .Select(q =>
                                            q is LuaTafel p
                                                ? T1(
                                                    "w",
                                                    Teil(p, "value") is LuaTafel ? null : Teil(p, "value"),
                                                    "n",
                                                    Halb(p.Text("label") ?? p.Text("value"))
                                                )
                                                : T1("w", q, "n", Convert.ToString(q, CultureInfo.InvariantCulture))
                                        )
                                        .ToArray()
                                    : null
                            );
                        })
                        .ToArray()
                );
            };
            werkzeuge["modwertesetzen"] = d =>
            {
                var o = O;
                Spiel.MussAusSein(o);
                var m = Modmitwerten(S(d, "id"), out var felder);
                var neu = d.TryGetValue("werte", out var x0) ? x0 as Dictionary<string, object> : null;
                if (neu == null)
                    return null;
                var z = GearZustand.Lesen(o);
                var s = new Dictionary<string, object>(z.Einstellungen(m.Id));
                foreach (var f in felder)
                {
                    var id = f.Text("id");
                    if (!neu.TryGetValue(id, out var w))
                        continue;
                    if (w == null)
                    {
                        s.Remove(id);
                        continue;
                    }
                    if (f.Text("type") == "color")
                        continue;
                    s[id] = Gilt(f, w)
                        ?? throw new HinweisFehler(
                            Halb(f.Text("label") ?? id)
                                + (
                                    f.Text("type") == "text"
                                        ? T.X(
                                            ": Das ist zu lang fürs Spiel. Gespeichert ist noch nichts.",
                                            ": This is too long for the game. Nothing has been saved yet."
                                        )
                                        : T.X(
                                            ": Das kann das Spiel nicht lesen. Gespeichert ist noch nichts.",
                                            ": The game cannot read this. Nothing has been saved yet."
                                        )
                                )
                        );
                }
                z.EinstellungenSetzen(m.Id, s);
                z.Schreiben(o);
                return werkzeuge["modwerte"](d);
            };
        }
    }
}
