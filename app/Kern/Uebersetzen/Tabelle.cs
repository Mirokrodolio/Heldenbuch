using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Uebersetzen
{
    public sealed class Eintrag
    {
        public string Schluessel,
            Anfang,
            Deutsch;
        public string[] Wo = new string[0];
        public bool Nur;
        public bool Alt;
        public bool Wahl;
        public string Datei;
    }

    public sealed class CodeStelle
    {
        public string Suche,
            Ersetze;
    }

    public sealed class Dateitabelle
    {
        public string Name;
        public HashSet<string> Originale = new HashSet<string>();
        public List<Eintrag> Texte = new List<Eintrag>();
        public List<CodeStelle> Code = new List<CodeStelle>();
        public ILookup<string, Eintrag> NachSchluessel;
    }

    public sealed class Tabelle
    {
        public string Mod,
            Version,
            Stempel;
        public Dictionary<string, Dateitabelle> Dateien = new Dictionary<string, Dateitabelle>(StringComparer.OrdinalIgnoreCase);
        public ILookup<string, Eintrag> Alle;
        public HashSet<string> Gleich = new HashSet<string>();
        public int Anzahl => Dateien.Values.Sum(d => d.Texte.Count(e => !e.Alt));

        public static Tabelle Lies(string json)
        {
            var w = (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json);
            var t = new Tabelle
            {
                Mod = (string)w["mod"],
                Version = (string)w["version"],
                Stempel = Pruefsumme(Encoding.UTF8.GetBytes(json)).Substring(0, 12),
            };
            foreach (var g in Liste(w, "gleich"))
                t.Gleich.Add((string)g);
            foreach (var p in (Dictionary<string, object>)w["dateien"])
            {
                var v = (Dictionary<string, object>)p.Value;
                var d = new Dateitabelle { Name = p.Key };
                foreach (var s in Liste(v, "sha256"))
                    d.Originale.Add((string)s);
                foreach (Dictionary<string, object> c in Liste(v, "code"))
                    d.Code.Add(new CodeStelle { Suche = (string)c["suche"], Ersetze = (string)c["ersetze"] });
                foreach (Dictionary<string, object> e in Liste(v, "texte"))
                    d.Texte.Add(
                        new Eintrag
                        {
                            Schluessel = (string)e["k"],
                            Anfang = (string)e["en"],
                            Deutsch = (string)e["de"],
                            Wo = Liste(e, "wo").Cast<string>().ToArray(),
                            Nur = e.ContainsKey("nur"),
                            Wahl = e.ContainsKey("wahl"),
                            Alt = e.ContainsKey("alt"),
                            Datei = p.Key,
                        }
                    );
                d.NachSchluessel = d.Texte.ToLookup(e => e.Schluessel);
                t.Dateien[p.Key] = d;
            }
            t.Alle = t.Dateien.Values.SelectMany(d => d.Texte).ToLookup(e => e.Schluessel);
            return t;
        }

        static IEnumerable<object> Liste(Dictionary<string, object> v, string n)
        {
            object o;
            return v.TryGetValue(n, out o) && o is IEnumerable l ? l.Cast<object>() : Enumerable.Empty<object>();
        }

        public static Dictionary<string, Tabelle> LadeAlle(string ordner = null)
        {
            var r = new Dictionary<string, Tabelle>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(ordner))
            {
                foreach (var f in Directory.GetFiles(ordner, "*.json"))
                {
                    var t = Lies(File.ReadAllText(f, Encoding.UTF8));
                    r[t.Mod] = t;
                }
                return r;
            }
            var a = typeof(Tabelle).Assembly;
            foreach (var n in a.GetManifestResourceNames().Where(n => n.StartsWith("uebersetzung/de/", StringComparison.Ordinal)))
                using (var l = new StreamReader(a.GetManifestResourceStream(n), Encoding.UTF8))
                {
                    var t = Lies(l.ReadToEnd());
                    r[t.Mod] = t;
                }
            return r;
        }

        public static string Pruefsumme(byte[] b)
        {
            using (var s = SHA256.Create())
                return string.Concat(s.ComputeHash(b).Select(x => x.ToString("x2")));
        }

        public static string Kurz(string text) => Pruefsumme(Encoding.UTF8.GetBytes(text)).Substring(0, 12);
    }
}
