using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Ancaria.Kern.Packer
{
    public sealed class Satzpak
    {
        public readonly string Datei,
            Kennung;
        public readonly int Groesse,
            Schluessel;
        public readonly bool LetzterGilt;

        Satzpak(string d, string k, int g, int s, bool l)
        {
            Datei = d;
            Kennung = k;
            Groesse = g;
            Schluessel = s;
            LetzterGilt = l;
        }

        public static readonly Satzpak Waffen = new Satzpak("PAK\\Weapon.pak", "WPN", 0x102, 0x80, false),
            Kreaturen = new Satzpak("PAK\\Creature.pak", "CIF", 0x56, 0, true);

        public SortedDictionary<uint, byte[]> Lies(byte[] d)
        {
            if (d.Length < 0x100 || Encoding.ASCII.GetString(d, 0, 3) != Kennung)
                throw new InvalidDataException(Datei + T.X(" ist keine gültige Datei", " is not a valid file"));
            var r = new SortedDictionary<uint, byte[]>();
            long n = Bin.U32(d, 4);
            if (0x100 + n * Groesse > d.Length)
                throw new InvalidDataException(Datei + T.X(" ist abgeschnitten", " is cut short"));
            for (int i = 0; i < n; i++)
            {
                var s = Bin.Teil(d, 0x100 + (long)i * Groesse, Groesse);
                var t = Bin.U32(s, Schluessel);
                if (LetzterGilt || !r.ContainsKey(t))
                    r[t] = s;
            }
            return r;
        }

        public byte[] Schreibe(byte[] kopf, IEnumerable<byte[]> saetze)
        {
            var l = saetze.ToList();
            var k = Bin.Teil(kopf, 0, 0x100);
            Bin.Setze32(k, 4, (uint)l.Count);
            var w = new Schreiber().Bytes(k);
            foreach (var s in l)
                w.Bytes(s);
            return w.Fertig();
        }
    }

    public static class Verzeichnispak
    {
        public struct Eintrag
        {
            public uint Art,
                Ort,
                Groesse;
        }

        public static Eintrag[] Verzeichnis(Stream s, string kennung, string name, out byte[] kopf)
        {
            kopf = new byte[0x100];
            s.Position = 0;
            if (s.Length < 0x100)
                throw new InvalidDataException(name + T.X(" ist abgeschnitten", " is cut short"));
            Bin.GenauLesen(s, kopf, 0, 0x100);
            if (Encoding.ASCII.GetString(kopf, 0, 3) != kennung)
                throw new InvalidDataException(name + T.X(" ist keine gültige Datei", " is not a valid file"));
            long n = Bin.U32(kopf, 4);
            if (0x100 + n * 12 > s.Length)
                throw new InvalidDataException(name + T.X(" ist abgeschnitten", " is cut short"));
            var v = new byte[n * 12];
            Bin.GenauLesen(s, v, 0, v.Length);
            var r = new Eintrag[n];
            for (int i = 0; i < n; i++)
                r[i] = new Eintrag
                {
                    Art = Bin.U32(v, i * 12),
                    Ort = Bin.U32(v, i * 12 + 4),
                    Groesse = Bin.U32(v, i * 12 + 8),
                };
            return r;
        }

        public static byte[] Inhalt(Stream s, Eintrag e)
        {
            if ((long)e.Ort + e.Groesse > s.Length)
                return new byte[0];
            var b = new byte[e.Groesse];
            s.Position = e.Ort;
            Bin.GenauLesen(s, b, 0, b.Length);
            return b;
        }

        public static byte[] Schreibe(byte[] kopf, IList<KeyValuePair<uint, byte[]>> inhalt)
        {
            var k = Bin.Teil(kopf, 0, 0x100);
            Bin.Setze32(k, 4, (uint)inhalt.Count);
            var w = new Schreiber().Bytes(k);
            uint ort = (uint)(0x100 + inhalt.Count * 12);
            foreach (var e in inhalt)
            {
                uint g = (uint)(e.Value?.Length ?? 0);
                w.U32(e.Key).U32(g == 0 ? 0 : ort).U32(g);
                ort += g;
            }
            foreach (var e in inhalt)
                if (e.Value != null)
                    w.Bytes(e.Value);
            return w.Fertig();
        }
    }

    public sealed class Texteintrag
    {
        public uint Flags;
        public byte[] Daten;
        public string Text => Encoding.Unicode.GetString(Daten);

        public bool Gleich(Texteintrag o) => Flags == o.Flags && Bin.Gleich(Daten, o.Daten);
    }

    public static class Texttabelle
    {
        public static SortedDictionary<uint, List<Texteintrag>> Lies(byte[] d, string name)
        {
            if (d.Length < 4 || 4 + (long)Bin.U32(d, 0) * 16 > d.Length)
                throw new InvalidDataException(name + T.X(" ist keine Texttabelle", " is not a text table"));
            var r = new SortedDictionary<uint, List<Texteintrag>>();
            int n = (int)Bin.U32(d, 0);
            for (int i = 0; i < n; i++)
            {
                int e = 4 + i * 16;
                long ort = (long)Bin.U32(d, e + 4) + 4,
                    lang = Bin.U32(d, e + 12);
                if (ort + lang > d.Length)
                    throw new InvalidDataException(name + T.X(" ist beschädigt", " is damaged"));
                var k = Bin.U32(d, e);
                if (!r.TryGetValue(k, out var l))
                    r[k] = l = new List<Texteintrag>(1);
                l.Add(new Texteintrag { Flags = Bin.U32(d, e + 8), Daten = Bin.Teil(d, ort, lang) });
            }
            return r;
        }

        public static byte[] Schreibe(SortedDictionary<uint, List<Texteintrag>> t)
        {
            uint n = (uint)t.Sum(x => x.Value.Count),
                ort = n * 16;
            var w = new Schreiber().U32(n);
            foreach (var k in t)
            foreach (var e in k.Value)
            {
                w.U32(k.Key).U32(ort).U32(e.Flags).U32((uint)e.Daten.Length);
                ort += (uint)e.Daten.Length;
            }
            foreach (var k in t)
            foreach (var e in k.Value)
                w.Bytes(e.Daten);
            return w.Fertig();
        }

        public static bool Gleich(List<Texteintrag> a, List<Texteintrag> b)
        {
            if (a.Count != b.Count)
                return false;
            for (int i = 0; i < a.Count; i++)
                if (!a[i].Gleich(b[i]))
                    return false;
            return true;
        }

        public static string Zeige(List<Texteintrag> l) =>
            l == null || l.Count == 0 ? "" : l[0].Text.Replace("\r", "").Replace("\n", " ").Replace("<n>", " ");
    }

    public sealed class Funktion
    {
        public string Name;
        public byte[] Schluss,
            Code;
        public int Quest => Bin.I32(Schluss, 0);

        public bool Gleich(Funktion o) => Bin.Gleich(Schluss, o.Schluss) && Bin.Gleich(Code, o.Code);

        public Funktion Kopie() =>
            new Funktion
            {
                Name = Name,
                Schluss = (byte[])Schluss.Clone(),
                Code = (byte[])Code.Clone(),
            };
    }

    public sealed class Skriptsatz
    {
        public const int Eintrag = 0x54,
            Questsatz = 0x124;
        public static readonly string[] Dateinamen =
        {
            "StartCode.bin",
            "FunkCode.bin",
            "Vectoren.bin",
            "QuestCode.bin",
            "questpoolcode.bin",
        };
        public byte[] Start = new byte[0],
            Quests = new byte[0],
            Pool = new byte[0],
            Rest = new byte[0];
        public List<Funktion> Funktionen = new List<Funktion>();
        public bool HatQuests;
        public List<byte[]> Questsaetze = new List<byte[]>();

        public static Skriptsatz Lies(Quelle q, string ordner)
        {
            var s = new Skriptsatz
            {
                Start = q.Lies(ordner + "\\StartCode.bin") ?? new byte[0],
                Quests = q.Lies(ordner + "\\QuestCode.bin") ?? new byte[0],
                Pool = q.Lies(ordner + "\\questpoolcode.bin") ?? new byte[0],
            };
            var code = q.Lies(ordner + "\\FunkCode.bin") ?? new byte[0];
            var t = q.Lies(ordner + "\\Vectoren.bin") ?? new byte[0];
            if (t.Length < 4)
                return s;
            long n = Bin.U32(t, 0),
                ende = 4 + n * Eintrag;
            if (n < 1 || ende > t.Length)
                throw new InvalidDataException(ordner + T.X("\\Vectoren.bin ist beschädigt", "\\Vectoren.bin is damaged"));
            for (int i = 1; i < n; i++)
            {
                int e = 4 + i * Eintrag;
                long ort = Bin.U32(t, e + 0x40),
                    lang = Bin.U32(t, e + 0x44);
                if (ort + lang > code.Length)
                    throw new InvalidDataException(
                        ordner + T.X("\\FunkCode.bin passt nicht zu Vectoren.bin", "\\FunkCode.bin does not match Vectoren.bin")
                    );
                s.Funktionen.Add(
                    new Funktion
                    {
                        Name = Bin.Name(t, e, 0x40),
                        Schluss = Bin.Teil(t, e + 0x48, 12),
                        Code = Bin.Teil(code, ort, lang),
                    }
                );
            }
            int o = (int)ende;
            if (t.Length >= o + 4)
            {
                long q2 = Bin.U32(t, o);
                if (o + 4 + q2 * Questsatz <= t.Length)
                {
                    s.HatQuests = true;
                    for (int i = 0; i < q2; i++)
                        s.Questsaetze.Add(Bin.Teil(t, o + 4 + (long)i * Questsatz, Questsatz));
                    o += 4 + (int)q2 * Questsatz;
                }
            }
            s.Rest = Bin.Teil(t, o, t.Length - o);
            return s;
        }

        public static int QuestNr(byte[] satz) => Bin.I32(satz, 0);

        public static string QuestName(byte[] satz) => Bin.Name(satz, 4, 0x100);

        static readonly string[] griffe = { "QIS_Trigger", "QIS_OnEnter", "QIS_OnSetUp", "QIS_OnExit", "QIS_OnLose" };

        public void Tabellen(out byte[] code, out byte[] tabelle)
        {
            var c = new Schreiber();
            var t = new Schreiber().U32((uint)Funktionen.Count + 1).Bytes(new byte[Eintrag]);
            var platz = new Dictionary<string, int>();
            for (int i = 0; i < Funktionen.Count; i++)
            {
                var f = Funktionen[i];
                platz[f.Name] = i + 1;
                var e = new byte[Eintrag];
                var nm = Bin.Cp1252.GetBytes(f.Name);
                Buffer.BlockCopy(nm, 0, e, 0, Math.Min(nm.Length, 0x3F));
                Bin.Setze32(e, 0x40, (uint)c.Laenge);
                Bin.Setze32(e, 0x44, (uint)f.Code.Length);
                Buffer.BlockCopy(f.Schluss, 0, e, 0x48, 12);
                t.Bytes(e);
                c.Bytes(f.Code);
            }
            if (HatQuests)
            {
                t.U32((uint)Questsaetze.Count);
                foreach (var q0 in Questsaetze)
                {
                    var q = (byte[])q0.Clone();
                    int id = QuestNr(q);
                    if (id != 0)
                        for (int h = 0; h < 5; h++)
                            Bin.Setze32(q, 0x10C + h * 4, platz.TryGetValue(griffe[h] + id, out var p) ? (uint)p : 0);
                    t.Bytes(q);
                }
            }
            t.Bytes(Rest);
            code = c.Fertig();
            tabelle = t.Fertig();
        }

        public static bool QuestGleich(byte[] a, byte[] b) => Bin.Gleich(a, 0, b, 0, 0x10C) && Bin.Gleich(a, 0x120, b, 0x120, 4);
    }

    public sealed class Sektor
    {
        public const int Groesse = 0x300;
        public byte[] Satz,
            Strom;
        public uint Nr => Bin.U32(Satz, 0x24);
        public uint Zelle => Bin.U32(Satz, 0x20);
        public int Spalte => (int)Zelle % 100;
        public int Zeile => (int)Zelle / 100;

        public static bool NimmtGear(Sektor s, uint letzteNummer, HashSet<uint> belegteZellen) =>
            s.Nr == letzteNummer + 1 && s.Zelle < 10000 && !belegteZellen.Contains(s.Zelle);

        public bool Gleich(Sektor o)
        {
            for (int i = 0; i < Groesse; i++)
                if ((i < 0xEC || i >= 0xF4) && Satz[i] != o.Satz[i])
                    return false;
            if (Bin.Gleich(Strom, o.Strom))
                return true;
            var a = Bin.ZlibAuf(Strom);
            var b = Bin.ZlibAuf(o.Strom);
            return a != null && b != null && Bin.Gleich(a, b);
        }

        public static Dictionary<uint, byte[]> LiesSaetze(byte[] keyx)
        {
            if (keyx.Length < 0x100)
                throw new InvalidDataException(T.X("sectors.keyx ist beschädigt", "sectors.keyx is damaged"));
            var r = new Dictionary<uint, byte[]>();
            long n = Bin.U32(keyx, 4);
            for (int i = 0; i < n && 0x100 + (long)(i + 1) * Groesse <= keyx.Length; i++)
            {
                var s = Bin.Teil(keyx, 0x100 + (long)i * Groesse, Groesse);
                r[Bin.U32(s, 0x24)] = s;
            }
            return r;
        }

        public static byte[] LiesStrom(Stream wldx, byte[] satz)
        {
            long o = Bin.U32(satz, 0xEC),
                n = Bin.U32(satz, 0xF0);
            if (o + n > wldx.Length)
                throw new InvalidDataException(T.X("sectors.wldx passt nicht zu sectors.keyx", "sectors.wldx does not match sectors.keyx"));
            var b = new byte[n];
            wldx.Position = o;
            Bin.GenauLesen(wldx, b, 0, b.Length);
            return b;
        }
    }

    public static class ExeTexte
    {
        public static byte[] Lies(byte[] d, out int ort, out int laenge)
        {
            ort = laenge = 0;
            try
            {
                int pe = Bin.I32(d, 0x3C);
                if (Bin.U32(d, pe) != 0x4550 || Bin.U16(d, pe + 24) != 0x10B)
                    return null;
                int n = Bin.U16(d, pe + 6),
                    opt = pe + 24,
                    sec = opt + Bin.U16(d, pe + 20);
                Func<uint, long> lage = rva =>
                {
                    for (int i = 0; i < n; i++)
                    {
                        int s = sec + i * 40;
                        uint va = Bin.U32(d, s + 12),
                            vs = Math.Max(Bin.U32(d, s + 8), Bin.U32(d, s + 16));
                        if (rva >= va && rva < va + vs)
                            return rva - va + Bin.U32(d, s + 20);
                    }
                    return -1;
                };
                long w = lage(Bin.U32(d, opt + 96 + 16));
                if (w < 0)
                    return null;
                int r = (int)w;
                Func<int, List<KeyValuePair<uint, uint>>> liste = o =>
                {
                    int k = Bin.U16(d, o + 12) + Bin.U16(d, o + 14);
                    var l = new List<KeyValuePair<uint, uint>>();
                    for (int i = 0; i < k; i++)
                        l.Add(new KeyValuePair<uint, uint>(Bin.U32(d, o + 16 + 8 * i), Bin.U32(d, o + 20 + 8 * i)));
                    return l;
                };
                Func<uint, string> name = v =>
                {
                    int o = r + (int)(v & 0x7FFFFFFF);
                    return Encoding.Unicode.GetString(d, o + 2, Bin.U16(d, o) * 2);
                };
                foreach (var t in liste(r).Where(x => (x.Key & 0x80000000) != 0 && name(x.Key) == "BINARY"))
                foreach (var i in liste(r + (int)(t.Value & 0x7FFFFFFF)).Where(x => x.Key == 107))
                {
                    var sp = liste(r + (int)(i.Value & 0x7FFFFFFF))[0];
                    int e = r + (int)sp.Value;
                    ort = (int)lage(Bin.U32(d, e));
                    laenge = Bin.I32(d, e + 4);
                    if (ort < 0 || (long)ort + laenge > d.Length)
                        return null;
                    var a = new byte[laenge];
                    int vor = 0x45AD;
                    for (int k = 0; k + 1 < laenge; k += 2)
                    {
                        int c = Bin.U16(d, ort + k);
                        Bin.Setze16(a, k, c ^ vor);
                        vor = c;
                    }
                    return a;
                }
            }
            catch (IndexOutOfRangeException) { }
            catch (ArgumentException) { }
            return null;
        }
    }
}
