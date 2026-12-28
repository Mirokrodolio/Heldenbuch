using System;
using System.Collections.Generic;
using System.Linq;

namespace Ancaria.Kern.Packer
{
    public enum Stufe
    {
        Gut,
        Hinweis,
        Warnung,
        Fehler,
    }

    public sealed class Meldung
    {
        public Stufe Stufe;
        public string Text;

        public override string ToString() =>
            (
                Stufe == Stufe.Gut ? "  "
                : Stufe == Stufe.Hinweis ? "i "
                : Stufe == Stufe.Warnung ? "! "
                : "X "
            ) + Text;
    }

    public sealed class Skriptaenderung
    {
        public string Ordner;
        public List<Funktion> Funktionen = new List<Funktion>();
        public byte[] Start = new byte[0],
            Quests = new byte[0],
            Pool = new byte[0];
        public List<byte[]> Questsaetze = new List<byte[]>();

        public byte[] InLua = new byte[0];
        public bool HatEinrichten;

        public byte[] Selbst => InLua.Length == 0 ? Start : Bin.Teil(Start, 0, Start.Length - InLua.Length);
        public bool Leer => Funktionen.Count == 0 && Start.Length == 0 && Quests.Length == 0 && Pool.Length == 0 && Questsaetze.Count == 0;
    }

    public sealed class Klang
    {
        public uint Art;
        public byte[] Daten;
    }

    public sealed class Flicken
    {
        public int Groesse;
        public uint Crc;
        public List<Flickstelle> Stellen = new List<Flickstelle>();
        public int Bytes => Stellen.Sum(x => x.Neu.Length);
    }

    public struct Flickstelle
    {
        public int Ort,
            Weg;
        public byte[] Neu;
    }

    public sealed class Aenderung
    {
        public SortedDictionary<uint, byte[]> Waffen = new SortedDictionary<uint, byte[]>(),
            Kreaturen = new SortedDictionary<uint, byte[]>();
        public SortedDictionary<string, SortedDictionary<uint, List<Texteintrag>>> Texte = new SortedDictionary<
            string,
            SortedDictionary<uint, List<Texteintrag>>
        >(StringComparer.OrdinalIgnoreCase);
        public SortedDictionary<string, Skriptaenderung> Skripte = new SortedDictionary<string, Skriptaenderung>(
            StringComparer.OrdinalIgnoreCase
        );
        public SortedDictionary<int, byte[]> Bildgruppen = new SortedDictionary<int, byte[]>(),
            Klangprofile = new SortedDictionary<int, byte[]>();
        public SortedDictionary<int, Klang> Klaenge = new SortedDictionary<int, Klang>();
        public byte[] Balance;
        public List<int> BalanceStellen = new List<int>();
        public SortedDictionary<string, byte[]> Zusatzpaks = new SortedDictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        public SortedDictionary<uint, byte[]> Objekte = new SortedDictionary<uint, byte[]>();
        public SortedDictionary<uint, Sektor> Sektoren = new SortedDictionary<uint, Sektor>();
        public SortedDictionary<string, Flicken> Bytes = new SortedDictionary<string, Flicken>(StringComparer.OrdinalIgnoreCase);

        public SortedDictionary<string, byte[]> Dateien = new SortedDictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, string> Paknamen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public byte[] Bewegungen;

        public Dictionary<string, byte[]> Koepfe = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        public List<Meldung> Meldungen = new List<Meldung>();

        public void Melde(Stufe s, string de, string en) => Meldungen.Add(new Meldung { Stufe = s, Text = T.X(de, en) });

        public bool Leer =>
            Waffen.Count
                + Kreaturen.Count
                + Texte.Sum(x => x.Value.Count)
                + Skripte.Count(x => !x.Value.Leer)
                + Bildgruppen.Count
                + Klangprofile.Count
                + Klaenge.Count
                + Zusatzpaks.Count
                + Objekte.Count
                + Sektoren.Count
                + Bytes.Count
                + Dateien.Count
                == 0
            && Balance == null
            && Bewegungen == null;

        public SortedSet<int> Quests() =>
            new SortedSet<int>(Skripte.Values.SelectMany(s => s.Questsaetze).Select(Skriptsatz.QuestNr).Where(n => n != 0));

        public List<string> Zusammenfassung(bool? deutsch = null)
        {
            bool d = deutsch ?? T.Deutsch;
            var l = new List<string>();
            Action<int, string, string, string, string> z = (n, de1, de, en1, en) =>
            {
                if (n > 0)
                    l.Add(
                        n
                            + " "
                            + (
                                d
                                    ? n == 1
                                        ? de1
                                        : de
                                    : n == 1
                                        ? en1
                                        : en
                            )
                    );
            };
            z(Waffen.Count, "Gegenstand", "Gegenstände", "item", "items");
            z(Kreaturen.Count, "Kreatur", "Kreaturen", "creature", "creatures");
            foreach (var t in Texte)
                z(t.Value.Count, "Text (" + t.Key + ")", "Texte (" + t.Key + ")", "text (" + t.Key + ")", "texts (" + t.Key + ")");
            z(Quests().Count, "Quest", "Quests", "quest", "quests");
            var f = new HashSet<string>(Skripte.Values.SelectMany(s => s.Funktionen).Select(x => x.Name));
            z(f.Count, "Skriptfunktion", "Skriptfunktionen", "script function", "script functions");
            z(Skripte.Count(x => !x.Value.Leer), "Skriptsatz", "Skriptsätze", "script set", "script sets");
            z(BalanceStellen.Count, "Balance-Wert", "Balance-Werte", "balance value", "balance values");
            z(Bildgruppen.Count, "Bildgruppe", "Bildgruppen", "sprite group", "sprite groups");
            z(Klangprofile.Count, "Klangprofil", "Klangprofile", "sound profile", "sound profiles");
            z(Klaenge.Count, "Klang", "Klänge", "sound", "sounds");
            z(Zusatzpaks.Count, "Zusatz-Pak", "Zusatz-Paks", "add-on pak", "add-on paks");
            z(Objekte.Count, "Weltobjekt", "Weltobjekte", "world object", "world objects");
            z(Sektoren.Count, "Kartenfeld", "Kartenfelder", "map sector", "map sectors");
            z(Bytes.Count, "einzeln geflickte Datei", "einzeln geflickte Dateien", "patched single file", "patched single files");
            z(Dateien.Count, "ausgetauschte Datei", "ausgetauschte Dateien", "replaced file", "replaced files");
            if (Bewegungen != null)
                l.Add(d ? "eigene Bewegungen" : "own motions");
            return l;
        }
    }
}
