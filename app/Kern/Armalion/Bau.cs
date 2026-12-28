using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public sealed class Schritt
    {
        public readonly string De,
            En;
        public readonly Action<Bau> Tun;

        public Schritt(string de, string en, Action<Bau> tun)
        {
            De = de;
            En = en;
            Tun = tun;
        }
    }

    public sealed class Bau
    {
        public const int Fassung = 5;

        public static readonly List<Schritt> Schritte = new List<Schritt>
        {
            new Schritt("Die Helden lernen ihre Bewegungen …", "The heroes learn their motions …", Bewegungen.Reparieren),
            new Schritt("Die Abstürze werden behoben …", "Fixing the crashes …", Programmstellen.Reparieren),
            new Schritt("Die Skripte werden berichtigt …", "Correcting the scripts …", Skriptstellen.Reparieren),
            new Schritt("Die Gegenstände werden berichtigt …", "Correcting the items …", Datenstellen.Reparieren),
            new Schritt("Die kleine Karte wird ergänzt …", "Completing the small map …", Karten.Reparieren),
            new Schritt("Die Menüs werden ergänzt …", "Completing the menus …", Menuestellen.Reparieren),
        };

        public readonly string Sep,
            Dez,
            Neu;
        public readonly CancellationToken Halt;
        readonly StringBuilder protokoll = new StringBuilder();

        Bau(Armaort o, string neu, CancellationToken halt)
        {
            Sep = o.Sep;
            Dez = o.Dez;
            Neu = neu;
            Halt = halt;
        }

        public string Pfad(string datei) => Path.Combine(Neu, datei);

        public byte[] Lesen(string datei) => File.ReadAllBytes(Pfad(datei));

        public void Schreiben(string datei, byte[] d) => File.WriteAllBytes(Pfad(datei), d);

        public void Loeschen(string datei) => File.Delete(Pfad(datei));

        public byte[] Original(string id, string datei, string sha = null)
        {
            var d = Dateien.Lesen(Path.Combine(id == "sep" ? Sep : Dez, datei));
            if (sha != null && Fassungen.Sha(d) != sha)
                throw new HinweisFehler(
                    Fassungen.Name(id)
                        + ": "
                        + T.X(
                            "Diese Datei ist verändert oder beschädigt, deshalb baue ich nicht: ",
                            "This file is changed or damaged, so I do not build: "
                        )
                        + datei
                );
            return d;
        }

        public void Sagen(string zeile) => protokoll.Append("  ").Append(zeile).Append("\r\n");

        static readonly object riegel = new object();

        public static string Machen(Armaort o, Action<string, double> melden, CancellationToken halt)
        {
            lock (riegel)
            {
                if (o.Dez != null && o.Sep != null)
                {
                    var w = Fassungen.ImWeg(o);
                    if (w != null)
                        throw new HinweisFehler(w);
                }
                if (o.Fehlt.Count > 0)
                    throw new HinweisFehler(string.Join("\n", o.Fehlt));
                Starter.MussAusSein(o.Ordner.Concat(new[] { o.Ziel }));
                Retten(o.Ziel);
                string sicherung = null;
                var neu = o.Ziel + Fassungen.Neu;
                var b = new Bau(o, neu, halt);
                try
                {
                    if (File.Exists(neu) || Directory.Exists(neu) && !Wegwerfbar(neu))
                        throw new HinweisFehler(
                            T.X("Dieser Ordner ist im Weg, bitte benenne ihn um: ", "This folder is in the way, please rename it: ") + neu
                        );
                    Weg(neu);
                    Weg(o.Ziel + Fassungen.Alt, true);
                    var dateien = Alles(o.Dez).ToList();
                    long gesamt = dateien.Sum(f => f.Length),
                        fertig = 0;
                    var wurzel = Path.GetPathRoot(o.Ziel);
                    if (!wurzel.StartsWith(@"\\") && new DriveInfo(wurzel).AvailableFreeSpace < gesamt + (200L << 20))
                        throw new HinweisFehler(
                            T.X("Auf dem Laufwerk ist zu wenig Platz. Ich brauche ", "There is not enough space on the drive. I need ")
                                + Dateien.Groesse(gesamt + (200L << 20))
                                + "."
                        );
                    if (Directory.Exists(o.Ziel))
                    {
                        melden(T.X("Deine Spielstände werden gesichert …", "Backing up your saves …"), 0);
                        sicherung = Armastaende.Sichern(o.Ziel, "bau");
                    }
                    Dateien.Schritt?.Invoke("armalion-anfang");
                    Directory.CreateDirectory(neu);
                    b.Schreiben(Fassungen.Protokoll, Encoding.UTF8.GetBytes(Unfertig));
                    var kopieren = T.X("Die Fassung vom Dezember wird kopiert …", "Copying the December version …");
                    melden(kopieren, 0);
                    foreach (var d in Ordner(o.Dez))
                        Directory.CreateDirectory(Path.Combine(neu, d));
                    foreach (var f in dateien)
                    {
                        halt.ThrowIfCancellationRequested();
                        Kopieren(f.FullName, Path.Combine(neu, Unter(o.Dez, f.FullName)));
                        fertig += f.Length;
                        melden(kopieren, 0.7 * fertig / Math.Max(1, gesamt));
                    }
                    for (int i = 0; i < Schritte.Count; i++)
                    {
                        halt.ThrowIfCancellationRequested();
                        var s = Schritte[i];
                        Dateien.Schritt?.Invoke("armalion-schritt" + i);
                        melden(T.X(s.De, s.En), 0.7 + 0.28 * i / Schritte.Count);
                        b.protokoll.Append("\r\n" + T.X(s.De, s.En).TrimEnd('…', ' ') + "\r\n");
                        try
                        {
                            s.Tun(b);
                        }
                        catch (Exception e)
                            when (e is InvalidDataException
                                || e is ArgumentException
                                || e is IndexOutOfRangeException
                                || e is InvalidOperationException
                                || e is OverflowException
                            )
                        {
                            throw new HinweisFehler(
                                T.X(
                                    "Die Spieldaten sind anders als erwartet, deshalb baue ich nicht. Stelle: ",
                                    "The game data is different from what I expect, so I do not build. Place: "
                                ) + e.Message,
                                e
                            );
                        }
                    }
                    melden(T.X("Fast fertig …", "Almost done …"), 0.98);
                    b.Schreiben("LIESMICH.txt", new UTF8Encoding(false).GetBytes(Liesmich()));
                    b.Schreiben(Fassungen.Fassungsdatei, Encoding.ASCII.GetBytes(Fassung + "\r\n"));
                    halt.ThrowIfCancellationRequested();

                    Starter.MussAusSein(new[] { o.Ziel });
                    var mit = Eigenes(o, neu);
                    foreach (var f in mit)
                    {
                        var z = Path.Combine(neu, f);
                        Directory.CreateDirectory(Path.GetDirectoryName(z));
                        Kopieren(Path.Combine(o.Ziel, f), z, true);
                    }
                    if (mit.Count > 0)
                        b.protokoll.Append(
                            "\r\n" + T.X("Von dir behalten", "Kept from you") + "\r\n  " + string.Join("\r\n  ", mit) + "\r\n"
                        );
                    b.Schreiben(Fassungen.Protokoll, new UTF8Encoding(false).GetBytes(Kopf() + b.protokoll));
                    Tauschen(o.Ziel, neu);
                    melden(T.X("Fertig.", "Done."), 1);
                    return sicherung;
                }
                catch (Exception e)
                {
                    try
                    {
                        if (Directory.Exists(neu) && Wegwerfbar(neu))
                            Weg(neu);
                    }
                    catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { }
                    if (e is IOException && (e.HResult & 0xFFFF) is int nr && (nr == 32 || nr == 33))
                        throw Belegt(e);
                    if (e is IOException || e is UnauthorizedAccessException)
                        throw new HinweisFehler(
                            T.X("Das Bauen hat nicht geklappt: ", "Building did not work: ")
                                + e.Message
                                + "\n"
                                + (
                                    Directory.Exists(o.Ziel)
                                        ? T.X("Deine bisherige Fassung ist unverändert.", "Your existing version is unchanged.")
                                        : T.X("Es wurde nichts verändert.", "Nothing was changed.")
                                ),
                            e
                        );
                    throw;
                }
            }
        }

        const string Unfertig = "Dieser Ordner wird gerade gebaut. / This folder is being built.\r\n";

        static bool Link(string p) => (File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0;

        static string Unter(string wurzel, string p) => p.Substring(wurzel.TrimEnd('\\').Length + 1);

        static IEnumerable<string> OrdnerVoll(string p)
        {
            foreach (var d in Directory.GetDirectories(p))
            {
                if (Link(d))
                    continue;
                yield return d;
                foreach (var x in OrdnerVoll(d))
                    yield return x;
            }
        }

        static IEnumerable<string> Ordner(string p) => OrdnerVoll(p).Select(d => Unter(p, d));

        static IEnumerable<FileInfo> Alles(string p) => new[] { p }.Concat(OrdnerVoll(p)).SelectMany(d => new DirectoryInfo(d).GetFiles());

        static void Kopieren(string von, string nach, bool sicher = false)
        {
            if (sicher)
            {
                var d = Dateien.Lesen(von);
                if (File.Exists(nach))
                    File.Delete(nach);
                Dateien.Daneben(nach, d);
                File.SetLastWriteTimeUtc(nach, File.GetLastWriteTimeUtc(von));
                return;
            }
            try
            {
                File.Copy(von, nach, true);
            }
            catch (IOException) when (!File.Exists(nach) || new FileInfo(nach).Length == 0)
            {
                File.WriteAllBytes(nach, Dateien.Lesen(von));
            }
            var a = File.GetAttributes(nach);
            if ((a & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(nach, a & ~FileAttributes.ReadOnly);
        }

        internal static void Weg(string ordner, bool protokollZuerst = false)
        {
            if (!Directory.Exists(ordner))
                return;
            if (Link(ordner))
            {
                Directory.Delete(ordner);
                return;
            }
            if (protokollZuerst)
                File.Delete(Path.Combine(ordner, Fassungen.Protokoll));
            foreach (var f in Directory.GetFiles(ordner))
            {
                var a = File.GetAttributes(f);
                if ((a & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(f, a & ~FileAttributes.ReadOnly);
                File.Delete(f);
            }
            foreach (var d in Directory.GetDirectories(ordner))
                Weg(d);
            Nochmal(() => Directory.Delete(ordner));
        }

        static bool Wegwerfbar(string p) =>
            !Link(p) && (!Directory.EnumerateFileSystemEntries(p).Any() || File.Exists(Path.Combine(p, Fassungen.Protokoll)));

        internal static void Nochmal(Action tu)
        {
            for (int i = 0; ; i++)
                try
                {
                    tu();
                    return;
                }
                catch (Exception e) when (i < 20 && (e is IOException || e is UnauthorizedAccessException))
                {
                    Thread.Sleep(150);
                }
        }

        static HinweisFehler Belegt(Exception e) =>
            new HinweisFehler(
                T.X(
                    "Ein anderes Programm benutzt gerade eine Datei von Armalion. Beende Armalion, schließ offene Dateien und Ordner daraus und versuch es noch einmal. Es wurde nichts verändert.",
                    "Another program is using a file of Armalion. Quit Armalion, close open files and folders from it and try again. Nothing was changed."
                ),
                e
            );

        static void Tauschen(string ziel, string neu)
        {
            var alt = ziel + Fassungen.Alt;
            bool da = Directory.Exists(ziel);
            if (da)
                try
                {
                    Nochmal(() => Directory.Move(ziel, alt));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    throw Belegt(e);
                }
            try
            {
                Dateien.Schritt?.Invoke("armalion-tausch");
                Nochmal(() => Directory.Move(neu, ziel));
            }
            catch
            {
                if (da)
                    Nochmal(() => Directory.Move(alt, ziel));
                throw;
            }
            try
            {
                Weg(alt, true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        public static void Retten(string ziel)
        {
            var alt = ziel + Fassungen.Alt;
            if (!Directory.Exists(ziel) && Directory.Exists(alt) && File.Exists(Path.Combine(alt, Fassungen.Protokoll)))
                Nochmal(() => Directory.Move(alt, ziel));
        }

        static List<string> Eigenes(Armaort o, string neu)
        {
            var l = new List<string>();
            if (!Directory.Exists(o.Ziel))
                return l;
            foreach (var f in Alles(o.Ziel))
            {
                var u = Unter(o.Ziel, f.FullName);
                if (u.EndsWith(Armastaende.Beiseite, StringComparison.OrdinalIgnoreCase))
                    continue;
                var oben = u.Split('\\')[0].ToLowerInvariant();
                bool unten = u.Contains("\\");
                if (unten && oben == "save")
                {
                    var q = Path.Combine(o.Dez, u);
                    if (
                        !File.Exists(q)
                        || new FileInfo(q).Length != f.Length
                        || !File.ReadAllBytes(q).SequenceEqual(Dateien.Lesen(f.FullName))
                    )
                        l.Add(u);
                }
                else if (!(unten && (oben == "pak" || oben == "scripts" || oben == "world")) && !File.Exists(Path.Combine(neu, u)))
                    l.Add(u);
            }
            return l;
        }

        static string Kopf() =>
            T.X("Was an dieser Fassung von Armalion geändert ist", "What is changed in this version of Armalion")
            + "\r\n"
            + T.X("Reparatur Nummer ", "Repair number ")
            + Fassung
            + ", "
            + T.X(
                "gebaut mit dem Heldenbuch aus den Fassungen vom 11.12.2001 und 20.09.2001",
                "built by the hero book from the versions of 11 Dec 2001 and 20 Sep 2001"
            )
            + "\r\n";

        static string Liesmich() =>
            T.X(
                    @"ARMALION REPARIERT (Prototyp vom 11. Dezember 2001)

STARTEN
  Im Heldenbuch auf der Seite Armalion.
  Dort wählst du auch Vollbild oder Fenster. Esc überspringt den Vorspann.

WAS JETZT GEHT
  - Alle 12 Helden haben ihre Bewegungen: schlagen, abwehren, schleichen,
    kriechen, springen, aufheben, zaubern, sterben. Sie stammen aus der
    September-Fassung von Armalion, nichts kommt aus Sacred.
  - Bogen und Armbrust stürzen nicht mehr ab.
  - Spielstände gehen nicht mehr kaputt.
  - Die Skelettgruft zeigt keine Fehlerfenster mehr.
  - Beim Beenden bleibt das Spiel nicht mehr hängen.
  - Vollbild und großes Fenster, auch auf 4K. Die Maus sitzt richtig.
  - Der Vorspann friert nicht mehr ein, wenn du aus dem Fenster klickst.
  - Reiten geht, mit allen Helden.
  - Die kleine Karte ist in der Skelettgruft nicht mehr weiß.
  - Laden hängt nicht mehr: Jedes Fenster hat einen Weg zurück, auch mit Esc.
  - Ein neuer Held überschreibt nicht mehr den Spielstand des vorigen.

WAS NOCH NICHT GEHT
  - Es bleibt ein Prototyp: Nur der Anfang der Geschichte ist da, viele
    Aufgaben und Texte fehlen.
  - Vom Pferd aus kämpfen.
  - Durchgespielt hat es noch niemand.

STEUERUNG
  Linksklick   laufen, Gegner angreifen, aufheben
  J            Schlag auf der Stelle
  Pferd        anklicken: aufsteigen, Umschalt und Klick: absteigen
  Z, X         schnell speichern, wieder laden
  V            Zoom
  Tab halten   große Karte
  Esc          Menü mit Speichern und Laden, eine Stufe zurück

ZURÜCK ZUM ORIGINAL
  Die Ordner der zwei Originale sind unverändert. Dieser Ordner lässt sich
  im Heldenbuch jederzeit neu bauen, deine Spielstände bleiben dabei.
  Was genau geändert wurde, steht in reparatur.txt.
",
                    @"ARMALION REPAIRED (prototype of 11 December 2001)

STARTING
  In the hero book, on the Armalion page.
  Full screen or window is chosen there too. Esc skips the intro.

WHAT WORKS NOW
  - All 12 heroes have their motions: strike, defend, sneak, crawl, jump,
    pick up, cast, die. They come from the September version of Armalion,
    nothing comes from Sacred.
  - Bow and crossbow no longer crash the game.
  - Saves no longer break.
  - The skeleton crypt shows no more error windows.
  - The game no longer hangs when you quit.
  - Full screen and a large window, on 4K too. The mouse is in the right spot.
  - The intro no longer freezes when you click outside the window.
  - Riding works, with every hero.
  - The small map is no longer white in the skeleton crypt.
  - Load no longer hangs: every window has a way back, with Esc too.
  - A new hero no longer overwrites the save of the previous one.

WHAT DOES NOT WORK YET
  - It is still a prototype: only the beginning of the story is there, many
    quests and texts are missing.
  - Fighting from horseback.
  - Nobody has played it to the end yet.

CONTROLS
  Left click   walk, attack, pick up
  J            strike on the spot
  Horse        click: mount, Shift and click: dismount
  Z, X         quick save, load it again
  V            zoom
  Hold Tab     large map
  Esc          menu with Save and Load, one step back

BACK TO THE ORIGINAL
  The folders of the two originals are unchanged. You can rebuild this folder
  in the hero book at any time, your saves stay.
  What exactly was changed is listed in reparatur.txt.
"
                )
                .Replace("\r\n", "\n")
                .Replace("\n", "\r\n");
    }
}
