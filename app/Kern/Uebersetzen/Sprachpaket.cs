using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Uebersetzen
{
    public enum Zustand
    {
        Englisch,
        Deutsch,
        Veraltet,
        OhneTabelle,
    }

    public sealed class ModStand
    {
        public string Mod,
            Name,
            Version,
            TabelleVersion;
        public Zustand Zustand;
        public int Texte,
            InTabelle;
        public List<string> Fehlt = new List<string>(),
            Offen = new List<string>(),
            Fehler = new List<string>();
        public bool AndereVersion => TabelleVersion != null && Version != TabelleVersion;
    }

    public sealed class Sprachpaket
    {
        public const string Gear = "_gear";

        sealed class Datei
        {
            public string Mod,
                Name,
                Vorher,
                Nachher,
                Stempel,
                Zeit;
            public int Texte;
            public bool Luecke;
            public List<Paar> Paare = new List<Paar>(),
                Wahl = new List<Paar>();
            public List<CodeStelle> Code = new List<CodeStelle>();
            public List<string> Fehlt = new List<string>(),
                Offen = new List<string>();
        }

        readonly string _spiel,
            _ablage;
        readonly Dictionary<string, Tabelle> _tabellen;
        Dictionary<string, Datei> _stand = new Dictionary<string, Datei>(StringComparer.OrdinalIgnoreCase);
        static readonly UTF8Encoding Streng = new UTF8Encoding(false, true);

        public Sprachpaket(string spielordner, string tabellenordner = null)
        {
            _spiel = spielordner;
            _ablage = Path.Combine(spielordner, "Ancaria-Werkstatt", "sprache");
            _tabellen = Tabelle.LadeAlle(tabellenordner);
            LiesStand();
        }

        public string Ablage => _ablage;
        string Mods => Path.Combine(_spiel, "mods");

        static string Kennung(string mod, string datei) => mod + "/" + datei;

        string Pfad(string mod, string datei) =>
            mod == Gear ? Path.Combine(_spiel, "SacredGear.dll") : Path.Combine(Mods, mod, datei.Replace('/', '\\'));

        string Sicherung(string mod, string datei) => Path.Combine(_ablage, "sicherung", mod, datei.Replace('/', '\\'));

        public IEnumerable<string> ModNamen() =>
            !Directory.Exists(Mods)
                ? Enumerable.Empty<string>()
                : Directory
                    .GetDirectories(Mods)
                    .Where(o => File.Exists(Path.Combine(o, "mod.lua")))
                    .Select(Path.GetFileName)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase);

        public int Umgestellt(IEnumerable<string> nur = null)
        {
            var w = nur == null ? null : new HashSet<string>(nur, StringComparer.OrdinalIgnoreCase);
            return _stand.Values.Count(d => w == null || w.Contains(d.Mod));
        }

        public bool HatGear => File.Exists(Pfad(Gear, "")) && _tabellen.ContainsKey(Gear);

        public List<ModStand> Pruefe() => ModNamen().Select(PruefeMod).Concat(HatGear ? new[] { PruefeGear() } : new ModStand[0]).ToList();

        ModStand PruefeMod(string mod)
        {
            var r = new ModStand { Mod = mod, Name = mod };
            string kopf = "";
            try
            {
                kopf = Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(Mods, mod, "mod.lua")));
            }
            catch (Exception e)
            {
                r.Fehler.Add(e.Message);
            }
            foreach (var x in Zerleger.Finde("mod.lua", kopf))
            {
                if (x.Wo == "name=" && r.Name == mod)
                    r.Name = x.Text;
                if (x.Wo == "version=" && r.Version == null)
                    r.Version = x.Text;
            }
            Tabelle t;
            if (!_tabellen.TryGetValue(mod, out t))
            {
                r.Zustand = Zustand.OhneTabelle;
                return r;
            }
            r.TabelleVersion = t.Version;
            r.InTabelle = t.Anzahl;
            int deutsch = 0,
                alt = 0;
            foreach (var n in Dateien(mod, t))
            {
                Datei d;
                if (!_stand.TryGetValue(Kennung(mod, n), out d))
                    continue;
                if (Summe(Pfad(mod, n)) == d.Nachher)
                {
                    deutsch++;
                    r.Texte += d.Texte;
                    r.Fehlt.AddRange(d.Fehlt);
                    r.Offen.AddRange(d.Offen);
                    if (d.Stempel != t.Stempel)
                        alt++;
                }
                else
                    alt++;
            }
            r.Zustand =
                alt > 0 ? Zustand.Veraltet
                : deutsch > 0 ? Zustand.Deutsch
                : Zustand.Englisch;
            return r;
        }

        ModStand PruefeGear()
        {
            var t = _tabellen[Gear];
            var r = new ModStand
            {
                Mod = Gear,
                Name = T.X("Mod-Fenster im Spiel (F11)", "Mod window in the game (F11)"),
                TabelleVersion = t.Version,
                InTabelle = t.Anzahl,
            };
            var v = Path.Combine(_spiel, "SacredGear_version.txt");
            if (File.Exists(v))
                r.Version = File.ReadAllText(v).Trim();
            Datei d;
            if (!_stand.TryGetValue(Kennung(Gear, "SacredGear.dll"), out d))
                return r;
            bool gleich = Summe(Pfad(Gear, "")) == d.Nachher;
            r.Zustand = gleich && d.Stempel == t.Stempel ? Zustand.Deutsch : Zustand.Veraltet;
            if (gleich)
            {
                r.Texte = d.Texte;
                r.Fehlt.AddRange(d.Fehlt);
                r.Offen.AddRange(d.Offen);
            }
            return r;
        }

        IEnumerable<string> Dateien(string mod, Tabelle t)
        {
            var o = Path.Combine(Mods, mod);
            var l = t.Dateien.Keys.Where(n => File.Exists(Pfad(mod, n))).ToList();
            foreach (var f in Directory.GetFiles(o, "*.rml", SearchOption.AllDirectories))
                l.Add(Kurz(o, f));
            var quelle = string.Join(
                "\n",
                l.Where(n => n.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
                    .Select(n => Encoding.UTF8.GetString(File.ReadAllBytes(Pfad(mod, n))))
            );
            foreach (var f in Directory.GetFiles(o, "*.lua"))
            {
                var n = Path.GetFileNameWithoutExtension(f);
                if (
                    n != "selftest"
                    && (
                        quelle.Contains("require('" + n + "')")
                        || quelle.Contains("require(\"" + n + "\")")
                        || quelle.Contains("require '" + n + "'")
                    )
                )
                    l.Add(Kurz(o, f));
            }
            return l.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase);
        }

        static string Kurz(string o, string f) => f.Substring(o.Length).TrimStart('\\', '/').Replace('\\', '/');

        public List<ModStand> Anwenden(IEnumerable<string> nur = null, bool gear = false)
        {
            var wahl = nur == null ? null : new HashSet<string>(nur, StringComparer.OrdinalIgnoreCase);
            var fehler = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var mod in ModNamen())
            {
                Tabelle t;
                if ((wahl != null && !wahl.Contains(mod)) || !_tabellen.TryGetValue(mod, out t))
                    continue;
                var f = fehler[mod] = new List<string>();
                var offen = new List<Aenderung>();
                foreach (var n in Dateien(mod, t).ToList())
                    try
                    {
                        var m = UebersetzeDatei(mod, n, t, offen);
                        if (m != null)
                            f.Add(n + ": " + m);
                    }
                    catch (Exception e)
                    {
                        f.Add(n + ": " + e.Message);
                    }
                if (offen.Count == 0)
                    continue;

                SchreibeStand();
                bool zurueck = false;
                foreach (var x in offen)
                    try
                    {
                        Schreibe(x.Pfad, x.Neu);
                    }
                    catch (Exception e)
                    {
                        f.Add(x.Name + ": " + e.Message);
                        if (x.Alt == null)
                            _stand.Remove(Kennung(mod, x.Name));
                        else
                            _stand[Kennung(mod, x.Name)] = x.Alt;
                        zurueck = true;
                    }
                if (zurueck)
                    SchreibeStand();
            }
            if (gear && HatGear)
            {
                var f = fehler[Gear] = new List<string>();
                try
                {
                    var m = UebersetzeGear();
                    if (m != null)
                        f.Add(m);
                }
                catch (InvalidDataException)
                {
                    f.Add(
                        T.X(
                            "Diese SacredGear.dll hat einen anderen Aufbau. Sie bleibt, wie sie ist.",
                            "This SacredGear.dll is built differently. It stays as it is."
                        )
                    );
                }
                catch (Exception e)
                {
                    f.Add(InBenutzung(e));
                }
                SchreibeStand();
            }
            var r = Pruefe();
            foreach (var x in r)
            {
                List<string> f;
                if (fehler.TryGetValue(x.Mod, out f))
                    x.Fehler.AddRange(f);
            }
            return r;
        }

        sealed class Aenderung
        {
            public string Name,
                Pfad;
            public byte[] Neu;
            public Datei Alt;
        }

        string UebersetzeDatei(string mod, string n, Tabelle t, List<Aenderung> offen)
        {
            var pfad = Pfad(mod, n);
            var roh = File.ReadAllBytes(pfad);
            var summe = Tabelle.Pruefsumme(roh);
            Datei alt;
            _stand.TryGetValue(Kennung(mod, n), out alt);
            Dateitabelle dt;
            t.Dateien.TryGetValue(n, out dt);
            if (alt != null && alt.Nachher == summe)
            {
                if (alt.Stempel == t.Stempel)
                    return null;
                roh = Original(alt);
                if (roh == null)
                    return SicherungFehlt();
            }
            else if (alt != null && summe != alt.Vorher)
            {
                string s0;
                if (!Text(roh, out s0))
                    return NichtLesbar();
                var s1 = NochDeutsch(alt, s0);
                if (s1 != null)
                    roh = Bytes(roh, s1);
            }
            string s;
            if (!Text(roh, out s))
                return NichtLesbar();
            var vorher = Tabelle.Pruefsumme(roh);
            var e = Uebersetzer.Uebersetze(n, s, t, dt, dt != null && dt.Originale.Contains(vorher));
            if (e.Fehler != null)
                return e.Fehler;
            if (e.Anzahl == 0 && alt != null && alt.Nachher == summe)
            {
                Schreibe(pfad, roh);
                _stand.Remove(Kennung(mod, n));
                SchreibeStand();
                return null;
            }
            if (e.Anzahl == 0)
            {
                if (dt == null || dt.Texte.Count + dt.Code.Count == 0)
                    return null;
                return T.X("Kein Text passt mehr (andere Version des Mods).", "No text fits any more (another version of the mod).");
            }
            var neu = Bytes(roh, e.Inhalt);
            Schreibe(Sicherung(mod, n), roh);
            offen.Add(
                new Aenderung
                {
                    Name = n,
                    Pfad = pfad,
                    Neu = neu,
                    Alt = alt,
                }
            );
            _stand[Kennung(mod, n)] = new Datei
            {
                Mod = mod,
                Name = n,
                Vorher = vorher,
                Nachher = Tabelle.Pruefsumme(neu),
                Stempel = t.Stempel,
                Zeit = DateTime.Now.ToString("s"),
                Texte = e.Anzahl,
                Paare = e.Paare,
                Wahl = e.Wahl,
                Code = e.Code,
                Fehlt = e.Fehlt,
                Offen = e.Offen,
            };
            return null;
        }

        byte[] Original(Datei d)
        {
            var f = Sicherung(d.Mod, d.Name);
            if (!File.Exists(f))
                return null;
            var b = File.ReadAllBytes(f);
            return Tabelle.Pruefsumme(b) == d.Vorher ? b : null;
        }

        static string NochDeutsch(Datei d, string s)
        {
            int zahl;
            var e = Uebersetzer.Zurueck(d.Name, s, d.Paare, d.Wahl, d.Code, out zahl);
            return zahl > 0 && zahl * 2 >= d.Paare.Count(p => p.Deutsch != p.Englisch) + d.Wahl.Count + d.Code.Count ? e : null;
        }

        string UebersetzeGear()
        {
            var t = _tabellen[Gear];
            var pfad = Pfad(Gear, "");
            var id = Kennung(Gear, "SacredGear.dll");
            var roh = File.ReadAllBytes(pfad);
            var summe = Tabelle.Pruefsumme(roh);
            Datei alt;
            if (_stand.TryGetValue(id, out alt) && alt.Nachher == summe)
            {
                if (alt.Stempel == t.Stempel && !alt.Luecke)
                    return null;
                roh = Original(alt);
                if (roh == null)
                    return SicherungFehlt();
            }
            var neu = (byte[])roh.Clone();
            var teile = GearDll.Teile(neu);
            var d = new Datei
            {
                Mod = Gear,
                Name = "SacredGear.dll",
                Vorher = Tabelle.Pruefsumme(roh),
                Stempel = t.Stempel,
                Zeit = DateTime.Now.ToString("s"),
            };
            var fehler = new List<string>();
            foreach (var dt in t.Dateien.Values)
            {
                GearDll.Teil teil;
                bool lua = !dt.Name.EndsWith("_RML", StringComparison.Ordinal);
                var name = dt.Name + (lua ? ".lua" : ".rml");
                if (!teile.TryGetValue(dt.Name, out teil))
                {
                    d.Fehlt.Add(dt.Name);
                    continue;
                }
                var b = GearDll.Lies(neu, teil);
                string s;
                if (!Text(b, out s))
                {
                    fehler.Add(dt.Name + ": " + NichtLesbar());
                    continue;
                }
                var e = Uebersetzer.Uebersetze(name, s, t, dt, dt.Originale.Contains(Tabelle.Pruefsumme(b)));
                if (e.Fehler != null)
                {
                    fehler.Add(dt.Name + ": " + e.Fehler);
                    continue;
                }
                if (e.Anzahl == 0)
                {
                    d.Fehlt.Add(dt.Name);
                    continue;
                }
                var zuvor = (byte[])neu.Clone();
                if (!GearDll.Schreibe(neu, teil, e.Inhalt, lua))
                {
                    neu = zuvor;
                    teile = GearDll.Teile(neu);
                    fehler.Add(
                        dt.Name + ": " + T.X("Der deutsche Text passt nicht in den Platz.", "The German text does not fit in its place.")
                    );
                    continue;
                }
                d.Texte += e.Anzahl;
                d.Fehlt.AddRange(e.Fehlt);
            }
            d.Luecke = fehler.Count > 0;
            if (d.Texte > 0)
            {
                Schreibe(Sicherung(Gear, "SacredGear.dll"), roh);
                d.Nachher = Tabelle.Pruefsumme(neu);
                _stand[id] = d;
                SchreibeStand();
                try
                {
                    Schreibe(pfad, neu);
                }
                catch
                {
                    if (alt == null)
                        _stand.Remove(id);
                    else
                        _stand[id] = alt;
                    throw;
                }
            }
            return fehler.Count == 0 ? null : string.Join("\n", fehler);
        }

        public List<string> Zuruecknehmen(IEnumerable<string> nur = null)
        {
            var wahl = nur == null ? null : new HashSet<string>(nur, StringComparer.OrdinalIgnoreCase);
            var meldungen = new List<string>();
            foreach (var p in _stand.Where(p => wahl == null || wahl.Contains(p.Value.Mod)).ToList())
            {
                var d = p.Value;
                var pfad = Pfad(d.Mod, d.Name);
                var sich = Sicherung(d.Mod, d.Name);
                try
                {
                    if (File.Exists(pfad))
                    {
                        var roh = File.ReadAllBytes(pfad);
                        var summe = Tabelle.Pruefsumme(roh);
                        if (summe == d.Nachher)
                        {
                            var alt = Original(d) ?? AusPaaren(d, roh);
                            if (alt == null)
                            {
                                meldungen.Add(d.Mod + "/" + d.Name + ": " + SicherungFehlt());
                                continue;
                            }
                            Schreibe(pfad, alt);
                        }
                        else if (summe != d.Vorher && d.Mod != Gear)
                        {
                            string s;
                            if (Text(roh, out s))
                            {
                                var neu = NochDeutsch(d, s);
                                if (neu != null)
                                    Schreibe(pfad, Bytes(roh, neu));
                            }
                        }
                    }
                    if (File.Exists(sich))
                        File.Delete(sich);
                    _stand.Remove(p.Key);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    meldungen.Add(d.Mod + "/" + d.Name + ": " + (d.Mod == Gear ? InBenutzung(e) : e.Message));
                }
            }
            SchreibeStand();
            RaeumeAuf(Path.Combine(_ablage, "sicherung"));
            if (_stand.Count == 0)
            {
                RaeumeAuf(_ablage);
                RaeumeAuf(Path.GetDirectoryName(_ablage));
            }
            return meldungen;
        }

        static byte[] AusPaaren(Datei d, byte[] roh)
        {
            string s;
            int zahl;
            if (d.Mod == Gear || !Text(roh, out s))
                return null;
            var b = Bytes(roh, Uebersetzer.Zurueck(d.Name, s, d.Paare, d.Wahl, d.Code, out zahl));
            return Tabelle.Pruefsumme(b) == d.Vorher ? b : null;
        }

        static void RaeumeAuf(string o)
        {
            if (!Directory.Exists(o))
                return;
            foreach (var u in Directory.GetDirectories(o))
                RaeumeAuf(u);
            try
            {
                if (!Directory.EnumerateFileSystemEntries(o).Any())
                    Directory.Delete(o);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static string SicherungFehlt() =>
            T.X(
                "Die Sicherung fehlt oder ist beschädigt; die Datei bleibt, wie sie ist.",
                "The backup is missing or damaged; the file stays as it is."
            );

        static string InBenutzung(Exception e) =>
            T.X(
                "SacredGear.dll ist gerade in Benutzung. Beende das Spiel und versuche es noch einmal. ",
                "SacredGear.dll is in use. Quit the game and try again. "
            )
            + "("
            + e.Message.Trim()
            + ")";

        static string NichtLesbar() => T.X("Die Datei ist kein UTF-8-Text.", "The file is not UTF-8 text.");

        static string Summe(string f) => File.Exists(f) ? Tabelle.Pruefsumme(File.ReadAllBytes(f)) : "";

        static bool Bom(byte[] b) => b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF;

        static bool Text(byte[] b, out string s)
        {
            try
            {
                int v = Bom(b) ? 3 : 0;
                s = Streng.GetString(b, v, b.Length - v);
                return true;
            }
            catch (ArgumentException)
            {
                s = null;
                return false;
            }
        }

        static byte[] Bytes(byte[] vorbild, string s)
        {
            var t = Streng.GetBytes(s);
            return Bom(vorbild)
                ? new byte[] { 0xEF, 0xBB, 0xBF }
                    .Concat(t)
                    .ToArray()
                : t;
        }

        static void Schreibe(string f, byte[] b)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            var neu = f + ".neu";
            File.WriteAllBytes(neu, b);
            try
            {
                if (File.Exists(f))
                    File.Replace(neu, f, null);
                else
                    File.Move(neu, f);
            }
            catch
            {
                File.Delete(neu);
                throw;
            }
        }

        string StandDatei => Path.Combine(_ablage, "stand.json");

        void LiesStand()
        {
            List<Datei> l = null;
            if (File.Exists(StandDatei))
                try
                {
                    l = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<List<Datei>>(
                        File.ReadAllText(StandDatei, Encoding.UTF8)
                    );
                }
                catch (Exception e) when (e is ArgumentException || e is InvalidOperationException) { }
            if (l != null)
            {
                foreach (var d in l)
                    _stand[Kennung(d.Mod, d.Name)] = d;
                return;
            }

            var s = Path.Combine(_ablage, "sicherung");
            if (!Directory.Exists(s))
                return;
            foreach (var f in Directory.GetFiles(s, "*", SearchOption.AllDirectories))
            {
                var k = Kurz(s, f);
                int i = k.IndexOf('/');
                Tabelle t;
                if (i < 0 || !_tabellen.TryGetValue(k.Substring(0, i), out t))
                    continue;
                var mod = k.Substring(0, i);
                var n = k.Substring(i + 1);
                if (mod == Gear && !HatGear || !File.Exists(Pfad(mod, n)))
                    continue;
                var roh = File.ReadAllBytes(f);
                var jetzt = Summe(Pfad(mod, n));
                var d = new Datei
                {
                    Mod = mod,
                    Name = n,
                    Vorher = Tabelle.Pruefsumme(roh),
                    Nachher = jetzt,
                    Stempel = "",
                    Zeit = "",
                };
                if (jetzt == d.Vorher)
                    continue;
                if (mod == Gear)
                {
                    if (!GearDll.NurTexteAnders(roh, File.ReadAllBytes(Pfad(mod, n))))
                        continue;
                }
                else
                {
                    string x;
                    if (!Text(roh, out x))
                        continue;
                    Dateitabelle dt;
                    t.Dateien.TryGetValue(n, out dt);
                    var e = Uebersetzer.Uebersetze(n, x, t, dt, dt != null && dt.Originale.Contains(d.Vorher));
                    if (e.Fehler != null || Tabelle.Pruefsumme(Bytes(roh, e.Inhalt)) != jetzt)
                        continue;
                    d.Stempel = t.Stempel;
                    d.Texte = e.Anzahl;
                    d.Paare = e.Paare;
                    d.Wahl = e.Wahl;
                    d.Code = e.Code;
                    d.Fehlt = e.Fehlt;
                    d.Offen = e.Offen;
                }
                _stand[Kennung(mod, n)] = d;
            }
        }

        void SchreibeStand()
        {
            if (_stand.Count > 0)
                Schreibe(
                    StandDatei,
                    new UTF8Encoding(false).GetBytes(
                        new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(_stand.Values.ToList())
                    )
                );
            else
            {
                if (File.Exists(StandDatei))
                    File.Delete(StandDatei);
                RaeumeAuf(_ablage);
            }
        }
    }
}
