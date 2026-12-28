using System;
using System.Collections.Generic;
using System.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public static class Menuestellen
    {
        static readonly List<Programmstellen.Stelle> Stellen = new List<Programmstellen.Stelle>();

        static void S(int ort, string alt, string neu, string de = null, string en = null) =>
            Stellen.Add(Programmstellen.Neu(ort, alt, neu, de, en));

        static string Luecke(int n) => Programmstellen.Luecke(n);

        static readonly string[][] Texte =
        {
            new[]
            {
                "de",
                Zeile(18, "BEENDEN"),
                Zeile(18, "BEENDEN")
                    + N
                    + Zeile(19, "SPEICHERN")
                    + N
                    + Zeile(20, "LADEN")
                    + N
                    + Zeile(21, "KEIN SPIELSTAND VORHANDEN")
                    + N
                    + Zeile(22, "SPIELSTAND")
                    + N
                    + Zeile(23, "HIER GIBT ES NOCH NICHTS EINZUSTELLEN"),
            },
            new[]
            {
                "us",
                Zeile(18, "QUIT"),
                Zeile(18, "QUIT")
                    + N
                    + Zeile(19, "SAVE")
                    + N
                    + Zeile(20, "LOAD")
                    + N
                    + Zeile(21, "NO SAVED GAME")
                    + N
                    + Zeile(22, "SAVED GAME")
                    + N
                    + Zeile(23, "NOTHING TO CHANGE HERE YET"),
            },
            new[] { "us", Zeile(262, "SAVEGAME"), Zeile(262, "LOAD GAME") },
        };
        const string N = "\r\n";

        static string Zeile(int nr, string text) => "#pragma resource" + nr.ToString().PadLeft(8) + ", 1,\"" + text + "\"";

        static Menuestellen()
        {
            S(
                0x105480,
                Luecke(2260),
                string.Concat(
                    "5657b8605f4000ffd0ba9c376800f640040174286a056a0759e81e0300006a056a07bab440680059e80f0300006a05be44336800ba243068005feb0833ffbeb0376800476a056a0759e8ee020000576a068bd659e8e30200005f5ec36a016a07bab037680059e8d1020000c3558bec83ec20e8e5ffffff6a",
                    "006a00e802020000506a026a14b8714440008d4de0ffd0682c0100008d45e06a0250b8fc404000ffd0ba091b40008bc8ffd2b8fd4940008d4de0ffd0c9c36a056a06ba9c37680059e877020000e992ffffff33c0c20400cc4a555000805450004a555000dc5450004a555000ec5450004a55500036555000",
                    "50555000585550006055500068555000405740008f624000a0555000bb454000405740008f62400082565000bb45400083ec18568bf1f64604010f84cb0000000fb786840000005750b8fc4a4000ffd0ba663640008bc8ffd28bf885ff0f84a7000000538b5e3c8d4644894424148bce558b2f8d44241c50",
                    "b8bc584000ffd0f746040001000074348d442410508d44241850b8db344000ffd0ba123a40008bc8ffd2ff742410b87d5640008d4c2420ff742418ffd084c074038b5e408b7424188bcf56ff55180fbfc80fbf4424242bc18bcf992bc2d1f80144241c6a41ff55140fbfc80fbf4424262bc18bcf99680000",
                    "01002bc2d1f8014424248d442420535650ff74243cff55085d5b5f5e83c418c20400538bd956578b53148b42580fb772608b4a4c8b7a5003706c3bcf750c6a1559e85d0100008bc8eb262bf933d28bc7bf04020000f7f73bf0731069c60402000081c10401000003c8eb05b9e8fe66008d434433f62bc88a",
                    "140184d2740e80fa0a74098810404683fe3f7cebff74241033d2c600008bcbe8a4feffff5f5e5bc20400558bec83ec20535657bf7419aa0033f6468d5fbc568d45e068f05c500050ff178d45e068045d500050ff1383c41485c0740e50ff155819aa00465983fe637cd45f8bc65e5bc9c3558bec83ec0cb8",
                    "df264000535657688c000000ffd08bd85985db74528b4510ff752c8b4d248945f48b45148945f8668b45186a00ff7528668945fc668b451c668945fee87200000050ff75208d75f4b83e2c4000ff75088bcb83ec0c8bfcff750ca5a5a5ffd0c703805550008bc35f5e5bc9c3558bec83ec60b8191f400056",
                    "33f65656565656ff750868e8fe660052518d4da0ffd0568d45a05650b8fc404000ffd0ba091b40008bc8ffd2b8336440008d4da0ffd05ec9c2040051b8023b4000ffd0ba8f5840008bc8ffd285c074246a006848a37c006820a37c006a0050b8d23d5800ffd083c41485c074078b400885c07505b8e8fe66",
                    "00c353555657b84d4040008bf1ffd06a0533ffbdcc3468005768060100006a026a2168e7000000688c000000688d0100005556e8d1feffff83c428bb8b2f40008bce50ffd36a05576a156a016a2168b001000068c100000068540100005556e8a5feffff83c42885c07406c70090555000508bceffd36805",
                    "010000576a146a016a1b6a68686a010000bf500300005768085d500056e86ffeffff83c4288bce50ffd3680503000068705550006a036a016a1b6a686893010000575556e848feffff83c4288bce50ffd35f5e5d5bc351535556578bd96a02586a0466894348b8df264000ffd08bf85985ff740bb8c03640",
                    "008bcfffd08bf833f68bc783fe0374078b04b5445d50006805030000500fb686405d5000506a026a296bc629680001000083c00a506a0068cc34680053e8d7fdffff83c428894424108d4424108d4b4c50b8ea574000ffd04683fe047cab5f5e5d5b59c356b8636140008bf1ffd08b563ceb2a8b0285c074",
                    "218138d4496800751983b888000000007510816004fffeffff8b02c7403c5a6460ff83c2043b564072d15ec3568bf1e826fdffff668946645ec381ec5802000053555657ffb4246c020000b8df5340008bd9ffd08bf8897c241885ff74318b734c69cf040200008d96fcfdffff03d1eb1abd040200008a02",
                    "8a0e880646880a4283ed0175f181ea080400003bf272e28b435833ed89686c33c08b4b5c668943608d436450b835174000ffd085ff0f84b50000008bf7bf7419aa00897424148b434c03c58944241083c004508d84244001000068145d500050ff178d442428508d84244c01000050b8cc19aa00ff1083c4",
                    "1483f8ff745b50ff15dc19aa008d44242c50ff15a019aa00595985c07443ff70048b5014ff70088b481081c26c0700008b37415251ff700c8b44242483c008506a1659e823fdffff508b44242c050401000068205d500050ffd68b74243883c42481c50402000083ee01897424140f855affffff8b7c2418",
                    "68085d5000b82a4540008bcbffd08bd085d274258bcf8bc7f7d91bc981e10001000083c105f7d8894a041bc02561666600055a6460ff89423c8bc75f5e5d5b81c458020000c20400535657b8c03140008bf1ffd06a056a006a116a026a2168e70000006a76688d010000bfcc3468005756e8c3fbffff83c4",
                    "28bb8b2f40008bce50ffd36a056a006a176a016a216890010000688101000068300200005756e896fbffff83c4288bce50ffd3680503000068705550006a036a016a216a44684902000068e60000005756e86bfbffff83c4288bce50ffd35f5e5bc3558bec83ec0c5657ff750cbf7d5640008bf1ff7508ff",
                    "d784c07404b001eb576a68586a1b668945fc8d4df458ff750cc745f450030000ff7508c745f86a010000668945feffd784c0742cb8605f4000ffd08b480480e1010fb6c9f7d91bc983e12c8b4c015c0fb741606bc00c83c06403c13bf00f94c05f5ec9c20800f744240400000040753cb8605f4000ffd0f6",
                    "40040174118b407c85c0740af64004010f84f2f7ffff8b0d5cec9a00b8283d4000568b35e41aaa006a006a006a10ffd050ffd65ec3f7442404000000407538b8605f4000ffd08b485c8b406485c9740af64104010f85aef7ffff85c0740af640040174046a07eb026a06596a01bab0376800e8cdfaffffc3",
                    "2e5c534156455c47414d45252e32642e50414b00726200cc534156455f4c4144454e00cc2e5c534156455c257300cccc257320252e32730a252e32642e252e32642e25642020252e32643a252e32640013140512785550007c5550007455500000000000"
                ),
                "Das Laden-Fenster hat jetzt Titel, Laden und Zurück",
                "The load window now has a title, Load and Back"
            );

            S(0x12C4E1, "e8677bedff", "e85c93fdff");

            S(0x12C97F, "e85b8aedff", "e85e90fdff");

            S(0x12CA61, "e8178cedff", "e88491fdff");

            S(
                0x17CE56,
                "e80591e8ff8bc8e8aa62e8ff25ff00000085c0",
                "ff7514e84f8ef8ff83c404e9d1000000909090",
                "Esc führt aus jedem Fenster eine Stufe zurück",
                "Esc goes back one step from every window"
            );

            S(
                0x17D957,
                "8bf46a006a006a108b0d5cec9a00e8be63e8ff50ff15e41aaa003bf4e870600000",
                "ff7514e80783f8ff83c40490909090909090909090909090909090909090909090"
            );

            S(
                0x10CE30,
                "558bec6aff",
                "e9d98affff",
                "Esc-Menü mit Speichern, Laden, Fortfahren und Beenden",
                "Esc menu with Save, Load, Continue and Quit"
            );

            S(0x13F873, "3bf4e86e41040025ff00000085c07404c645f401", "84c07409c645f401e91905000090909090909090");

            S(
                0x7856B,
                "8b4df066c741640000",
                "8b4df0e861d4080090",
                "Ein neues Spiel überschreibt mit Z nicht mehr den Stand des vorigen Helden",
                "A new game no longer overwrites the previous hero’s save with Z"
            );

            S(0x12D0D3, "6a00", "6a01");

            S(
                0x121341,
                "e81d4eeeff",
                "e84e46feff",
                "Einträge ohne Funktion im Hauptmenü sind grau",
                "Main menu entries without a function are gray"
            );

            S(0x12B77A, "e8417aedff", "e8d9a3fdff");
        }

        public static void Reparieren(Bau b)
        {
            var neu = new Dictionary<string, string>();
            foreach (var t in Texte)
            {
                var datei = @"Scripts\" + t[0] + @"\resource.txt";
                if (!neu.TryGetValue(datei, out var x))
                    x = Modelle.Latein.GetString(b.Lesen(datei));
                int Zahl(string s) => (x.Length - x.Replace(s, "").Length) / s.Length;
                if (Zahl(t[2]) != 1)
                    x =
                        Zahl(t[1]) == 1
                            ? x.Replace(t[1], t[2])
                            : throw new HinweisFehler(
                                T.X(
                                    "Dieses Skript sieht anders aus als erwartet, deshalb ändere ich nichts: ",
                                    "This script looks different from what I expect, so I change nothing: "
                                ) + datei
                            );
                neu[datei] = x;
            }
            Programmstellen.Setzen(b, Stellen);
            foreach (var d in neu)
                b.Schreiben(d.Key, Modelle.Latein.GetBytes(d.Value));
        }
    }
}
