using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class Spielordner
    {
        static readonly string[] Bereiche = { "PAK", "bin", "scripts", "World", "font", "Templates", "movie", "mp3", "readme" };
        const string Fest =
            @"PAK:Creature.pak Items.pak Items03.pak LoadingUW00.bmp LoadingUW01.bmp Models.tmp Texture.TMP Weapon.pak loadgame.bmp loading0.bmp loading1.bmp mixed.pak models.pak models03.pak motions.pak savegame.bmp sndProfiles.pak sound.pak texture.pak texture03.pak tiles.pak
bin:Balance.bin merc.bin MultiStart.bin Rust.bin sets.bin sgf.bin sgq.bin sgqp.bin static10_18.bin treppe.bin wea.bin World.bin World2.bin wpmod.bin
bin/Addon:merc.bin
scripts/us:global.res
World:Floor.PAK sectors.keyx sectors.wldx Static.PAK Triggers.PAK
font:ANTQS__.TTF CAROLING.TTF
Templates:Hero00.ptx Hero01.ptx Hero02.ptx Hero03.ptx Hero04.ptx Hero05.ptx Hero06.ptx Hero07.ptx
movie:act1.wmv act2.wmv act3.wmv act4.wmv ascaron.wmv Extro.wmv extrouw.wmv Intro.wmv introuw.wmv oem.wmv
readme:readme.html underworld.jpg
:granny.dll iconv.dll ijl15.dll libxml2.dll mss32.dll mssds3d.m3d mssmp3.asi MSVCP60.DLL MSVCRT.DLL tincat2.dll unicows.dll sacred.exe gameserver.exe Config.exe credits.txt credits2.txt license.rtf Readme.html Manual.pdf Map.pdf Quickstart.pdf Gold.jpg drache.jpg";

        static readonly Regex Textur = new Regex(
            @"\A((ISO|MIX|MINIMAP)\d+\.(tga|444)|(GUI|UI|FX|FONT|MOUSE|ITEM|ICON)_[\w-]+\.tga|(texture|items)(0\d|1[0-5])\.pak|models(0\d|1[0-4])\.pak|mod1\.pak|[\w-]+\.grn)\z",
            RegexOptions.IgnoreCase
        );
        static readonly Regex Passend = new Regex(
            @"\A(PAK/[^/]+\.(tga|444|grn|bmp)|mp3/[^/]+\.mp3|movie/[^/]+\.wmv|font/[^/]+\.ttf|Templates/[^/]+\.ptx|scripts/[^/]+/global\.res)\z",
            RegexOptions.IgnoreCase
        );

        public readonly string Ordner;
        readonly Dictionary<string, string> da = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> echt = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly ILookup<string, string> nachName;

        public Spielordner(string spiel)
        {
            Ordner = Spiel.Ordner(spiel) ? spiel : null;
            foreach (var z in Fest.Replace("\r", "").Split('\n'))
            {
                int i = z.IndexOf(':');
                foreach (var n in z.Substring(i + 1).Split(' '))
                    Dazu(i == 0 ? n : z.Substring(0, i) + "/" + n);
            }
            var helden = new[] { "DAEMONIN", "DARKELVE", "ELVE", "GLADIATOR", "MAGICIAN", "SERAPHIM", "VAMPIRELADY", "ZWERG" }
                .Select(x => "TYPE_NPC_" + x)
                .Concat(new[] { "NetScript", "NetScriptCamp" });
            foreach (var o in new[] { "bin/", "bin/Addon/" })
            foreach (var h in helden)
            foreach (var n in new[] { "DefPos", "FunkCode", "QuestCode", "Vectoren", "questpoolcode", "startcode" })
                Dazu(o + h + "/" + n + ".bin");
            if (Ordner != null)
            {
                foreach (var f in Directory.GetFiles(Ordner))
                    Echt(Path.GetFileName(f));
                foreach (var b in Bereiche)
                foreach (var d in Dateien.Alle(Path.Combine(Ordner, b), b + "/"))
                    Echt(d.Key);
            }
            nachName = da
                .Values.Where(x => x.Contains("/"))
                .ToLookup(x => x.Substring(x.LastIndexOf('/') + 1), StringComparer.OrdinalIgnoreCase);
        }

        void Dazu(string p)
        {
            if (!da.ContainsKey(p))
                da[p] = p;
        }

        void Echt(string p)
        {
            Dazu(p);
            echt.Add(p);
        }

        public bool Vorhanden(string ziel) =>
            Ordner == null ? da.ContainsKey(ziel) : echt.Contains(ziel) || File.Exists(Path.Combine(Ordner, ziel.Replace('/', '\\')));

        public bool Plausibel(string ziel) =>
            da.ContainsKey(ziel)
            || Passend.IsMatch(ziel)
            || ziel.StartsWith("PAK/", StringComparison.OrdinalIgnoreCase) && Textur.IsMatch(ziel.Substring(4));

        public static Tuple<string, string> Trennen(string name)
        {
            var s = name.Split('/');
            for (int i = 0; i < s.Length - 1; i++)
            {
                var b = Bereiche.FirstOrDefault(x => x.Equals(s[i], StringComparison.OrdinalIgnoreCase));
                if (b != null)
                    return Tuple.Create(string.Join("/", s.Take(i)), b + "/" + string.Join("/", s.Skip(i + 1)));
            }
            return null;
        }

        public string Platz(string datei)
        {
            var l = nachName[datei].Where(x => !x.StartsWith("readme/", StringComparison.OrdinalIgnoreCase)).ToList();
            return l.Count == 1 ? l[0]
                : l.Count == 0 && Textur.IsMatch(datei) ? "PAK/" + datei
                : null;
        }

        public string Schreibweise(string ziel) => da.TryGetValue(ziel, out var x) ? x : ziel;
    }
}
