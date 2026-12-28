using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Spielbruecke
{
    public sealed class Wunsch
    {
        public const string Name = "wunsch.json";
        public const int Version = 1,
            HoechstensBytes = 32 * 1024,
            HoechstensIds = 100;
        public static readonly TimeSpan Gilt = TimeSpan.FromDays(14);
        public DateTime Zeit;
        public List<string> Einbauen = new List<string>(),
            Aktualisieren = new List<string>(),
            An = new List<string>(),
            Aus = new List<string>();
        public string Spielweise;
        public bool Leer => Einbauen.Count + Aktualisieren.Count + An.Count + Aus.Count == 0 && Spielweise == null;

        public static string Pfad(string modOrdner) => Path.Combine(modOrdner, Name);

        public static Wunsch Lesen(string modOrdner, DateTime jetzt, out string grund)
        {
            grund = null;
            var p = Pfad(modOrdner);
            var i = new FileInfo(p);
            if (!i.Exists)
                return null;
            if ((i.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0 || i.Length > HoechstensBytes)
            {
                grund = "groesse";
                return null;
            }
            try
            {
                return AusText(Dateien.TextLesen(p), jetzt, out grund);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new GesperrtFehler(
                    T.X(
                        "Deine Vormerkungen aus dem Spiel lassen sich gerade nicht lesen.",
                        "What you marked in the game cannot be read right now."
                    ),
                    e
                );
            }
        }

        public static Wunsch AusText(string text, DateTime jetzt, out string grund)
        {
            Dictionary<string, object> d;
            grund = null;
            try
            {
                d = Js.Lesen(text);
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
            {
                grund = "unlesbar";
                return null;
            }
            if (!(d.TryGetValue("art", out var a) && a is string s && s == "ancaria-wunsch") || Zahl(d, "version") != Version)
            {
                grund = "fremd";
                return null;
            }
            var z = Zahl(d, "zeit");
            if (z == null || z < 0 || z > 32503680000)
            {
                grund = "zeit";
                return null;
            }
            var w = new Wunsch { Zeit = Angebotsdatei.Null.AddSeconds(z.Value) };
            var alter = jetzt.ToUniversalTime() - w.Zeit;
            if (alter > Gilt)
            {
                grund = "abgelaufen";
                return null;
            }
            if (alter < TimeSpan.FromDays(-1))
            {
                grund = "zeit";
                return null;
            }
            List<string> L(string n) => d.Liste(n).Take(HoechstensIds).OfType<string>().Where(ModInfo.IdGut).Distinct().ToList();
            w.Einbauen = L("einbauen");
            w.Aktualisieren = L("aktualisieren");
            w.An = L("an");
            w.Aus = L("aus");
            if (d.TryGetValue("spielweise", out var v) && v is string t && ModInfo.IdGut(t))
                w.Spielweise = t;
            var beide = w.An.Intersect(w.Aus).ToList();
            w.An.RemoveAll(beide.Contains);
            w.Aus.RemoveAll(beide.Contains);
            return w;
        }

        static double? Zahl(Dictionary<string, object> d, string n) =>
            d.TryGetValue(n, out var v)
            && (v is int || v is long || v is decimal || v is double)
            && !(v is double x && (double.IsNaN(x) || double.IsInfinity(x)))
                ? Convert.ToDouble(v)
                : (double?)null;

        public static void Loeschen(string modOrdner)
        {
            var p = Pfad(modOrdner);
            if (File.Exists(p))
                File.Delete(p);
        }
    }
}
