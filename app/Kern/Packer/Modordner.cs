using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Packer
{
    public sealed class Modangaben
    {
        public string Kennung = "mein-mod",
            Name = "Mein Mod",
            Version = "0.1.0",
            Autor = "",
            Beschreibung = "";

        public static string MacheKennung(string name)
        {
            var s = name.Trim().ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
            s = Regex.Replace(s, "[^a-z0-9_-]+", "-").Trim('-');
            return s.Length == 0 ? "mein-mod"
                : s.Length > 48 ? s.Substring(0, 48).Trim('-')
                : s;
        }

        public static bool KennungGueltig(string k) =>
            Regex.IsMatch(k ?? "", "^[A-Za-z0-9_-]{1,64}$")
            && !Regex.IsMatch(k, "^(con|prn|aux|nul|com[0-9]|lpt[0-9])$", RegexOptions.IgnoreCase);

        public string Dateiversion
        {
            get
            {
                var v = Regex.Replace(Regex.Replace(Version ?? "", @"[^\w.+-]+", "-"), @"\.{2,}", ".").Trim('-', '.', ' ');
                return v.Length == 0 ? "0"
                    : v.Length > 32 ? v.Substring(0, 32)
                    : v;
            }
        }
    }

    public static class Modordner
    {
        public const string Paketdatei = "ancaria-paket.json";

        static byte[] Kopf(Aenderung a, string n, string kennung, int version)
        {
            if (a.Koepfe.TryGetValue(n, out var k))
                return k;
            k = new byte[0x100];
            Encoding.ASCII.GetBytes(kennung).CopyTo(k, 0);
            k[3] = (byte)version;
            return k;
        }

        public static void Schreibe(Aenderung a, Modangaben m, string ordner, IDictionary<string, object> paket)
        {
            if (Directory.Exists(ordner) && Directory.EnumerateFileSystemEntries(ordner).Any())
            {
                if (!File.Exists(Path.Combine(ordner, Paketdatei)))
                    throw new InvalidOperationException(
                        T.X(
                            "Der Ordner ist nicht leer und stammt nicht von diesem Packer: ",
                            "The folder is not empty and was not made by this packer: "
                        ) + ordner
                    );
                foreach (var u in new[] { "PAK", "scripts", "bin", "World", "daten" })
                    if (Directory.Exists(Path.Combine(ordner, u)))
                        Directory.Delete(Path.Combine(ordner, u), true);
                foreach (var d in new[] { "overlay.txt", "mod.lua", "main.lua", "LIESMICH.txt" })
                    File.Delete(Path.Combine(ordner, d));
            }
            Directory.CreateDirectory(ordner);
            Action<string, byte[]> s = (n, d) => Bin.SchreibeDatei(Path.Combine(ordner, n), d);
            if (a.Waffen.Count > 0)
                s("PAK\\Weapon.pak", Satzpak.Waffen.Schreibe(Kopf(a, "PAK\\Weapon.pak", "WPN", 8), a.Waffen.Values));
            if (a.Kreaturen.Count > 0)
                s("PAK\\Creature.pak", Satzpak.Kreaturen.Schreibe(Kopf(a, "PAK\\Creature.pak", "CIF", 0), a.Kreaturen.Values));
            foreach (var t in a.Texte)
                if (t.Value.Count > 0)
                    s("scripts\\" + t.Key + "\\global.res", Texttabelle.Schreibe(t.Value));
            var stellen = new List<Stelle>();
            var inLua = new Dictionary<string, object>();
            foreach (var k in a.Skripte.Values.Where(x => !x.Leer))
            {
                var funktionen = k.Funktionen.ToList();
                var einrichten = Einrichten(k);
                if (einrichten != null)
                    funktionen.Add(
                        new Funktion
                        {
                            Name = Startname(m.Kennung),
                            Code = einrichten,
                            Schluss = Schluss(-1),
                        }
                    );
                var satz = new Skriptsatz
                {
                    Funktionen = funktionen,
                    HatQuests = k.Questsaetze.Count > 0,
                    Questsaetze = k.Questsaetze,
                };
                satz.Tabellen(out var code, out var tab);
                s(k.Ordner + "\\StartCode.bin", Ausloeser.Trenne(k, stellen, out var weg));
                if (weg.Length > 0)
                    inLua[k.Ordner] = Convert.ToBase64String(weg);
                if (funktionen.Count > 0 || k.Questsaetze.Count > 0)
                {
                    s(k.Ordner + "\\FunkCode.bin", code);
                    s(k.Ordner + "\\Vectoren.bin", tab);
                }
                if (k.Quests.Length > 0)
                    s(k.Ordner + "\\QuestCode.bin", k.Quests);
                if (k.Pool.Length > 0)
                    s(k.Ordner + "\\questpoolcode.bin", k.Pool);
            }
            if (a.Balance != null)
                s("bin\\Balance.bin", a.Balance);
            if (a.Bildgruppen.Count > 0)
                s("PAK\\mixed.pak", Verzeichnispak.Schreibe(Kopf(a, "PAK\\mixed.pak", "MIX", 0), Liste(a.Bildgruppen, 99u, x => x)));
            if (a.Klaenge.Count > 0)
                s(
                    "PAK\\sound.pak",
                    Verzeichnispak.Schreibe(
                        Kopf(a, "PAK\\sound.pak", "SND", 1),
                        Enumerable
                            .Range(0, a.Klaenge.Keys.Max() + 1)
                            .Select(i =>
                                a.Klaenge.TryGetValue(i, out var k)
                                    ? new KeyValuePair<uint, byte[]>(k.Art, k.Daten)
                                    : new KeyValuePair<uint, byte[]>(0, null)
                            )
                            .ToList()
                    )
                );
            if (a.Klangprofile.Count > 0)
            {
                int n = a.Klangprofile.Keys.Max() + 1;
                var k = Bin.Teil(Kopf(a, "PAK\\sndProfiles.pak", "SPF", 1), 0, 0x100);
                Bin.Setze32(k, 4, (uint)n);
                var w = new Schreiber().Bytes(k);
                uint leer = (uint)(0x100 + n * 12),
                    ort = leer + 0xB8;
                for (int i = 0; i < n; i++)
                {
                    bool da = a.Klangprofile.ContainsKey(i);
                    w.U32(0x23).U32(da ? ort : leer).U32(0xB8);
                    if (da)
                        ort += 0xB8;
                }
                w.Bytes(new byte[0xB8]);
                foreach (var p in a.Klangprofile.Values)
                    w.Bytes(p);
                s("PAK\\sndProfiles.pak", w.Fertig());
            }
            foreach (var p in a.Zusatzpaks)
                s(p.Key, p.Value);
            if (a.Objekte.Count > 0)
                s(
                    "World\\Static.PAK",
                    Verzeichnispak.Schreibe(
                        Kopf(a, "World\\Static.PAK", "OBJ", 1),
                        a.Objekte.Values.Select(o => new KeyValuePair<uint, byte[]>(134, o)).ToList()
                    )
                );
            if (a.Sektoren.Count > 0)
            {
                var k = Bin.Teil(Kopf(a, "World\\sectors.keyx", "WLK", 5), 0, 0x100);
                Bin.Setze32(k, 4, (uint)a.Sektoren.Count);
                var x = new Schreiber().Bytes(k);
                var d = new Schreiber();
                foreach (var f in a.Sektoren.Values)
                {
                    var r = (byte[])f.Satz.Clone();
                    Bin.Setze32(r, 0xEC, (uint)d.Laenge);
                    Bin.Setze32(r, 0xF0, (uint)f.Strom.Length);
                    x.Bytes(r);
                    d.Bytes(f.Strom);
                }
                s("World\\sectors.keyx", x.Fertig());
                s("World\\sectors.wldx", d.Fertig());
            }
            if (a.Bewegungen != null)
                s("SCRIPTS\\CUSTOMMOTION.TXT", a.Bewegungen);
            var regeln = new StringBuilder();
            foreach (var f in a.Bytes)
            {
                var l = "daten\\" + Path.GetFileName(f.Key).ToLowerInvariant().Replace('.', '_') + ".lua";
                s(l, Encoding.ASCII.GetBytes(FlickenLua(f.Value)));
                regeln.Append(f.Key + " = patch:" + l + "\r\n");
            }
            foreach (var f in a.Dateien)
            {
                var l = "daten\\" + f.Key.Replace('\\', '_');
                s(l, f.Value);
                regeln.Append(f.Key + " = " + l + "\r\n");
            }
            var orte = a.Skripte.Values.Where(NeueOrte).Select(k => k.Ordner).ToList();
            foreach (var o in orte)
            {
                s(Ortsdatei(o), Encoding.ASCII.GetBytes("leer"));
                regeln.Append(o + "\\DefPos.bin = " + Ortsdatei(o) + "\r\n");
            }
            if (regeln.Length > 0)
                File.WriteAllText(
                    Path.Combine(ordner, "overlay.txt"),
                    "# Dateien, die Gear nicht mischt, sondern beim Oeffnen austauscht. DefPos.bin ist nur ein Zwischenspeicher des Spiels: Es baut ihn neu auf.\r\n# Files Gear does not merge but swaps when they are opened. DefPos.bin is only a cache of the game, which builds it again.\r\n"
                        + regeln,
                    Encoding.ASCII
                );
            File.WriteAllText(Path.Combine(ordner, "mod.lua"), ModLua(a, m), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(ordner, "main.lua"), MainLua(a, m, orte, stellen), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(ordner, "LIESMICH.txt"), Liesmich(a, m), new UTF8Encoding(true));
            if (inLua.Count > 0)
            {
                paket = paket ?? new Dictionary<string, object>();
                paket[Stellenliste] = inLua;
            }
            if (paket != null)
                File.WriteAllText(Path.Combine(ordner, Paketdatei), Json.Schoen(paket), new UTF8Encoding(false));
        }

        const string Stellenliste = "stellen_in_main_lua";
        public const string Startvorsatz = "anc_start_";

        static string Startname(string kennung) => Startvorsatz + (kennung.Length > 48 ? kennung.Substring(0, 48) : kennung);

        static byte[] Schluss(int quest)
        {
            var b = new byte[12];
            Bin.Setze32(b, 0, (uint)quest);
            return b;
        }

        static bool NeueOrte(Skriptaenderung k) => Skript.Befehle(k.Start).Any(b => b.Op == Skript.OpDialoge || b.Op == Skript.OpDefPos);

        static string Ortsdatei(string satz) =>
            "defpos_" + satz.Substring(4).ToLowerInvariant().Replace("type_npc_", "").Replace('\\', '_') + ".txt";

        static byte[] Einrichten(Skriptaenderung k)
        {
            if (k.Start.Length == 0 || k.Ordner.IndexOf("TYPE_NPC_", StringComparison.OrdinalIgnoreCase) < 0)
                return null;
            var w = new Schreiber();
            var d = Ausloeser.Trenne(k, new List<Stelle>(), out _);
            foreach (var b in Skript.Befehle(d))
                if (b.Op != Skript.OpDialoge && b.Op != Skript.OpNichts && b.Op != Ausloeser.OpBetreten)
                    w.Bytes(d, b.Ort, b.Laenge);
            return w.Laenge == 0 || w.Laenge > 15000 ? null : w.Fertig();
        }

        static string MainLua(Aenderung a, Modangaben m, List<string> orte, List<Stelle> stellen)
        {
            var w = new StringBuilder(
                "-- Dieser Mod besteht aus Spieldaten. Gear mischt sie beim Start des Spiels dazu.\r\n-- This mod is game data. Gear merges it when the game starts.\r\n"
            );
            if (orte.Count > 0)
                w.Append(
                    "\r\n-- Zwischenspeicher fuer Orte und Dialoge leeren (siehe overlay.txt) / empty the cache of places and dialogs (see overlay.txt)\r\nfor _, n in ipairs{"
                        + string.Join(", ", orte.Select(o => Lua(Ortsdatei(o))))
                        + "} do gear.save(n, 'leer') end\r\n"
                );
            w.Append(Ausloeser.Lua(stellen));
            if (!a.Skripte.Values.Any(k => Einrichten(k) != null))
                return w.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n");
            var quests = new SortedSet<int>(
                a.Skripte.Values.SelectMany(k =>
                    Skript
                        .Befehle(k.Start)
                        .Where(b => b.Op == Skript.OpSetUpQuest)
                        .SelectMany(b => Skript.Argumente(k.Start, b).Where(x => x.Marke == 0x0B).Select(x => x.Wert))
                )
            );
            return w.Append(
                    @"
-- Neue Quests und Personen stellt das Spiel nur beim Beginn eines neuen Spiels auf. In einem schon begonnenen Spiel holt das diese Funktion einmal nach.
-- The game sets up new quests and people only when a new game begins. In a game that was already running this function does it once.
local START, QUESTS, NAME = "
                        + Lua(Startname(m.Kennung))
                        + ", {"
                        + string.Join(", ", quests)
                        + "}, "
                        + Lua(string.IsNullOrWhiteSpace(m.Name) ? m.Kennung : m.Name.Trim())
                        + @"
local merker = gear.store.game('eingerichtet.json', {})
local function steht() for _, q in ipairs(QUESTS) do local s = gear.script.quest_state(q) if s and s.set_up then return true end end return false end
local function fehlt(grund)
    print('nicht eingerichtet / not set up: ' .. tostring(grund))
    gear.toast.show(NAME, 'Die Quests und Personen dieses Mods fehlen. Ein anderer Mod ist im Weg: Sieh in der Ancaria-Zentrale unter Konflikte nach.', 'The quests and people of this mod are missing. Another mod is in the way: see Conflicts in the Ancaria hub.')
end
local function einrichten(art)
    gear.task(function()
        if not gear.wait_until(function() return gear.world.hero() end, 180) then return end
        gear.wait(1.5)
        -- mit Quests sagt das Spiel selbst, ob alles steht, sonst der Merker / with quests the game itself knows, otherwise the note
        local quests = #QUESTS > 0
        if art == 'new' then
            if quests and not gear.wait_until(steht, 20) then fehlt('StartCode') return end
        elseif not (quests and steht()) and (quests or not merker.data.ja) then
            local ok, grund = gear.script.call(START)
            if ok == nil then fehlt(grund) return end
            if quests and not gear.wait_until(steht, 5) then fehlt(START) return end
            print('im laufenden Spiel eingerichtet / set up in the running game')
        end
        merker.data.ja = true merker:changed() merker:flush()
    end)
end
gear.on('savegame.changed', function(art) einrichten(art) end)
if gear.savegame.kind() then einrichten(gear.savegame.kind()) end
"
                )
                .ToString()
                .Replace("\r\n", "\n")
                .Replace("\n", "\r\n");
        }

        static List<KeyValuePair<uint, byte[]>> Liste(SortedDictionary<int, byte[]> d, uint art, Func<byte[], byte[]> f) =>
            Enumerable
                .Range(0, d.Keys.Max() + 1)
                .Select(i => new KeyValuePair<uint, byte[]>(art, d.TryGetValue(i, out var b) ? f(b) : null))
                .ToList();

        static string Lua(string t) =>
            "'" + (t ?? "").Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "").Replace("\n", "\\n") + "'";

        static string Kurz(List<string> l) => string.Join(", ", l.Take(4)) + (l.Count > 4 ? " ..." : ".");

        static string ModLua(Aenderung a, Modangaben m)
        {
            var b = string.IsNullOrWhiteSpace(m.Beschreibung)
                ? "Ändert: " + Kurz(a.Zusammenfassung(true)) + " / Changes: " + Kurz(a.Zusammenfassung(false))
                : m.Beschreibung.Trim();
            return "return {\r\n    id = "
                + Lua(m.Kennung)
                + ",\r\n    name = "
                + Lua(m.Name)
                + ",\r\n    version = "
                + Lua(m.Version)
                + ",\r\n    author = "
                + Lua(m.Autor)
                + ",\r\n    description = "
                + Lua(b)
                + ",\r\n}\r\n";
        }

        static string Liesmich(Aenderung a, Modangaben m)
        {
            var w = new StringBuilder();
            foreach (bool d in new[] { true, false })
            {
                w.AppendLine(m.Name + " " + m.Version).AppendLine();
                w.AppendLine(
                    d
                        ? "Installieren: Den Ordner \""
                            + m.Kennung
                            + "\" in den Ordner \"mods\" des Spiels legen. Nötig ist Sacred Gear ab Version 0.32."
                        : "Install: put the folder \""
                            + m.Kennung
                            + "\" into the game's \"mods\" folder. It needs Sacred Gear 0.32 or newer."
                );
                if (a.Skripte.Values.Any(s => s.Start.Length > 0 || s.Questsaetze.Count > 0))
                    w.AppendLine(
                        d
                            ? "Neue Quests und Personen erscheinen in einem neuen Spiel sofort. In einem schon begonnenen Spiel kommen sie kurz nach dem Laden dazu (nur im Einzelspieler)."
                            : "New quests and people appear at once in a new game. In a game that was already running they are added shortly after loading (single player only)."
                    );
                w.AppendLine().AppendLine(d ? "Inhalt:" : "Contents:");
                foreach (var z in a.Zusammenfassung(d))
                    w.AppendLine("- " + z);
                w.AppendLine();
            }
            return w.ToString();
        }

        static string FlickenLua(Flicken f)
        {
            var w = new StringBuilder("return {size = " + f.Groesse + ", crc32 = " + f.Crc + ", ops = {\n");
            const string z = "0123456789abcdef";
            foreach (var s in f.Stellen)
            {
                w.Append("{" + s.Ort + ",'");
                foreach (var b in s.Neu)
                    w.Append(z[b >> 4]).Append(z[b & 15]);
                w.Append(s.Weg != s.Neu.Length ? "'," + s.Weg + "},\n" : "'},\n");
            }
            return w.Append("}}\n").ToString();
        }

        public static void Einbauen(string von, string nach)
        {
            if (Directory.Exists(nach))
            {
                if (!File.Exists(Path.Combine(nach, Paketdatei)))
                    throw new IOException(T.X("Dort liegt ein anderer Mod: ", "There is another mod: ") + nach);
                foreach (var d in Directory.GetDirectories(nach))
                    if (!Path.GetFileName(d).Equals("saves", StringComparison.OrdinalIgnoreCase))
                        Directory.Delete(d, true);
                foreach (var f in Directory.GetFiles(nach))
                    File.Delete(f);
            }
            foreach (var f in Directory.GetFiles(von, "*", SearchOption.AllDirectories))
            {
                var z = Path.Combine(nach, f.Substring(von.TrimEnd('\\').Length + 1));
                Directory.CreateDirectory(Path.GetDirectoryName(z));
                File.Copy(f, z, true);
            }
        }

        public static string Zip(string ordner, string ziel)
        {
            File.Delete(ziel);
            ZipFile.CreateFromDirectory(ordner, ziel, CompressionLevel.Optimal, true);
            return ziel;
        }

        static Dictionary<string, object> InLua(string t)
        {
            try
            {
                return Json.Lies(t) is Dictionary<string, object> j && j.TryGetValue(Stellenliste, out var x)
                    ? x as Dictionary<string, object>
                    : null;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                return null;
            }
        }

        public static Aenderung Lies(string ordner)
        {
            var a = new Aenderung();
            if (!Directory.Exists(ordner))
                return a;
            Func<string, byte[]> d = n =>
            {
                var p = Path.Combine(ordner, n);
                return File.Exists(p) ? File.ReadAllBytes(p) : null;
            };
            Action<string, Action> versuch = (n, f) =>
            {
                try
                {
                    f();
                }
                catch (Exception e)
                    when (e is InvalidDataException || e is IOException || e is ArgumentException || e is IndexOutOfRangeException)
                {
                    a.Melde(Stufe.Fehler, n + " ist nicht lesbar: " + e.Message, n + " cannot be read: " + e.Message);
                }
            };
            versuch("Weapon.pak", () =>
            {
                var b = d("PAK\\Weapon.pak");
                if (b != null)
                    a.Waffen = Satzpak.Waffen.Lies(b);
            });
            versuch("Creature.pak", () =>
            {
                var b = d("PAK\\Creature.pak");
                if (b != null)
                    a.Kreaturen = Satzpak.Kreaturen.Lies(b);
            });
            versuch("mixed.pak", () =>
            {
                var b = d("PAK\\mixed.pak");
                if (b == null)
                    return;
                using (var s = new MemoryStream(b))
                {
                    var v = Verzeichnispak.Verzeichnis(s, "MIX", "mixed.pak", out _);
                    for (int i = 0; i < v.Length; i++)
                        if (v[i].Groesse > 0)
                            a.Bildgruppen[i] = Verzeichnispak.Inhalt(s, v[i]);
                }
            });
            versuch("sndProfiles.pak", () =>
            {
                var b = d("PAK\\sndProfiles.pak");
                if (b == null)
                    return;
                using (var s = new MemoryStream(b))
                {
                    var v = Verzeichnispak.Verzeichnis(s, "SPF", "sndProfiles.pak", out _);
                    for (int i = 0; i < v.Length; i++)
                    {
                        var p = Verzeichnispak.Inhalt(s, v[i]);
                        if (p.Length == 0xB8 && p[0] != 0)
                            a.Klangprofile[i] = p;
                    }
                }
            });
            versuch("sound.pak", () =>
            {
                var p = Path.Combine(ordner, "PAK\\sound.pak");
                if (!File.Exists(p))
                    return;
                using (var s = File.OpenRead(p))
                {
                    var v = Verzeichnispak.Verzeichnis(s, "SND", "sound.pak", out _);
                    for (int i = 0; i < v.Length; i++)
                        if (v[i].Groesse > 0 && v[i].Ort >= 0x100 && (v[i].Art == 0x20 || v[i].Art == 0x21))
                            a.Klaenge[i] = new Klang { Art = v[i].Art, Daten = Verzeichnispak.Inhalt(s, v[i]) };
                }
            });
            versuch("Balance.bin", () => a.Balance = d("bin\\Balance.bin"));
            if (Directory.Exists(Path.Combine(ordner, "PAK")))
                foreach (var f in Directory.GetFiles(Path.Combine(ordner, "PAK")))
                {
                    var n = "PAK\\" + Path.GetFileName(f);
                    if (Vergleich.Zusatzpak.IsMatch(n))
                        a.Zusatzpaks[n.ToUpperInvariant()] = File.ReadAllBytes(f);
                }
            if (Directory.Exists(Path.Combine(ordner, "scripts")))
                foreach (var u in Directory.GetDirectories(Path.Combine(ordner, "scripts")))
                {
                    var n = Path.GetFileName(u);
                    versuch("scripts\\" + n + "\\global.res", () =>
                    {
                        var b = d("scripts\\" + n + "\\global.res");
                        if (b != null)
                            a.Texte[n.ToLowerInvariant()] = Texttabelle.Lies(b, "global.res");
                    });
                }
            if (Directory.Exists(Path.Combine(ordner, "bin")))
            {
                var sets = Directory
                    .GetFiles(Path.Combine(ordner, "bin"), "StartCode.bin", SearchOption.AllDirectories)
                    .Select(Path.GetDirectoryName)
                    .ToList();
                var j = d(Paketdatei) is byte[] pb ? InLua(Encoding.UTF8.GetString(pb)) : null;
                Func<string, byte[]> luaStellen = o =>
                    j != null && j.FirstOrDefault(x => x.Key.Equals(o, StringComparison.OrdinalIgnoreCase)).Value is string t
                        ? Convert.FromBase64String(t)
                        : new byte[0];
                if (sets.Count > 0)
                    using (var q = Quelle.Oeffnen(ordner))
                        foreach (var v in sets)
                        {
                            var o = v.Substring(Path.GetFullPath(ordner).TrimEnd('\\').Length + 1);
                            versuch(o, () =>
                            {
                                var s = Skriptsatz.Lies(q, o);
                                a.Skripte[o.ToLowerInvariant()] = new Skriptaenderung
                                {
                                    Ordner = o,
                                    Funktionen = s.Funktionen.Where(f => !f.Name.StartsWith(Startvorsatz)).ToList(),
                                    HatEinrichten = s.Funktionen.Any(f => f.Name.StartsWith(Startvorsatz)),
                                    InLua = luaStellen(o),
                                    Start = new Schreiber().Bytes(s.Start).Bytes(luaStellen(o)).Fertig(),
                                    Quests = s.Quests,
                                    Pool = s.Pool,
                                    Questsaetze = s.Questsaetze,
                                };
                            });
                        }
            }
            versuch("Static.PAK", () =>
            {
                var p = Path.Combine(ordner, "World\\Static.PAK");
                if (!File.Exists(p))
                    return;
                using (var s = File.OpenRead(p))
                {
                    var v = Verzeichnispak.Verzeichnis(s, "OBJ", "Static.PAK", out _);
                    foreach (var e in v)
                        if (e.Groesse == 64)
                        {
                            var b = Verzeichnispak.Inhalt(s, e);
                            if (b.Length == 64)
                                a.Objekte[Bin.U32(b, 0)] = b;
                        }
                }
            });
            versuch("sectors.keyx", () =>
            {
                var k = d("World\\sectors.keyx");
                var p = Path.Combine(ordner, "World\\sectors.wldx");
                if (k == null || !File.Exists(p))
                    return;
                using (var s = File.OpenRead(p))
                    foreach (var x in Sektor.LiesSaetze(k))
                        a.Sektoren[x.Key] = new Sektor { Satz = x.Value, Strom = Sektor.LiesStrom(s, x.Value) };
            });
            a.Bewegungen = d("SCRIPTS\\CUSTOMMOTION.TXT");
            foreach (var p in Zuordnung.AusPaket(Path.Combine(ordner, Paketdatei)).Pak)
                a.Paknamen[p.Value] = p.Key;
            return a;
        }
    }

    public static class Json
    {
        static JavaScriptSerializer S() => new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 };

        public static object Lies(string t) => S().DeserializeObject(t);

        public static T Lies<T>(string t) => S().Deserialize<T>(t);

        public static string Schoen(object o)
        {
            var w = new StringBuilder();
            Wert(o, w, 0);
            return w.Append("\n").ToString();
        }

        static void Wert(object o, StringBuilder w, int e)
        {
            var z = new string(' ', (e + 1) * 2);
            if (o is IDictionary<string, object> d)
            {
                if (d.Count == 0)
                {
                    w.Append("{}");
                    return;
                }
                bool kurz = e > 0 && d.Values.All(v => !(v is System.Collections.IEnumerable) || v is string);
                w.Append(kurz ? "{" : "{\n");
                int i = 0;
                foreach (var k in d)
                {
                    w.Append(kurz ? "" : z).Append(S().Serialize(k.Key)).Append(": ");
                    Wert(k.Value, w, e + 1);
                    w.Append(++i < d.Count ? (kurz ? ", " : ",\n") : "");
                }
                w.Append(kurz ? "}" : "\n" + new string(' ', e * 2) + "}");
            }
            else if (o is System.Collections.IEnumerable l && !(o is string))
            {
                var x = l.Cast<object>().ToList();
                if (x.Count == 0)
                {
                    w.Append("[]");
                    return;
                }
                bool kurz = x.All(v => v is int || v is long || v is uint);
                w.Append(kurz ? "[" : "[\n");
                for (int i = 0; i < x.Count; i++)
                {
                    w.Append(kurz ? "" : z);
                    Wert(x[i], w, e + 1);
                    w.Append(i + 1 < x.Count ? (kurz ? ", " : ",\n") : "");
                }
                w.Append(kurz ? "]" : "\n" + new string(' ', e * 2) + "]");
            }
            else if (o is string t)
            {
                w.Append('"');
                foreach (char c in t)
                {
                    if (c == '"' || c == '\\')
                        w.Append('\\').Append(c);
                    else if (c < 32)
                        w.Append("\\u" + ((int)c).ToString("x4"));
                    else
                        w.Append(c);
                }
                w.Append('"');
            }
            else
                w.Append(S().Serialize(o));
        }
    }
}
