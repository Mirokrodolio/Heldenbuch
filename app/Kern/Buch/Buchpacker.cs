using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Packer;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        public Func<string, string, string[]> DateienFragen = (titel, filter) => null;
        string packoriginal;
        string[] packwas = new string[0];
        Packergebnis packergebnis;

        public string Modwerk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Ancaria-Mods");

        static bool SelberOrdner(string a, string b) =>
            a != null && b != null && string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

        void Packwerkzeuge()
        {
            werkzeuge["packer"] = d => Packstand();
            werkzeuge["packkennung"] = d =>
            {
                var n = S(d, "name") ?? "";
                return n.Trim() == "" ? "" : Modangaben.MacheKennung(n);
            };
            werkzeuge["packwahl"] = d =>
            {
                var o = O;
                string[] p;
                switch (S(d, "art"))
                {
                    case "ordner":
                    {
                        var x = OrdnerSuchen(T.X("Ordner mit den geänderten Dateien", "Folder with the changed files"));
                        p = x == null ? null : new[] { x };
                        break;
                    }
                    case "dateien":
                        p = DateienFragen(
                            T.X("Geänderte Dateien oder ZIP", "Changed files or ZIP"),
                            T.X(
                                "Spieldateien und ZIP|*.pak;*.bin;*.res;*.keyx;*.wldx;*.zip;sacred.exe|Alle Dateien|*.*",
                                "Game files and ZIP|*.pak;*.bin;*.res;*.keyx;*.wldx;*.zip;sacred.exe|All files|*.*"
                            )
                        );
                        break;
                    case "spiel":
                        p = new[] { o };
                        break;
                    case "pfad":
                        p = new[] { S(d, "pfad") };
                        break;
                    case "original":
                    {
                        var x = OrdnerSuchen(T.X("Ordner mit dem unveränderten Spiel", "Folder with the unchanged game"));
                        if (x == null)
                            return null;
                        if (!File.Exists(Path.Combine(x, "PAK", "Weapon.pak")))
                            throw new HinweisFehler(T.X("Hier fehlen die Spieldateien: ", "The game files are missing here: ") + x);
                        packoriginal = x;
                        return Packstand();
                    }
                    default:
                        throw new HinweisFehler("?");
                }
                if (p == null || p.Length == 0)
                    return null;
                if (p.Any(x => !File.Exists(x) && !Directory.Exists(x)))
                    throw new HinweisFehler(T.X("Das gibt es nicht mehr.", "That no longer exists."));
                packwas = p.Select(Path.GetFullPath).ToArray();
                packergebnis = null;
                return Packstand();
            };
            werkzeuge["packen"] = d => Gang(T.X("Ich vergleiche …", "Comparing …"), g => Packen(g, d), false);
            werkzeuge["packlegen"] = d => Gang(T.X("Einen Moment …", "One moment …"), Packlegen);
            werkzeuge["packzeigen"] = d =>
            {
                var r = packergebnis;
                if (r?.Ordner != null)
                    Oeffnen(Path.GetDirectoryName(r.Ordner));
                return null;
            };
            werkzeuge["packneu"] = d =>
            {
                packergebnis = null;
                return Packstand();
            };
        }

        object Packstand()
        {
            var o = O;
            var orig = packoriginal ?? o;
            var r = packergebnis;
            bool selbst = packwas.Length > 0 && SelberOrdner(packwas[0], orig);
            return T1(
                "was",
                packwas,
                "selbst",
                selbst,
                "original",
                orig,
                "gut",
                File.Exists(Path.Combine(orig, "PAK", "Weapon.pak")),
                "ziel",
                Modwerk,
                "vorschlag",
                packwas.Length == 1 && !selbst
                    ? (
                        Directory.Exists(packwas[0])
                            ? Path.GetFileName(packwas[0].TrimEnd('\\'))
                            : Path.GetFileNameWithoutExtension(packwas[0])
                    ).Replace('_', ' ')
                    : "",
                "ergebnis",
                r == null
                    ? null
                    : T1(
                        "fertig",
                        r.Geschrieben,
                        "inhalt",
                        r.Geschrieben ? r.Inhalt.Zusammenfassung() : new List<string>(),
                        "ordner",
                        r.Ordner,
                        "zip",
                        r.Zip,
                        "gross",
                        r.Zip == null ? "" : Dateien.Groesse(new FileInfo(r.Zip).Length),
                        "meldungen",
                        r.Inhalt.Meldungen.OrderByDescending(m => m.Stufe)
                            .Select(m =>
                                T1(
                                    "s",
                                    m.Stufe == Stufe.Gut ? "gut"
                                        : m.Stufe == Stufe.Hinweis ? "aus"
                                        : m.Stufe == Stufe.Warnung ? "achtung"
                                        : "stopp",
                                    "t",
                                    m.Text
                                )
                            )
                            .ToArray()
                    )
            );
        }

        object Packen(Arbeitsgang g, Dictionary<string, object> d)
        {
            var o = O;
            if (packwas.Length == 0)
                throw new HinweisFehler(T.X("Such zuerst aus, was du geändert hast.", "First choose what you changed."));
            var name = (S(d, "name") ?? "").Trim();
            var k = (S(d, "kennung") ?? "").Trim();
            if (name == "")
                throw new HinweisFehler(T.X("Gib deinem Mod einen Namen.", "Give your mod a name."));
            if (!Modangaben.KennungGueltig(k))
                throw new HinweisFehler(
                    T.X(
                        "Der Ordnername darf nur Buchstaben, Ziffern, - und _ enthalten.",
                        "The folder name may only contain letters, digits, - and _."
                    )
                );
            var v = (S(d, "version") ?? "").Trim();
            packergebnis = Ancaria.Kern.Packer.Paket.Packe(
                new Packauftrag
                {
                    Original = packoriginal ?? o,
                    Geaendert = packwas,
                    Ziel = Modwerk,
                    ModsOrdner = Path.Combine(o, "mods"),
                    NummernUmziehen = B(d, "nummern"),
                    Abbruch = g.Halt.Token,
                    Mod = new Modangaben
                    {
                        Kennung = k,
                        Name = name,
                        Version = v == "" ? "0.1.0" : v,
                        Autor = (S(d, "autor") ?? "").Trim(),
                        Beschreibung = (S(d, "text") ?? "").Trim(),
                    },
                },
                t => g.Text = T.X("Ich lese ", "Reading ") + t + " …"
            );
            return Packstand();
        }

        object Packlegen(Arbeitsgang g)
        {
            var o = O;
            Spiel.MussAusSein(o);
            var r = packergebnis;
            if (r?.Ordner == null)
                throw new HinweisFehler("?");
            var mods = Path.Combine(o, "mods");
            if (!Directory.Exists(mods))
                throw new HinweisFehler(
                    T.X(
                        "In deinem Spiel gibt es noch keinen Mods-Ordner. Hol dir zuerst Sacred Gear.",
                        "Your game has no mods folder yet. Get Sacred Gear first."
                    )
                );
            var ziel = Path.Combine(mods, Path.GetFileName(r.Ordner));
            if (Directory.Exists(ziel))
            {
                if (!File.Exists(Path.Combine(ziel, Modordner.Paketdatei)))
                    throw new HinweisFehler(
                        T.X(
                            "Im Spiel gibt es schon einen anderen Mod mit diesem Ordnernamen. Wähle einen anderen Namen.",
                            "The game already has another mod with this folder name. Choose another name."
                        )
                    );
                if (
                    !g.Frage(
                        T.X("Mod ersetzen?", "Replace the mod?"),
                        T.X(
                            "Dieser Mod liegt schon im Spiel. Soll die neue Fassung ihn ersetzen?",
                            "This mod is already in the game. Should the new version replace it?"
                        ),
                        T.X("Ersetzen", "Replace")
                    )
                )
                    return null;
            }
            Modordner.Einbauen(r.Ordner, ziel);
            g.Meldung(
                T.X(
                    "Der Mod liegt jetzt im Spiel. Er wirkt ab dem nächsten Start.",
                    "The mod is now in the game. It takes effect the next time you start it."
                )
            );
            return Packstand();
        }
    }
}
