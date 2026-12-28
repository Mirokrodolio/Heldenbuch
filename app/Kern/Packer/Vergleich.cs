using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Packer
{
    public sealed class Vergleich
    {
        readonly Quelle alt,
            neu;
        readonly Action<string> stand;
        readonly Aenderung z = new Aenderung();

        Vergleich(Quelle a, Quelle n, Action<string> s)
        {
            alt = a;
            neu = n;
            stand = s ?? (t => { });
        }

        static readonly Regex unwichtig = new Regex(
            @"^bin\\(sgf|sgq|sgqp)\.bin$|\\defpos\.bin$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        );

        public static bool IstNeuesPak(string n) => n.Equals("PAK\\ITEMS99.PAK", StringComparison.OrdinalIgnoreCase);

        public static readonly Regex Zusatzpak = new Regex(
            @"^pak\\(items|models|texture)(\d\d)\.pak$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        );

        public static Aenderung Berechne(Quelle original, Quelle geaendert, Action<string> stand = null)
        {
            var v = new Vergleich(original, geaendert, stand);
            v.Alles();
            return v.z;
        }

        void Alles()
        {
            var erledigt = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Func<string, bool> da = n =>
            {
                erledigt.Add(n);
                if (!neu.Hat(n))
                    return false;
                if (!alt.Hat(n))
                {
                    z.Melde(
                        Stufe.Fehler,
                        n + " fehlt im Original. Damit lässt sich nichts vergleichen.",
                        n + " is missing in the original, so it cannot be compared."
                    );
                    return false;
                }
                stand(n);
                return !Quelle.Gleich(alt, neu, n);
            };
            if (da("PAK\\Weapon.pak"))
                Saetze(Satzpak.Waffen, z.Waffen);
            if (da("PAK\\Creature.pak"))
                Saetze(Satzpak.Kreaturen, z.Kreaturen);
            foreach (var n in neu.Dateien.Where(x => x.EndsWith("\\global.res", StringComparison.OrdinalIgnoreCase)).ToList())
                if (neu.Hat(n) && !alt.Hat(n))
                {
                    erledigt.Add(n);
                    FremdeSprache(n);
                }
                else if (da(n))
                    Texte(n.Split('\\')[1], neu.Lies(n), alt.Lies(n), n);
            if (da("sacred.exe"))
                Exe();
            if (da("bin\\Balance.bin"))
                Balance();
            if (da("PAK\\mixed.pak"))
                Bildgruppen();
            if (da("PAK\\sndProfiles.pak"))
                Klangprofile();
            if (da("PAK\\sound.pak"))
                Klaenge();
            foreach (
                var o in neu
                    .Dateien.Where(x =>
                        Regex.IsMatch(x, @"^bin\\.*\\(startcode|funkcode|vectoren|questcode|questpoolcode)\.bin$", RegexOptions.IgnoreCase)
                    )
                    .Select(Path.GetDirectoryName)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList()
            )
            {
                bool anders = false;
                foreach (var d in Skriptsatz.Dateinamen)
                {
                    var n = o + "\\" + d;
                    erledigt.Add(n);
                    if (neu.Hat(n) && (!alt.Hat(n) || !Quelle.Gleich(alt, neu, n)))
                        anders = true;
                }
                if (!alt.Hat(o + "\\StartCode.bin"))
                {
                    if (anders)
                        z.Melde(
                            Stufe.Fehler,
                            "Den Skriptsatz " + o + " gibt es im Original nicht. Er wird nicht übernommen.",
                            "The game has no script set " + o + ". It is left out."
                        );
                    continue;
                }
                bool code = neu.Hat(o + "\\FunkCode.bin"),
                    tafel = neu.Hat(o + "\\Vectoren.bin");
                if (code != tafel && !Quelle.Gleich(alt, neu, o + (code ? "\\FunkCode.bin" : "\\Vectoren.bin")))
                {
                    z.Melde(
                        Stufe.Fehler,
                        o.Substring(4)
                            + ": FunkCode.bin und Vectoren.bin gehören zusammen, in deiner Auswahl fehlt "
                            + (code ? "Vectoren.bin" : "FunkCode.bin")
                            + ". Die geänderten Funktionen fehlen im Paket.",
                        o.Substring(4)
                            + ": FunkCode.bin and Vectoren.bin belong together, your selection lacks "
                            + (code ? "Vectoren.bin" : "FunkCode.bin")
                            + ". The changed functions are missing from the package."
                    );
                    if (tafel)
                        continue;
                }
                if (anders)
                {
                    stand(o);
                    Skripte(o);
                }
            }
            Welt(da, erledigt);
            if (da("PAK\\Items.pak"))
                Gegenstandstypen();
            if (neu.Hat("scripts\\custommotion.txt") && !alt.Hat("scripts\\custommotion.txt"))
                z.Bewegungen = neu.Lies("scripts\\custommotion.txt");
            erledigt.Add("scripts\\custommotion.txt");
            foreach (var n in neu.Dateien.ToList())
            {
                if (erledigt.Contains(n) || unwichtig.IsMatch(n))
                    continue;
                if (!alt.Hat(n))
                {
                    if (Zusatzpak.IsMatch(n))
                    {
                        stand(n);
                        var d = neu.Lies(n);
                        if (PakGut(n, d))
                            z.Zusatzpaks[n.ToUpperInvariant()] = d;
                        else
                            z.Melde(
                                Stufe.Fehler,
                                n + " ist beschädigt oder kein Zusatz-Pak. Die Datei fehlt im Paket.",
                                n + " is damaged or not an add-on pak. The file is missing from the package."
                            );
                    }
                    else if (EigeneDatei.IsMatch(n))
                        Ganz(n);
                    else
                        z.Melde(
                            Stufe.Warnung,
                            n + " gibt es im Original nicht. Gear liest diese Datei nicht aus einem Mod, sie wird nicht übernommen.",
                            n + " does not exist in the original. Gear does not read this file from a mod, so it is left out."
                        );
                    continue;
                }
                stand(n);
                if (!Quelle.Gleich(alt, neu, n))
                    Einzeln(n);
            }
            var kenne = new HashSet<string>(alt.Uebrig.Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase);
            var fremd = neu.Uebrig.Where(n => !kenne.Contains(Path.GetFileName(n)) && !beiwerk.IsMatch(n)).ToList();
            var programme = fremd.Where(n => Regex.IsMatch(n, @"\.(exe|dll|asi|bat|cmd|ps1|msi)$", RegexOptions.IgnoreCase)).ToList();
            fremd = fremd.Except(programme).ToList();
            if (programme.Count > 0)
                z.Melde(
                    Stufe.Warnung,
                    "Programme kommen nie in einen Mod: " + Aufzaehlen(programme),
                    "Programs never go into a mod: " + Aufzaehlen(programme)
                );
            if (fremd.Count > 0)
                z.Melde(
                    Stufe.Hinweis,
                    (fremd.Count == 1 ? "Eine Datei gehört" : fremd.Count + " Dateien gehören")
                        + " nicht zu den Spieldaten: "
                        + Aufzaehlen(fremd),
                    (fremd.Count == 1 ? "One file is" : fremd.Count + " files are") + " not game data: " + Aufzaehlen(fremd)
                );
        }

        static bool PakGut(string n, byte[] d)
        {
            var a = Zusatzpak.Match(n).Groups[1].Value.ToLowerInvariant();
            try
            {
                using (var s = new MemoryStream(d))
                    Verzeichnispak.Verzeichnis(
                        s,
                        a == "items" ? "ITM"
                            : a == "models" ? "MDL"
                            : "TEX",
                        n,
                        out _
                    );
                return true;
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }

        static readonly Regex beiwerk = new Regex(
            @"\.(json|md|lua|bak|log|ini|html?)$|liesmich|read ?me|check ?export|overlay\.txt$|(^|\\)defpos_\w+\.txt$|\.w77|^(.*\\)?EditorMetadata\\",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        );

        static string Aufzaehlen(List<string> l) => string.Join(", ", l.Take(6)) + (l.Count > 6 ? " ..." : "");

        void Saetze(Satzpak p, SortedDictionary<uint, byte[]> ziel)
        {
            var d = alt.Lies(p.Datei);
            z.Koepfe[p.Datei] = Bin.Teil(d, 0, 0x100);
            var a = p.Lies(d);
            var n = p.Lies(neu.Lies(p.Datei));
            foreach (var s in n)
                if (!a.TryGetValue(s.Key, out var x) || !Bin.Gleich(x, s.Value))
                    ziel[s.Key] = s.Value;
            int weg = a.Keys.Count(k => !n.ContainsKey(k));
            if (weg > 0 && n.Count > a.Count / 2)
                z.Melde(
                    Stufe.Hinweis,
                    p.Datei + ": " + weg + " Sätze fehlen im geänderten Stand. Ein Mod kann Sätze ändern und ergänzen, aber nicht löschen.",
                    p.Datei
                        + ": "
                        + weg
                        + " records are missing in the changed version. A mod can change and add records but not delete them."
                );
        }

        SortedDictionary<uint, List<Texteintrag>> TextUnterschied(byte[] n, byte[] a, string name)
        {
            var r = new SortedDictionary<uint, List<Texteintrag>>();
            var x = Texttabelle.Lies(a, name);
            var y = Texttabelle.Lies(n, name);
            foreach (var t in y)
                if (!x.TryGetValue(t.Key, out var v) || !Texttabelle.Gleich(v, t.Value))
                    r[t.Key] = t.Value;
            int weg = x.Keys.Count(k => !y.ContainsKey(k));
            if (weg > 0 && y.Count > x.Count / 2)
                z.Melde(
                    Stufe.Hinweis,
                    name + ": " + weg + " Texte fehlen im geänderten Stand. Löschen kann ein Mod sie nicht.",
                    name + ": " + weg + " texts are missing in the changed version. A mod cannot delete them."
                );
            if (r.Count > 2000 && r.Count > x.Count / 4)
                z.Melde(
                    Stufe.Warnung,
                    name
                        + ": "
                        + r.Count
                        + " von "
                        + x.Count
                        + " Texten sind anders. Das sieht nach einer anderen Ausgabe oder Sprache des Spiels aus. Dann stecken im Mod lauter Originaltexte: Gib ihn nicht weiter und nimm ein passendes Original. Nur bei einer eigenen Übersetzung ist das richtig so.",
                    name
                        + ": "
                        + r.Count
                        + " of "
                        + x.Count
                        + " texts differ. This looks like another edition or language of the game. In that case the mod is full of original texts: do not share it and choose a matching original. It is only right for a translation of your own."
                );
            return r;
        }

        void Texte(string sprache, byte[] n, byte[] a, string name)
        {
            var r = TextUnterschied(n, a, name);
            if (r.Count > 0)
                z.Texte[sprache] = r;
        }

        void FremdeSprache(string n)
        {
            var t = Texttabelle.Lies(neu.Lies(n), n);
            if (t.Count <= 3000)
            {
                z.Texte[n.Split('\\')[1]] = t;
                return;
            }
            z.Melde(
                Stufe.Warnung,
                n + ": Diese Sprache fehlt im Original, deshalb kann ich nicht erkennen, was geändert ist. Diese Texte fehlen im Paket.",
                n
                    + ": the original does not have this language, so I cannot tell what was changed. These texts are missing from the package."
            );
        }

        void Exe()
        {
            var a = alt.Lies("sacred.exe");
            var n = neu.Lies("sacred.exe");
            var ta = ExeTexte.Lies(a, out var oa, out var la);
            var tn = ExeTexte.Lies(n, out var on, out var ln);
            if (ta == null || tn == null)
            {
                z.Melde(
                    Stufe.Fehler,
                    "sacred.exe ist geändert, enthält aber keine lesbare Texttabelle. Änderungen am Programm kann ein Gear-Mod nicht mitbringen.",
                    "sacred.exe was changed but has no readable text table. A Gear mod cannot carry changes to the program."
                );
                return;
            }
            if (!Bin.Gleich(ta, tn))
            {
                string sprache = alt.Dateien.Where(x => x.EndsWith("\\global.res", StringComparison.OrdinalIgnoreCase))
                    .FirstOrDefault(x => Bin.Gleich(alt.Lies(x), ta))
                    ?.Split('\\')[1]
                    ?? alt.Dateien.FirstOrDefault(x => x.EndsWith("\\global.res", StringComparison.OrdinalIgnoreCase))?.Split('\\')[1]
                    ?? "us";
                var r = TextUnterschied(tn, ta, "sacred.exe (Texte)");
                var da0 = alt.Hat("scripts\\" + sprache + "\\global.res")
                    ? Texttabelle.Lies(alt.Lies("scripts\\" + sprache + "\\global.res"), "global.res")
                    : null;
                if (da0 != null)
                    foreach (
                        var k in r.Where(x => da0.TryGetValue(x.Key, out var v) && Texttabelle.Gleich(v, x.Value))
                            .Select(x => x.Key)
                            .ToList()
                    )
                        r.Remove(k);
                if (r.Count == 0)
                    goto programm;
                if (!z.Texte.TryGetValue(sprache, out var ziel))
                    z.Texte[sprache] = ziel = new SortedDictionary<uint, List<Texteintrag>>();
                int neuDazu = 0,
                    strittig = 0;
                foreach (var t in r)
                {
                    if (!ziel.TryGetValue(t.Key, out var da))
                    {
                        ziel[t.Key] = t.Value;
                        neuDazu++;
                    }
                    else if (!Texttabelle.Gleich(da, t.Value))
                        strittig++;
                }
                if (ziel.Count == 0)
                    z.Texte.Remove(sprache);
                z.Melde(
                    Stufe.Gut,
                    "sacred.exe: "
                        + r.Count
                        + " eingebaute Texte sind geändert und kommen als Texte ("
                        + sprache
                        + ") in den Mod"
                        + (neuDazu == 0 && r.Count > 0 ? ", sie standen schon in global.res" : "")
                        + ". Die EXE selbst wird nicht mitgegeben.",
                    "sacred.exe: "
                        + r.Count
                        + " built-in texts were changed and go into the mod as texts ("
                        + sprache
                        + ")"
                        + (neuDazu == 0 && r.Count > 0 ? "; global.res already had them" : "")
                        + ". The EXE itself is not included."
                );
                if (strittig > 0)
                    z.Melde(
                        Stufe.Warnung,
                        strittig + " Texte lauten in sacred.exe anders als in global.res. Es gilt global.res.",
                        strittig + " texts differ between sacred.exe and global.res. The ones in global.res are used."
                    );
            }
            programm:
            if (!ProgrammGleich(a, oa, la, n, on, ln))
                z.Melde(
                    Stufe.Fehler,
                    "Am Programm sacred.exe selbst wurde etwas geändert (nicht nur Texte). Das kann ein Gear-Mod nicht mitbringen und fehlt im Paket.",
                    "The program sacred.exe itself was changed (not only its texts). A Gear mod cannot carry that; it is missing from the package."
                );
        }

        static bool ProgrammGleich(byte[] a, int oa, int la, byte[] n, int on, int ln)
        {
            int g = Math.Min(a.Length, n.Length),
                anders = 0;
            if (n.Length < a.Length)
                return false;
            for (int i = 0x1000; i < g; i++)
                if (a[i] != n[i] && !(i >= oa && i < oa + la) && !(i >= on && i < on + ln))
                    anders++;
            return anders <= 8;
        }

        void Balance()
        {
            var a = alt.Lies("bin\\Balance.bin");
            var n = neu.Lies("bin\\Balance.bin");
            if (a.Length != n.Length)
            {
                z.Melde(
                    Stufe.Fehler,
                    "Balance.bin hat eine andere Größe als im Original. Gear lehnt sie ab, sie fehlt im Paket.",
                    "Balance.bin has another size than the original. Gear refuses it, so it is left out."
                );
                return;
            }
            for (int i = 0; i < a.Length; i += 4)
                if (!Bin.Gleich(a, i, n, i, Math.Min(4, a.Length - i)))
                    z.BalanceStellen.Add(i / 4);
            z.Balance = n;
        }

        void Bildgruppen()
        {
            using (var sa = alt.Strom("PAK\\mixed.pak"))
            using (var sn = neu.Strom("PAK\\mixed.pak"))
            {
                var va = Verzeichnispak.Verzeichnis(sa, "MIX", "mixed.pak", out var k);
                var vn = Verzeichnispak.Verzeichnis(sn, "MIX", "mixed.pak", out _);
                z.Koepfe["PAK\\mixed.pak"] = k;
                int unklar = 0;
                for (int i = 0; i < vn.Length; i++)
                {
                    if (vn[i].Groesse == 0)
                        continue;
                    var n = Verzeichnispak.Inhalt(sn, vn[i]);
                    if (i < va.Length && va[i].Groesse == vn[i].Groesse && Bin.Gleich(Verzeichnispak.Inhalt(sa, va[i]), n))
                        continue;
                    if (i >= va.Length && Bin.LeerAb(n, 0, n.Length))
                        continue;
                    int u = Bildnamen(n);
                    if (i < va.Length && va[i].Groesse == n.Length && Bin.Gleich(Verzeichnispak.Inhalt(sa, va[i]), n))
                        continue;
                    unklar += u;
                    z.Bildgruppen[i] = n;
                }
                if (unklar > 0)
                    z.Melde(
                        Stufe.Warnung,
                        unklar + " Bildteile verweisen auf Bilder, die ich nicht zuordnen konnte. Sie können falsch aussehen.",
                        unklar + " sprite pieces point at textures I could not identify. They may look wrong."
                    );
            }
        }

        Dictionary<uint, string> bildname;
        uint bilderImOriginal;

        int Bildnamen(byte[] g)
        {
            if (bildname == null)
            {
                bildname = new Dictionary<uint, string>();
                uint erstes = 0;
                foreach (
                    var n in new[] { "PAK\\texture.pak" }.Concat(
                        Enumerable.Range(0, 16).Select(x => "PAK\\texture" + x.ToString("00") + ".pak")
                    )
                )
                {
                    var q =
                        neu.Hat(n) ? neu
                        : alt.Hat(n) ? alt
                        : null;
                    if (q == null)
                        continue;
                    using (var s = q.Strom(n))
                    {
                        var v = Verzeichnispak.Verzeichnis(s, "TEX", n, out _);
                        if (n == "PAK\\texture.pak")
                            bilderImOriginal = alt.Hat(n) ? AnzahlIn(alt, n) : (uint)v.Length;
                        else
                            for (int i = 1; i < v.Length; i++)
                                if (v[i].Groesse >= 32)
                                {
                                    var b = new byte[32];
                                    s.Position = v[i].Ort;
                                    Bin.GenauLesen(s, b, 0, 32);
                                    bildname[erstes + (uint)i] = Bin.Name(b, 0, 32);
                                }
                        erstes += (uint)v.Length;
                    }
                }
            }
            int unklar = 0;
            long teile = g.Length >= 16 ? Bin.U32(g, 0) : 0;
            for (int p = 0; p < teile && 16 + (p + 1) * 0x40 <= g.Length; p++)
            {
                int o = 16 + p * 0x40;
                uint nr = Bin.U32(g, o + 0x20);
                if (nr == 0 || nr < bilderImOriginal)
                    continue;
                if (!bildname.TryGetValue(nr, out var nm))
                {
                    unklar++;
                    continue;
                }
                for (int i = 0; i < 32; i++)
                    g[o + i] = 0;
                var b = Bin.Cp1252.GetBytes(nm);
                Buffer.BlockCopy(b, 0, g, o, Math.Min(31, b.Length));
                Bin.Setze32(g, o + 0x20, 0);
            }
            return unklar;
        }

        static uint AnzahlIn(Quelle q, string n)
        {
            using (var s = q.Strom(n))
            {
                var b = new byte[8];
                Bin.GenauLesen(s, b, 0, 8);
                return Bin.U32(b, 4);
            }
        }

        void Klangprofile()
        {
            using (var sa = alt.Strom("PAK\\sndProfiles.pak"))
            using (var sn = neu.Strom("PAK\\sndProfiles.pak"))
            {
                var va = Verzeichnispak.Verzeichnis(sa, "SPF", "sndProfiles.pak", out var k);
                var vn = Verzeichnispak.Verzeichnis(sn, "SPF", "sndProfiles.pak", out _);
                z.Koepfe["PAK\\sndProfiles.pak"] = k;
                int weg = 0;
                for (int i = 0; i < vn.Length && i < va.Length; i++)
                {
                    var n = Verzeichnispak.Inhalt(sn, vn[i]);
                    var a = Verzeichnispak.Inhalt(sa, va[i]);
                    if (n.Length != 0xB8 || Bin.Gleich(a, n))
                        continue;
                    if (n[0] == 0)
                    {
                        if (vn.Length == va.Length && a[0] != 0)
                            weg++;
                        continue;
                    }
                    z.Klangprofile[i] = n;
                }
                if (weg > 0)
                    z.Melde(
                        Stufe.Hinweis,
                        weg + " Klangprofile sind im geänderten Stand leer. Löschen kann ein Mod sie nicht.",
                        weg + " sound profiles are empty in the changed version. A mod cannot delete them."
                    );
            }
        }

        void Klaenge()
        {
            using (var sa = alt.Strom("PAK\\sound.pak"))
            using (var sn = neu.Strom("PAK\\sound.pak"))
            {
                var va = Verzeichnispak.Verzeichnis(sa, "SND", "sound.pak", out var k);
                var vn = Verzeichnispak.Verzeichnis(sn, "SND", "sound.pak", out _);
                z.Koepfe["PAK\\sound.pak"] = k;
                for (int i = 0; i < vn.Length; i++)
                {
                    var e = vn[i];
                    if (e.Groesse == 0 || e.Ort < 0x100)
                        continue;
                    var n = Verzeichnispak.Inhalt(sn, e);
                    if (
                        i < va.Length
                        && va[i].Groesse == e.Groesse
                        && va[i].Art == e.Art
                        && Bin.Gleich(Verzeichnispak.Inhalt(sa, va[i]), n)
                    )
                        continue;
                    if (e.Art != 0x20 && e.Art != 0x21)
                    {
                        z.Melde(
                            Stufe.Warnung,
                            "Klang " + i + " hat eine Art, die Gear nicht abspielt. Er fehlt im Paket.",
                            "Sound " + i + " has a type Gear does not play. It is left out."
                        );
                        continue;
                    }
                    int kopie = Array.FindIndex(va, x => x.Groesse == n.Length && Bin.Gleich(Verzeichnispak.Inhalt(sa, x), n));
                    if (kopie >= 0)
                    {
                        z.Melde(
                            Stufe.Fehler,
                            "Klang "
                                + i
                                + " ist eine Kopie von Klang "
                                + kopie
                                + " aus dem Spiel. Originaldaten gibt der Packer nicht weiter, er fehlt im Paket. Trage lieber im Klangprofil (sndProfiles.pak) die Nummer "
                                + kopie
                                + " ein.",
                            "Sound "
                                + i
                                + " is a copy of the game's sound "
                                + kopie
                                + ". The packer does not pass on original data, so it is left out. Put the number "
                                + kopie
                                + " into the sound profile (sndProfiles.pak) instead."
                        );
                        continue;
                    }
                    z.Klaenge[i] = new Klang { Art = e.Art, Daten = n };
                }
            }
        }

        void Skripte(string ordner)
        {
            var a = Skriptsatz.Lies(alt, ordner);
            var n = Skriptsatz.Lies(neu, ordner);
            var kurz = ordner.Substring(4);
            var r = new Skriptaenderung
            {
                Ordner = alt.Dateien.First(x => x.Equals(ordner + "\\StartCode.bin", StringComparison.OrdinalIgnoreCase)),
            };
            r.Ordner = Path.GetDirectoryName(r.Ordner);
            bool teil = n.Funktionen.Count < a.Funktionen.Count / 2;
            if (neu.Hat(ordner + "\\StartCode.bin"))
                r.Start = Dazu(a.Start, n.Start, kurz + "\\StartCode.bin", true);
            if (neu.Hat(ordner + "\\QuestCode.bin"))
                r.Quests = Dazu(a.Quests, n.Quests, kurz + "\\QuestCode.bin", false);
            if (neu.Hat(ordner + "\\questpoolcode.bin"))
                r.Pool = Dazu(a.Pool, n.Pool, kurz + "\\questpoolcode.bin", false);
            if (neu.Hat(ordner + "\\Vectoren.bin"))
            {
                var am = a.Funktionen.GroupBy(f => f.Name).ToDictionary(g => g.Key, g => g.ToList());
                var gesehen = new Dictionary<string, int>();
                int doppelt = 0;
                foreach (var f in n.Funktionen)
                {
                    gesehen.TryGetValue(f.Name, out var i);
                    gesehen[f.Name] = i + 1;
                    if (f.Name.Length == 0)
                        continue;
                    if (!am.TryGetValue(f.Name, out var l))
                    {
                        if (i == 0)
                            r.Funktionen.Add(f);
                        else
                            doppelt++;
                        continue;
                    }
                    if (i < l.Count ? l[i].Gleich(f) : l.Any(x => x.Gleich(f)))
                        continue;
                    if (i == 0)
                        r.Funktionen.Add(f);
                    else
                        doppelt++;
                }
                if (doppelt > 0)
                    z.Melde(
                        Stufe.Warnung,
                        kurz
                            + ": "
                            + doppelt
                            + " geänderte Funktionen gibt es unter demselben Namen mehrfach. Gear ersetzt nur die erste, diese fehlen.",
                        kurz
                            + ": "
                            + doppelt
                            + " changed functions exist more than once under the same name. Gear replaces only the first one; these are left out."
                    );
                if (!teil)
                {
                    int weg = am.Keys.Count(x => !gesehen.ContainsKey(x));
                    if (weg > 0)
                        z.Melde(
                            Stufe.Hinweis,
                            kurz + ": " + weg + " Funktionen fehlen im geänderten Stand. Löschen kann ein Mod sie nicht.",
                            kurz + ": " + weg + " functions are missing in the changed version. A mod cannot delete them."
                        );
                }
                var aq = new Dictionary<int, byte[]>();
                foreach (var q in a.Questsaetze)
                    if (!aq.ContainsKey(Skriptsatz.QuestNr(q)))
                        aq[Skriptsatz.QuestNr(q)] = q;
                var nq = new HashSet<int>();
                foreach (var q in n.Questsaetze)
                {
                    int id = Skriptsatz.QuestNr(q);
                    if (id == 0 || !nq.Add(id))
                        continue;
                    if (!aq.TryGetValue(id, out var x) || !Skriptsatz.QuestGleich(x, q))
                        r.Questsaetze.Add(q);
                }
                if (!teil && !Bin.Gleich(a.Rest, n.Rest))
                    z.Melde(
                        Stufe.Warnung,
                        kurz + ": Die Gebietstabelle am Ende von Vectoren.bin ist geändert. Die mischt Gear nicht, die Änderung fehlt.",
                        kurz
                            + ": the region table at the end of Vectoren.bin was changed. Gear does not merge it, so the change is left out."
                    );
            }
            if (!r.Leer)
                z.Skripte[r.Ordner] = r;
        }

        sealed class Satz : IEquatable<Satz>
        {
            readonly byte[] d;
            readonly int h;
            public readonly Befehl B;

            public Satz(byte[] quelle, Befehl b)
            {
                B = b;
                d = Bin.Teil(quelle, b.Ort, b.Laenge);
                if (b.Op == Skript.OpDialoge && b.Laenge == 84)
                    Bin.Setze32(d, 4 + 68, 0);
                uint c = Bin.Crc32(d);
                h = (int)c;
            }

            public bool Equals(Satz o) => o != null && h == o.h && Bin.Gleich(d, o.d);

            public override bool Equals(object o) => Equals(o as Satz);

            public override int GetHashCode() => h;
        }

        static readonly Regex w77marke = new Regex(@"^SME_\w+_(Begin|End)$", RegexOptions.CultureInvariant);

        static bool Belanglos(byte[] d, Befehl b) =>
            b.Op == Skript.OpNichts
            || b.Op == Skript.OpDefPos && Skript.Argumente(d, b).Any(a => a.Art == Argart.Text && w77marke.IsMatch(Skript.Text(d, a)));

        byte[] Dazu(byte[] a, byte[] n, string name, bool start)
        {
            if (Bin.Gleich(a, n))
                return new byte[0];
            var r = new Schreiber();
            bool hinten = n.Length >= a.Length && Bin.Gleich(a, 0, n, 0, a.Length);
            if (!hinten && n.Length < a.Length / 2)
            {
                var da = new HashSet<Satz>(Skript.Befehle(a).Select(b => new Satz(a, b)));
                foreach (var b in Skript.Befehle(n))
                    if (!Belanglos(n, b) && !da.Contains(new Satz(n, b)))
                        r.Bytes(n, b.Ort, b.Laenge);
                return r.Fertig();
            }
            var zahl = new Dictionary<Satz, int>();
            var weg = new List<string>();
            int mitten = 0,
                ende = -1;
            if (Skript.Lesbar(n) != n.Length)
                z.Melde(
                    Stufe.Warnung,
                    name + ": Am Ende stehen Daten, die kein Befehl sind. Sie fehlen.",
                    name + ": the end holds data that is no command. It is left out."
                );
            foreach (var b in Skript.Befehle(a))
            {
                var s = new Satz(a, b);
                zahl[s] = (zahl.TryGetValue(s, out var k) ? k : 0) + 1;
            }
            var neuS = Skript.Befehle(n).Select(b => new Satz(n, b)).ToList();
            var dazu = new List<int>();
            for (int i = 0; i < neuS.Count; i++)
            {
                if (zahl.TryGetValue(neuS[i], out var k) && k > 0)
                {
                    zahl[neuS[i]] = k - 1;
                    ende = i;
                }
                else
                    dazu.Add(i);
            }
            foreach (int i in dazu)
            {
                var b = neuS[i].B;
                if (Belanglos(n, b))
                    continue;
                if (i < ende)
                    mitten++;
                r.Bytes(n, b.Ort, b.Laenge);
            }
            foreach (var b in Skript.Befehle(a))
            {
                var s = new Satz(a, b);
                if (zahl[s] > 0)
                {
                    zahl[s]--;
                    if (!Belanglos(a, b))
                        weg.Add(Skript.Zeige(a, b));
                }
            }
            if (weg.Count > 0)
                z.Melde(
                    Stufe.Warnung,
                    name
                        + ": "
                        + weg.Count
                        + " Startbefehle des Originals sind geändert oder entfernt. Gear kann nur neue anhängen, die alten laufen weiter. Beispiel: "
                        + weg[0],
                    name
                        + ": "
                        + weg.Count
                        + " start commands of the original were changed or removed. Gear can only add new ones, the old ones still run. Example: "
                        + weg[0]
                );
            if (mitten > 0)
                z.Melde(
                    Stufe.Hinweis,
                    name + ": " + mitten + " neue Startbefehle standen mitten im Original und laufen jetzt am Ende.",
                    name + ": " + mitten + " new start commands were in the middle of the original and now run at the end."
                );
            return r.Fertig();
        }

        void Welt(Func<string, bool> da, HashSet<string> erledigt)
        {
            if (da("World\\Static.PAK"))
                using (var sa = alt.Strom("World\\Static.PAK"))
                using (var sn = neu.Strom("World\\Static.PAK"))
                {
                    var va = Verzeichnispak.Verzeichnis(sa, "OBJ", "Static.PAK", out var k);
                    var vn = Verzeichnispak.Verzeichnis(sn, "OBJ", "Static.PAK", out _);
                    z.Koepfe["World\\Static.PAK"] = k;
                    bool klein = vn.Length < va.Length / 2;
                    int falsch = 0;
                    var pa = new byte[64];
                    var pn = new byte[64];
                    for (int i = 0; i < vn.Length; i++)
                    {
                        if (vn[i].Groesse != 64)
                            continue;
                        sn.Position = vn[i].Ort;
                        Bin.GenauLesen(sn, pn, 0, 64);
                        uint nr = klein ? Bin.U32(pn, 0) : (uint)i;
                        if (nr < va.Length && va[nr].Groesse == 64)
                        {
                            sa.Position = va[nr].Ort;
                            Bin.GenauLesen(sa, pa, 0, 64);
                            if (Bin.Gleich(pa, pn))
                                continue;
                        }
                        else if (!klein && Bin.LeerAb(pn, 0, 64))
                            continue;
                        var s = (byte[])pn.Clone();
                        if (Bin.U32(s, 0) != nr)
                        {
                            falsch++;
                            Bin.Setze32(s, 0, nr);
                        }
                        z.Objekte[nr] = s;
                    }
                    if (falsch > 0)
                        z.Melde(
                            Stufe.Hinweis,
                            falsch + " Weltobjekte trugen eine falsche eigene Nummer. Sie ist berichtigt.",
                            falsch + " world objects had a wrong number of their own. It was corrected."
                        );
                }
            bool boden = da("World\\Floor.PAK");
            erledigt.Add("World\\sectors.wldx");
            if (neu.Hat("World\\sectors.keyx") != neu.Hat("World\\sectors.wldx"))
            {
                bool k = neu.Hat("World\\sectors.keyx");
                var n = k ? "World\\sectors.keyx" : "World\\sectors.wldx";
                erledigt.Add(n);
                if (alt.Hat(n) && !Quelle.Gleich(alt, neu, n))
                    z.Melde(
                        Stufe.Fehler,
                        "sectors.keyx und sectors.wldx gehören zusammen, in deiner Auswahl fehlt "
                            + (k ? "sectors.wldx" : "sectors.keyx")
                            + ". Die geänderten Kartenfelder fehlen im Paket.",
                        "sectors.keyx and sectors.wldx belong together, your selection lacks "
                            + (k ? "sectors.wldx" : "sectors.keyx")
                            + ". The changed map sectors are missing from the package."
                    );
            }
            if (
                neu.Hat("World\\sectors.keyx")
                && neu.Hat("World\\sectors.wldx")
                && (da("World\\sectors.keyx") | !Quelle.Gleich(alt, neu, "World\\sectors.wldx"))
            )
                using (var wa = alt.Strom("World\\sectors.wldx"))
                using (var wn = neu.Strom("World\\sectors.wldx"))
                {
                    stand("World\\sectors.wldx");
                    var ka = alt.Lies("World\\sectors.keyx");
                    z.Koepfe["World\\sectors.keyx"] = Bin.Teil(ka, 0, 0x100);
                    var a = Sektor.LiesSaetze(ka);
                    foreach (var s in Sektor.LiesSaetze(neu.Lies("World\\sectors.keyx")))
                    {
                        var n = new Sektor { Satz = s.Value, Strom = Sektor.LiesStrom(wn, s.Value) };
                        if (a.TryGetValue(s.Key, out var x) && n.Gleich(new Sektor { Satz = x, Strom = Sektor.LiesStrom(wa, x) }))
                            continue;
                        z.Sektoren[s.Key] = n;
                    }
                    uint letzte = a.Keys.Max();
                    var voll = new HashSet<uint>(a.Values.Select(x => Bin.U32(x, 0x20)));
                    var weg = new List<string>();
                    foreach (var x in z.Sektoren.Values.Where(x => !a.ContainsKey(x.Nr)).ToList())
                    {
                        if (Sektor.NimmtGear(x, letzte, voll))
                        {
                            letzte = x.Nr;
                            voll.Add(x.Zelle);
                        }
                        else
                        {
                            weg.Add(x.Spalte + "/" + x.Zeile);
                            z.Sektoren.Remove(x.Nr);
                        }
                    }
                    if (weg.Count > 0)
                        z.Melde(
                            Stufe.Fehler,
                            "Diese neuen Kartenfelder nimmt Gear nicht: "
                                + string.Join(", ", weg.Take(6))
                                + (weg.Count > 6 ? " ..." : "")
                                + ". Neue Felder brauchen fortlaufende Nummern direkt nach der letzten des Spiels und eine leere Stelle auf der Karte. Sie fehlen im Paket.",
                            "Gear does not accept these new map sectors: "
                                + string.Join(", ", weg.Take(6))
                                + (weg.Count > 6 ? " ..." : "")
                                + ". New sectors need consecutive numbers right after the last one of the game and an empty spot on the map. They are missing from the package."
                        );

                    var zellen = new HashSet<uint>(a.Values.Select(x => Bin.U32(x, 0x20)).Concat(z.Sektoren.Values.Select(x => x.Zelle)));
                    var rand = z
                        .Sektoren.Values.Where(x =>
                            !a.ContainsKey(x.Nr)
                            && new[] { -101, -100, -99, -1, 1, 99, 100, 101 }.Any(d => !zellen.Contains((uint)((int)x.Zelle + d)))
                        )
                        .Select(x => x.Spalte + "/" + x.Zeile)
                        .ToList();
                    if (rand.Count > 0)
                        z.Melde(
                            Stufe.Warnung,
                            "Neue Kartenfelder ohne Nachbarn: "
                                + string.Join(", ", rand.Take(6))
                                + (rand.Count > 6 ? " ..." : "")
                                + ". Kommt das Bild dort über den Rand, stürzt das Spiel ab. Lege rundherum weitere Felder an und lass Helden nur in der Mitte ankommen.",
                            "New map sectors without neighbors: "
                                + string.Join(", ", rand.Take(6))
                                + (rand.Count > 6 ? " ..." : "")
                                + ". If the view passes the edge there, the game crashes. Add more sectors around them and let heroes arrive only in the middle."
                        );
                }
            if (boden)
                Bodenschichten.Anpassen(alt, neu, z, stand);
        }

        void Gegenstandstypen()
        {
            using (var sa = alt.Strom("PAK\\Items.pak"))
            using (var sn = neu.Strom("PAK\\Items.pak"))
            {
                var va = Verzeichnispak.Verzeichnis(sa, "ITM", "Items.pak", out var k);
                var vn = Verzeichnispak.Verzeichnis(sn, "ITM", "Items.pak", out _);
                var l = new List<KeyValuePair<uint, byte[]>> { new KeyValuePair<uint, byte[]>(0, new byte[128]) };
                for (int i = 1; i < vn.Length; i++)
                {
                    if (vn[i].Groesse != 128)
                        continue;
                    var n = Verzeichnispak.Inhalt(sn, vn[i]);
                    if (i < va.Length && va[i].Art == vn[i].Art && Bin.Gleich(Verzeichnispak.Inhalt(sa, va[i]), n))
                        continue;
                    Bin.Setze16(n, 0x76, i);
                    l.Add(new KeyValuePair<uint, byte[]>(vn[i].Art, n));
                }
                if (l.Count > 1)
                {
                    z.Zusatzpaks["PAK\\ITEMS99.PAK"] = Verzeichnispak.Schreibe(k, l);
                    z.Melde(
                        Stufe.Gut,
                        "Items.pak: Geänderte Gegenstandstypen kommen in ein kleines Zusatz-Pak (" + (l.Count - 1) + ").",
                        "Items.pak: changed item types go into a small add-on pak (" + (l.Count - 1) + ")."
                    );
                }
            }
        }

        void Einzeln(string n)
        {
            if (alt.Laenge(n) > 64 << 20 || neu.Laenge(n) > 64 << 20)
            {
                Fehlt(n);
                return;
            }
            var a = alt.Lies(n);
            var b = neu.Lies(n);
            var f = new Flicken { Groesse = a.Length, Crc = Bin.Crc32(a) };
            if (a.Length != b.Length)
                f.Stellen = Unterschiede(a, b);
            else
                for (int i = 0; i < a.Length; )
                {
                    if (a[i] == b[i])
                    {
                        i++;
                        continue;
                    }
                    int e = i + 1,
                        gleich = 0;
                    while (e + gleich < a.Length && gleich < 8)
                    {
                        if (a[e + gleich] == b[e + gleich])
                            gleich++;
                        else
                        {
                            e += gleich + 1;
                            gleich = 0;
                        }
                    }
                    f.Stellen.Add(
                        new Flickstelle
                        {
                            Ort = i,
                            Weg = e - i,
                            Neu = Bin.Teil(b, i, e - i),
                        }
                    );
                    i = e;
                }
            if (EigeneDatei.IsMatch(n) && ((long)f.Bytes * 10 > 7L * b.Length || f.Bytes > 1 << 20))
            {
                Ganz(n);
                return;
            }
            if (f.Bytes > 1 << 20 || f.Stellen.Count > 20000)
            {
                Fehlt(n);
                return;
            }
            string de = f.Bytes == 0 ? "nur Weggelassenes"
                : f.Bytes == 1 ? "1 Byte"
                : f.Bytes + " Bytes",
                en = f.Bytes == 0 ? "only left out parts"
                : f.Bytes == 1 ? "1 byte"
                : f.Bytes + " bytes";
            z.Bytes[n] = f;
            z.Melde(
                Stufe.Warnung,
                n
                    + " kann Gear nicht mischen. Der Unterschied ("
                    + de
                    + ") kommt als Flicken mit. Das klappt nur, solange kein zweiter Mod dieselbe Datei ändert, und nur mit genau dieser Originaldatei.",
                "Gear cannot merge "
                    + n
                    + ". The difference ("
                    + en
                    + ") is included as a patch. That works only while no second mod changes the same file, and only with exactly this original file."
            );
        }

        static List<Flickstelle> Unterschiede(byte[] a, byte[] b)
        {
            const int K = 8,
                Genug = 32;
            int min = Math.Min(a.Length, b.Length),
                vor = 0,
                hin = 0;
            while (vor < min && a[vor] == b[vor])
                vor++;
            while (hin < min - vor && a[a.Length - 1 - hin] == b[b.Length - 1 - hin])
                hin++;
            int ea = a.Length - hin,
                eb = b.Length - hin,
                ia = vor,
                ab = vor,
                ib = vor,
                schritt = Math.Max(K, (ea - vor) / 1000000);
            var r = new List<Flickstelle>();
            var orte = new Dictionary<ulong, List<int>>();
            for (int p = vor; p + K <= ea; p += schritt)
            {
                var k = BitConverter.ToUInt64(a, p);
                if (!orte.TryGetValue(k, out var l))
                    orte[k] = l = new List<int>(1);
                l.Add(p);
            }
            while (ib + K <= eb)
            {
                int bv = 0,
                    bn = 0,
                    bp = -1;
                if (orte.TryGetValue(BitConverter.ToUInt64(b, ib), out var l))
                {
                    int i = l.BinarySearch(ia);
                    if (i < 0)
                        i = ~i;
                    for (int n = 0; i < l.Count && n < 32 && bv + bn < Genug; i++, n++)
                    {
                        int p = l[i],
                            v = 0,
                            w = K;
                        while (ib - v > ab && p - v > ia && a[p - v - 1] == b[ib - v - 1])
                            v++;
                        while (p + w < ea && ib + w < eb && a[p + w] == b[ib + w])
                            w++;
                        if (v + w > bv + bn && v + w >= (p - v - ia) / 4)
                        {
                            bv = v;
                            bn = w;
                            bp = p;
                        }
                    }
                }
                if (bv + bn < 16)
                {
                    ib++;
                    continue;
                }
                if (bp - bv > ia || ib - bv > ab)
                    r.Add(
                        new Flickstelle
                        {
                            Ort = ia,
                            Weg = bp - bv - ia,
                            Neu = Bin.Teil(b, ab, ib - bv - ab),
                        }
                    );
                ia = bp + bn;
                ib += bn;
                ab = ib;
            }
            if (ea > ia || eb > ab)
                r.Add(
                    new Flickstelle
                    {
                        Ort = ia,
                        Weg = ea - ia,
                        Neu = Bin.Teil(b, ab, eb - ab),
                    }
                );
            return r;
        }

        public static readonly Regex EigeneDatei = new Regex(
            @"^((font|mp3|movie)\\[^\\]+|credits2?\.txt|global\.txt)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        );

        static double AusOriginal(byte[] d, byte[] o)
        {
            const int L = 32;
            if (d.Length < 4 * L || o.Length < L)
                return 0;
            int schritt = Math.Max(L, d.Length / 2000);
            var proben = new Dictionary<ulong, List<int>>();
            int n = 0,
                da = 0;
            for (int i = 0; i + L <= d.Length; i += schritt)
            {
                if (Bin.LeerAb(d, i, L))
                    continue;
                var k = BitConverter.ToUInt64(d, i);
                if (!proben.TryGetValue(k, out var l))
                    proben[k] = l = new List<int>(1);
                l.Add(i);
                n++;
            }
            for (int i = 0; i + L <= o.Length && proben.Count > 0; i++)
                if (proben.TryGetValue(BitConverter.ToUInt64(o, i), out var l))
                {
                    da += l.RemoveAll(p => Bin.Gleich(d, p, o, i, L));
                    if (l.Count == 0)
                        proben.Remove(BitConverter.ToUInt64(o, i));
                }
            return n == 0 ? 0 : (double)da / n;
        }

        void Ganz(string n)
        {
            if (neu.Laenge(n) > 256 << 20)
            {
                Fehlt(n);
                return;
            }
            var d = neu.Lies(n);
            var gleich = alt.Dateien.FirstOrDefault(x => EigeneDatei.IsMatch(x) && alt.Laenge(x) == d.Length && Bin.Gleich(alt.Lies(x), d));
            if (gleich != null)
            {
                z.Melde(
                    Stufe.Fehler,
                    n
                        + " ist eine Kopie von "
                        + gleich
                        + " aus dem Spiel. Originaldateien gibt der Packer nicht weiter, sie fehlt im Paket.",
                    n
                        + " is a copy of the game's "
                        + gleich
                        + ". The packer does not pass on original files, so it is missing from the package."
                );
                return;
            }
            if (alt.Hat(n) && AusOriginal(d, alt.Lies(n)) > 0.3)
            {
                z.Melde(
                    Stufe.Fehler,
                    n
                        + " besteht zu großen Teilen aus der Originaldatei des Spiels. Originaldaten gibt der Packer nicht weiter, die Datei fehlt im Paket.",
                    n
                        + " consists largely of the game's original file. The packer does not pass on original data, so the file is missing from the package."
                );
                return;
            }
            z.Dateien[n] = d;
            z.Melde(
                Stufe.Hinweis,
                n + " kommt als ganze Datei mit. Tauschen zwei Mods dieselbe Datei aus, gilt nur eine davon.",
                n + " is included as a whole file. If two mods replace the same file, only one of them counts."
            );
        }

        void Fehlt(string n)
        {
            var g = n.ToLowerInvariant();
            if (g == "pak\\texture.pak")
                z.Melde(
                    Stufe.Fehler,
                    "texture.pak ist geändert. Eigene Bilder gehören in ein Zusatz-Pak (TEXTURE04.PAK bis TEXTURE15.PAK). Die Änderung fehlt im Paket.",
                    "texture.pak was changed. Your own images belong in an add-on pak (TEXTURE04.PAK to TEXTURE15.PAK). The change is missing from the package."
                );
            else
                z.Melde(
                    Stufe.Fehler,
                    n
                        + " ist geändert, aber Gear kann diese Datei nicht mischen und der Unterschied ist zu groß für einen Flicken. Die Änderung fehlt im Paket.",
                    n
                        + " was changed, but Gear cannot merge this file and the difference is too big for a patch. The change is missing from the package."
                );
        }
    }
}
