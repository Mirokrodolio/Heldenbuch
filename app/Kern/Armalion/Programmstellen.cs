using System;
using System.Collections.Generic;
using System.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public static class Programmstellen
    {
        public sealed class Stelle
        {
            public int Ort;
            public byte[] Alt,
                Neu;
            public string De,
                En;
        }

        static readonly List<Stelle> Stellen = new List<Stelle>();

        static void S(int ort, string alt, string neu, string de = null, string en = null, byte fuell = 0xCC) =>
            Stellen.Add(Neu(ort, alt, neu, de, en, fuell));

        internal static Stelle Neu(int ort, string alt, string neu, string de, string en, byte fuell = 0xCC)
        {
            var a = Hex(alt);
            var n = Hex(neu);
            if (n.Length > a.Length)
                throw new ArgumentException("0x" + ort.ToString("X"));
            return new Stelle
            {
                Ort = ort,
                Alt = a,
                Neu = n.Concat(Enumerable.Repeat(fuell, a.Length - n.Length)).ToArray(),
                De = de,
                En = en,
            };
        }

        static byte[] Hex(string h) => Enumerable.Range(0, h.Length / 2).Select(i => Convert.ToByte(h.Substring(2 * i, 2), 16)).ToArray();

        internal static string Luecke(int n) => string.Concat(Enumerable.Repeat("cc", n));

        static string Weit(int danach, int ziel) => string.Concat(BitConverter.GetBytes(ziel - danach).Select(b => b.ToString("x2")));

        const byte Nop = 0x90;
        const int Maus = 0xE8FB8;

        static Programmstellen()
        {
            S(
                0xF4135,
                "3b25",
                "eb0c",
                "Absturz, wenn ein Skript mitten in einem anderen startet",
                "Crash when one script starts in the middle of another"
            );
            S(0xF4143, "7504eb04eb02eb00", "8d65a4eb0f", fuell: Nop);

            S(
                0x15B22,
                "6a408b4df083c138",
                "e949000000",
                "Fehlerfenster und Absturz nach vielen verschiedenen Bewegungen",
                "Error windows and crash after many different motions",
                Nop
            );
            S(0x15B70, Luecke(16), "68000200008b4df083c138e9aaffffff");

            S(
                0x63F2D,
                "837d080076198b4dfc83c104e8d814faff3945087309c745f801000000eb07c745f8000000008a45f8",
                "8b550833c085d274188b410c8b49082bc1c1f8023bd01bc07407833c91011bc040",
                "Absturz beim Beenden",
                "Crash when quitting",
                Nop
            );

            S(
                0x32A1D,
                "c745f0ffffffff",
                "c745f000000000",
                "Fehlerfenster beim Schlagen, wenn nur links etwas getragen wird",
                "Error window when striking with something only in the left hand"
            );

            S(
                0x78A98,
                "8b45fc8a484a80e1fe8b55fc884a4a",
                "8b45fcf080604afe",
                "Spiel bleibt beim Beenden oder beim neuen Spiel stehen",
                "Game hangs when quitting or starting a new game",
                Nop
            );
            S(0x78AC9, "8b55fc8a424b24fe8b4dfc88414b", "8b45fcf080604bfe", fuell: Nop);
            S(0x13F1AB, "8b55fc8a420824fe8b4dfc884108", "8b45fcf0806008fe", fuell: Nop);

            S(
                0x2963D,
                "837dd8240f8c9b010000837dd8257e05e990010000",
                "8b55fc83bad4010000000f8495010000",
                "Absturz beim Schießen mit dem Bogen",
                "Crash when shooting with the bow",
                Nop
            );

            S(0x39555, "6a10", "6a12", "Gegner mit Bogen blieben hängen", "Enemies with bows got stuck");

            S(
                0x32B0A,
                "25ff00000085c07407c745f004000000eb07",
                "84c00f842e00000090c745f004000000eb07",
                "Armbrust wurde nicht als Waffe erkannt",
                "The crossbow was not recognised as a weapon"
            );
            S(0x32B40, Luecke(32), "8b4df4e8" + Weit(0x432B48, 0x404372) + "84c07407c745f005000000e9" + Weit(0x432B58, 0x432B23));

            S(
                0x656A3,
                "8b008945e0837de0000f84db000000",
                "e9" + Weit(0x4656A8, 0x4657F0),
                "Speichern bei fliegendem Pfeil zerstörte den Spielstand",
                "Saving while an arrow was flying destroyed the save",
                Nop
            );
            S(
                0x657F0,
                Luecke(48),
                "8b0085c074108b481083e1fe81f9fe0b0000750233c08945e085c00f84" + Weit(0x465811, 0x46578D) + "e9" + Weit(0x465816, 0x4656B2)
            );

            S(
                0x7A5B4,
                "8b45fc8b485480e5fd8b55fc894a54",
                "8b45fc8b485481e13ffdffff894854",
                "Nach dem Laden wurde der Spielstand gleich wieder überschrieben",
                "After loading, the save was overwritten at once"
            );

            S(
                0x334F4,
                "e856f0fcff",
                "e8" + Weit(0x4334F9, 0x433520),
                "Fehlerfenster nach dem Laden, Figuren ohne Bewegung",
                "Error windows after loading, characters without motion"
            );
            S(0x33520, Luecke(32), "f6810c02000002740ec6810c0200000083a18c000000f7e9" + Weit(0x43353C, 0x40254F));

            S(
                0x17B59A,
                "8b45f066c7403800008b4df0c7413c00000000",
                "8b45f031c96689483889483c89486c",
                "Absturz beim Blitz",
                "Crash with the lightning effect",
                Nop
            );

            S(
                0x14AC55,
                "7fa75400",
                "f5a75400",
                "Spielstände mit magischer Markierung (erste Aufgabe) ließen sich nicht laden",
                "Saves with a magic marker (first quest) could not be loaded"
            );
            S(0x14AC69, "f5a75400", "7fa75400");

            S(
                0xD59F9,
                "8b8d74ffffff83c903898d74ffffff",
                "80480403807db0417503fe4db0",
                "Zwei Helme waren schräg verzerrt",
                "Two helmets were skewed",
                Nop
            );

            S(
                Maus,
                "8b550c8b022b45f08b4d0c89018b550c8b42042b45f48b4d0c894104",
                "8d45f050ff750ce8cc6c0100eb0e9090909090909090909090909090",
                "Maus passt jetzt auch im Vollbild und im großen Fenster",
                "The mouse now fits in full screen and in a large window"
            );
            S(
                0xFFC90,
                Luecke(157),
                "6af0ff7508ff15b81aaa00a90000c0008b7c24048b7424089c8b0629072946088b460429470429460c8b4e088b5e0c9d75308d04498d149d0000000039d07d0fc1e80289460c29c3d1fb295f04eb1389d031d26a03f734245a89460829c1d1f9290fb900040000e81300000083c70483c604b900030000e803000000c208008b460885c07e168b07f7e9f77e0885c0790231c04939c87e0289c88907c3"
            );

            S(
                0xFFB69,
                "8bf48b857cffffff",
                "e8c2010000909090",
                "Vorspann fror ein, wenn man aus dem Fenster klickte",
                "The intro froze when clicking outside the window"
            );
            S(
                0xFFD30,
                Luecke(66),
                "83ec1c89e66a006a006a006a0056ff15841aaa006a01681301000068130100006a0056ff15841aaa0085c0740756ff157c1aaa0083c41c8b857cffffff8d742404c3"
            );

            S(0xC4EB0, "6a00", "6a01", "Fenster war im Vollbild so hoch wie breit", "The full screen window was as high as it was wide");

            S(
                0x78642,
                "ca450000",
                "d7450000",
                "Platz für die neuen Bilder der kleinen Karte",
                "Room for the new pictures of the small map"
            );
            S(0x78C3A, "ca450000", "d7450000");
            S(0x17E9D5, "ca450000", "d7450000");
            S(0x17F0C8, "ca450000", "d7450000");

            S(
                0x4F124,
                "8b4df0",
                "8b4de8",
                "Mit einer Waffe in der Hand stieg niemand aufs Pferd",
                "Nobody mounted a horse with a weapon in hand"
            );
            S(0x42742, "8b4df0", "8b4de8");

            S(
                0x1F1FC,
                "e8702ffeff",
                "e80fb80000",
                "Nach dem Speichern oder Laden im Sattel war der Reiter unsichtbar",
                "After saving or loading in the saddle the rider was invisible"
            );
            S(
                0x2AA10,
                Luecke(70),
                "568d71e8ff76108b0d6c709900e82c81fdff84c07427f6868d00000004741effb6d80100008b0d34f79900e85ba7fdff85c074098d48185ee92477fdff8d4e185ee91b77fdff"
            );
            S(0x334F9, "8b45f85f5e", "e97275ffff");
            S(0x2AA70, Luecke(45), "8b4dfcf6818d00000004741783b9d801000000740e80a18d000000fb80898e0000000c8b45f85f5ee9618a0000");
            S(0x29A98, "e818bbfdff", "e813100000");
            S(
                0x2AAB0,
                Luecke(53),
                "8b818c0000002500000c003d00000c00751d51ffb1d80100008b0d34f79900e8c7a6fdff5985c0740b837848007405e9d1aafdffc3"
            );
            S(0x30F5B, "e84123fdff", "e8909bffff");
            S(0x2AAF0, Luecke(14), "f64014027403c20400e9a387fdff");
        }

        public static bool MausRechnet(string exe)
        {
            var s = Stellen.First(x => x.Ort == Maus);
            try
            {
                using (
                    var f = new System.IO.FileStream(
                        exe,
                        System.IO.FileMode.Open,
                        System.IO.FileAccess.Read,
                        System.IO.FileShare.ReadWrite | System.IO.FileShare.Delete
                    )
                )
                {
                    var b = new byte[s.Neu.Length];
                    f.Position = Maus;
                    return f.Read(b, 0, b.Length) == b.Length && b.SequenceEqual(s.Neu);
                }
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        public static void Reparieren(Bau b) => Setzen(b, Stellen);

        internal static void Setzen(Bau b, List<Stelle> stellen)
        {
            var d = b.Lesen(Fassungen.Exe);
            foreach (var s in stellen)
                if (s.Ort + s.Alt.Length > d.Length || !Da(d, s.Ort, s.Alt) && !Da(d, s.Ort, s.Neu))
                    throw new HinweisFehler(
                        T.X(
                            "Die armalion.exe sieht an einer Stelle anders aus als erwartet, deshalb ändere ich nichts.",
                            "The armalion.exe looks different from what I expect, so I change nothing."
                        )
                            + " (0x"
                            + s.Ort.ToString("X")
                            + ")"
                    );
            foreach (var s in stellen)
            {
                s.Neu.CopyTo(d, s.Ort);
                if (s.De != null)
                    b.Sagen(T.X(s.De, s.En));
            }
            b.Schreiben(Fassungen.Exe, d);
        }

        static bool Da(byte[] d, int o, byte[] m)
        {
            for (int i = 0; i < m.Length; i++)
                if (d[o + i] != m[i])
                    return false;
            return true;
        }
    }
}
