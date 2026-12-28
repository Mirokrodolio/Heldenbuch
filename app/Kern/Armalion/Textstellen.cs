using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public static class Skriptstellen
    {
        sealed class Stelle
        {
            public string Datei,
                Alt,
                Ersatz,
                Neu,
                De,
                En;
            public int Zahl;
        }

        static Stelle S(string datei, string alt, string ersatz, string neu, int zahl, string de, string en) =>
            new Stelle
            {
                Datei = datei,
                Alt = alt,
                Ersatz = ersatz,
                Neu = neu,
                Zahl = zahl,
                De = de,
                En = en,
            };

        const string GruftAlt = @"asm rspx 0; item_setLookup \(0,(8[1-9]|90)\);",
            GruftErsatz = "asm rsp; asm mov 1, 0; asm movi 0, $1; item_setLookup (0, 0); asm mov 0, 1;",
            GruftNeu = @"asm rsp; asm mov 1, 0; asm movi 0, (?:8[1-9]|90); item_setLookup \(0, 0\); asm mov 0, 1;";
        const string BogenErsatz = "creature_equipItem (0, 9, \"TYPE_WEAPON_BOW_SHORT\")",
            BogenNeu = @"creature_equipItem \(0, 9, ""TYPE_WEAPON_BOW_SHORT""\)";

        const string WacheAlt =
            "\titem_getLookup (60);\r\n\tif ( ! asm cmpi 0, 4294967295; )\r\n\t{\r\n\t\titem_createOnPatch (\"TYPE_NPC_SOLDIER_BLACK_LEATHER\", 4136, 5659, 0);\r\n\t\tasm rsp; asm movi 1, 4; creature_setLevel (0, 0);\r\n\t\tasm rsp; asm movi 1, 10; creature_equipItem (0, 0, \"TYPE_WEAPON_SWORD\");\r\n\t\tasm rsp; asm mov 1, 0; asm movi 0, 60; item_setLookup (0, 0); asm mov 0, 1;\r\n\t}\r\n";
        const string WacheNeu = "\t/* Wache 60 wird weiter unten gesetzt, dort mit ihrer Aufgabe */\r\n";
        static readonly Stelle[] Stellen =
        {
            S(
                "onSector.txt",
                GruftAlt,
                GruftErsatz,
                GruftNeu,
                10,
                "Gruft: Skelette kamen bei jedem Betreten doppelt, mit Fehlerfenstern",
                "Crypt: skeletons were doubled on every visit, with error windows"
            ),
            S(
                "Setting04.txt",
                GruftAlt,
                GruftErsatz,
                GruftNeu,
                10,
                "Gruft: dasselbe beim ersten Besuch",
                "Crypt: the same on the first visit"
            ),
            S(
                "onSector.txt",
                @"creature_equipItem \(0, (?:9|10), ""TYPE_WEAPON_BOW""\)",
                BogenErsatz,
                BogenNeu,
                4,
                "Bogenschützen hatten keinen Bogen",
                "Archers had no bow"
            ),
            S(
                "Setting04.txt",
                @"creature_equipItem \(0, 10, ""TYPE_WEAPON_BOW_SHORT""\)",
                BogenErsatz,
                BogenNeu,
                4,
                "Bogenschützen in der Gruft trugen den Bogen falsch",
                "Archers in the crypt held the bow wrong"
            ),
            S(
                "Setting01.txt",
                @"asm rsp; asm movi 1, 10;(\s+)creature_equipItem \(0, 0, ""TYPE_WEAPON_BOW_SHORT""\)",
                "asm rsp; asm movi 1, 9;${1}creature_equipItem (0, 0, \"TYPE_WEAPON_BOW_SHORT\")",
                @"asm rsp; asm movi 1, 9;\s+creature_equipItem \(0, 0, ""TYPE_WEAPON_BOW_SHORT""\)",
                1,
                "Bogenschütze beim Überfall in Ilvenheim trug den Bogen falsch",
                "Archer in the Ilvenheim raid held the bow wrong"
            ),
            S(
                "onSector.txt",
                @"asm rsp; asm mov 1, 0; item_setLookup \(0, (7[01])\);",
                "asm rsp; asm mov 1, 0; asm movi 0, $1; item_setLookup (0, 0); asm mov 0, 1;",
                @"asm rsp; asm mov 1, 0; asm movi 0, 7[01]; item_setLookup \(0, 0\); asm mov 0, 1;",
                2,
                "Zwei Pferde in Heckenstadt verdoppelten sich bei jedem Betreten",
                "Two horses in Heckenstadt were doubled on every visit"
            ),
            S(
                "onSector.txt",
                Regex.Escape(WacheAlt),
                WacheNeu,
                Regex.Escape(WacheNeu),
                1,
                "Kerker: Bei jedem Betreten stand eine Wache mehr da",
                "Dungeon: one more guard stood there on every visit"
            ),
            S(
                "Miniquest02.txt",
                "\"MOTION_ATTACK_ONE_H_A\"",
                "\"MOTION_ATTACK_A_1H\"",
                "\"MOTION_ATTACK_A_1H\"",
                2,
                "Bewegung beim Düngen fehlte",
                "Motion while fertilising was missing"
            ),
            S(
                @"us\resource.txt",
                "(1,\"You seem to be new to this city[^\"\\r\\n]*)\u0094",
                "${1}\"",
                "1,\"You seem to be new to this city[^\"\\r\\n]*\"",
                1,
                "Englischer Text 32176 fehlte",
                "English text 32176 was missing"
            ),
            S(
                @"us\resource.txt",
                "1,\u0093(Oh, how unfriendly)",
                "1,\"${1}",
                "1,\"Oh, how unfriendly",
                1,
                "Englischer Text 32179 fehlte",
                "English text 32179 was missing"
            ),
        };

        public static void Reparieren(Bau b)
        {
            var texte = new Dictionary<string, string>();
            foreach (var s in Stellen)
                if (!texte.ContainsKey(s.Datei))
                    texte[s.Datei] = Modelle.Latein.GetString(b.Lesen(@"Scripts\" + s.Datei));
            var tun = new List<Stelle>();
            foreach (var s in Stellen)
            {
                int a = Regex.Matches(texte[s.Datei], s.Alt).Count;
                if (a == s.Zahl)
                    tun.Add(s);
                else if (a != 0 || Regex.Matches(texte[s.Datei], s.Neu).Count < s.Zahl)
                    throw new HinweisFehler(
                        T.X(
                            "Dieses Skript sieht anders aus als erwartet, deshalb ändere ich nichts: ",
                            "This script looks different from what I expect, so I change nothing: "
                        )
                            + @"Scripts\"
                            + s.Datei
                    );
            }
            foreach (var s in tun)
            {
                texte[s.Datei] = Regex.Replace(texte[s.Datei], s.Alt, s.Ersatz);
                b.Sagen(T.X(s.De, s.En));
            }
            foreach (var d in tun.Select(s => s.Datei).Distinct())
                b.Schreiben(@"Scripts\" + d, Modelle.Latein.GetBytes(texte[d]));
        }
    }

    public static class Datenstellen
    {
        sealed class Stelle
        {
            public int Ort;
            public string Alt,
                Neu,
                De,
                En;
        }

        static Stelle S(int ort, string alt, string neu, string de, string en) =>
            new Stelle
            {
                Ort = ort,
                Alt = alt,
                Neu = neu,
                De = de,
                En = en,
            };

        static readonly Stelle[] Gegenstaende =
        {
            S(
                1201,
                "SHIELD_SMALL_B.GRN",
                "SHIELD_WOOD_STRONG.GRN",
                "Starker Holzschild ist wieder zu sehen",
                "Strong wooden shield is visible again"
            ),
            S(
                1749,
                "DOPPELHUNKOMER.GRN",
                "SABLE.GRN",
                "Doppelkhunchomer sieht jetzt aus wie ein Säbel (sein Modell wurde nie gebaut)",
                "Double khunchomer now looks like a sabre (its model was never made)"
            ),
            S(
                1750,
                "SKLAVENTOD.GRN",
                "SABLE.GRN",
                "Sklaventod sieht jetzt aus wie ein Säbel (sein Modell wurde nie gebaut)",
                "Sklaventod now looks like a sabre (its model was never made)"
            ),
            S(
                1774,
                "WURFMESSER.GRN",
                "KNIFE_THROW.GRN",
                "Zweites Wurfmesser ist wieder zu sehen",
                "Second throwing knife is visible again"
            ),
            S(
                1775,
                "BORNDORN.GRN",
                "WURFDOLCH.GRN",
                "Borndorn sieht jetzt aus wie ein Wurfdolch (sein Modell wurde nie gebaut)",
                "Borndorn now looks like a throwing dagger (its model was never made)"
            ),
        };

        static readonly Stelle[] Bilder =
        {
            S(0x38FB8, "SPEAR_DSCHADRA.TGA", "DSCHADRA.TGA", "Dschadra hat wieder ihr Bild", "Dschadra has its picture again"),
        };
        const string AlterStand = "b77b30c415c1966e00154be2df82467cd0e0f0039272347232773598e681fd08";

        static byte[] Feld(string n)
        {
            var d = new byte[32];
            Modelle.Latein.GetBytes(n).CopyTo(d, 0);
            return d;
        }

        static int Finden(byte[] d, int von, int laenge, byte[] was)
        {
            for (int i = von; i + was.Length <= von + laenge; i++)
            {
                int k = 0;
                while (k < was.Length && d[i + k] == was[k])
                    k++;
                if (k == was.Length)
                    return i;
            }
            return -1;
        }

        static void Setzen(Bau b, string datei, Stelle[] stellen, Func<byte[], Stelle, KeyValuePair<int, int>> bereich)
        {
            var d = b.Lesen(datei);
            var plan = new List<KeyValuePair<int, Stelle>>();
            foreach (var s in stellen)
            {
                var r = bereich(d, s);
                int o = -1;
                if (r.Key >= 0 && r.Value >= 32 && r.Key <= d.Length - r.Value)
                    o = Math.Max(Finden(d, r.Key, r.Value, Feld(s.Alt)), Finden(d, r.Key, r.Value, Feld(s.Neu)));
                if (o < 0)
                    throw new HinweisFehler(
                        T.X(
                            "Diese Datei sieht anders aus als erwartet, deshalb ändere ich nichts: ",
                            "This file looks different from what I expect, so I change nothing: "
                        ) + datei
                    );
                plan.Add(new KeyValuePair<int, Stelle>(o, s));
            }
            foreach (var p in plan)
            {
                Feld(p.Value.Neu).CopyTo(d, p.Key);
                b.Sagen(T.X(p.Value.De, p.Value.En));
            }
            b.Schreiben(datei, d);
        }

        public static void Reparieren(Bau b)
        {
            Setzen(b, @"PAK\Items.pak", Gegenstaende, (d, s) =>
            {
                int q = 0x100 + 12 * s.Ort;
                return q + 12 > d.Length
                    ? new KeyValuePair<int, int>(-1, 0)
                    : new KeyValuePair<int, int>(BitConverter.ToInt32(d, q + 4), BitConverter.ToInt32(d, q + 8));
            });
            Setzen(b, @"PAK\TEXTURE.TMP", Bilder, (d, s) => new KeyValuePair<int, int>(s.Ort, 32));

            const string g = @"save\GAME00.PAK";
            if (File.Exists(b.Pfad(g)) && Fassungen.Sha(b.Lesen(g)) == AlterStand)
            {
                File.Move(b.Pfad(g), b.Pfad(g + Armastaende.Beiseite));
                b.Sagen(T.X("Unbrauchbarer Spielstand der Entwickler beiseitegelegt", "Unusable save by the developers put aside"));
            }
        }
    }
}
