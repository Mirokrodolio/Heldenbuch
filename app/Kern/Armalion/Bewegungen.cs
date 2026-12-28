using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Armalion
{
    public static class Bewegungen
    {
        static readonly string[] Waffen = { "BH", "1H", "2H", "2HAXE", "BOW", "XBOW", "SPEAR", "THROW" };

        static readonly Dictionary<string, int> D = Dezember(),
            S = Tafel(
                "IDLE 1 IDLE2 2 IDLE3 3 DEATH 4 HIT 6 CREEP_IDLE 9 SNEAK_IDLE 10 COWERING 19 DOORS_OPEN 20 JUMP 21 PICKPOCKET 22 PICK_UP 23 SNEAK_S 70 SNEAK_L 71 SNEAK_E 72 CLIMB_S 73 CLIMB_L 74 CLIMB_E 75 CREEP_S 82 CREEP_L 83 CREEP_E 84 "
                    + "TALK_L 86 RIDE_IDLE 96 RIDE_DYING 97 RIDE_HIT 98 RIDE_ACTION 99 RIDE_S 102 RIDE_L 103 RIDE_E 104 UN_A 128 UN_B 129 ONE_A 130 ONE_B 131 TWO_A 135 TWO_B 136 DAGGER 137 SPEAR 138 KNIFE 139 BOW 140 XBOW 141 SPEC1 142 D_AVOID 192 D_UN 193 D_ONE 194 D_TWO 195 D_SPEAR 197 D_SHLD 198 M_FIGHT 228 M_CONJ 227 M_HEAL 229 M_ANTI 224"
            );

        static Dictionary<string, int> Tafel(string t)
        {
            var w = t.Split(' ');
            var d = new Dictionary<string, int>();
            for (int i = 0; i < w.Length; i += 2)
                d.Add(w[i], int.Parse(w[i + 1]));
            return d;
        }

        static Dictionary<string, int> Dezember()
        {
            var d = Tafel(
                "IDLE_A 1 IDLE_B 2 CREEP_S 88 CREEP_L 89 CREEP_E 90 CREEP_IDLE 91 HORSE_MOUNT 108 HORSE_RIDE 109 HORSE_DISMOUNT 110 HORSE_IDLE 111 HORSE_DEATH 112 HORSE_HIT 113 HORSE_ATTACK 114 HORSE_DEFEND 115 SNEAK_IDLE 156 SNEAK_S 157 SNEAK_E 158 PICKPOCKET 159 PICKUP 160 ACTION 161 ACTIVATE 162 DEACTIVATE 163 DEATH_A 164 DEATH_B 165 JUMP 166 HIT 167 TALK 168 CLIMB_S 169 CLIMB_L 170 CLIMB_E 171 MAGIC01 192"
            );
            foreach (var g in Tafel("ATTACK_A 32 ATTACK_B 40 ATTACK_X 48 ATTACK_Y 56 DEFEND 64 WALK 72 RUN 80 SNEAK 148 FIDLE 11 IDLE 3"))
                for (int i = 0; i < 8; i++)
                    d.Add(g.Key + "_" + Waffen[i], g.Value + i);
            return d;
        }

        static readonly string[] Angriff =  { "UN_A", "ONE_A", "TWO_A ONE_A", "TWO_A ONE_A", "BOW", "XBOW", "SPEAR TWO_A", "KNIFE" },
            AngriffB =  { "UN_B UN_A", "ONE_B ONE_A", "TWO_B TWO_A ONE_A", "TWO_B TWO_A ONE_A", "BOW", "XBOW", "SPEAR TWO_A", "KNIFE" },
            AngriffX =
            {
                "UN_B UN_A",
                "SPEC1 ONE_B ONE_A",
                "TWO_B TWO_A ONE_A",
                "TWO_B TWO_A ONE_A",
                "BOW",
                "XBOW",
                "SPEAR TWO_A",
                "KNIFE",
            },
            Abwehr =
            {
                "D_UN D_AVOID",
                "D_ONE D_AVOID",
                "D_TWO D_ONE",
                "D_TWO D_ONE",
                "D_AVOID",
                "D_AVOID",
                "D_SPEAR D_TWO D_ONE",
                "D_AVOID",
            };

        static readonly List<KeyValuePair<string, string[]>> Karte = KarteBauen();

        static List<KeyValuePair<string, string[]>> KarteBauen()
        {
            var l = new List<KeyValuePair<string, string[]>>();
            void Z(string ziel, string quellen) => l.Add(new KeyValuePair<string, string[]>(ziel, quellen.Split(' ')));
            for (int i = 0; i < 8; i++)
            {
                var w = Waffen[i];
                Z("ATTACK_A_" + w, Angriff[i]);
                Z("ATTACK_B_" + w, AngriffB[i]);
                Z("ATTACK_X_" + w, AngriffX[i]);
                Z("ATTACK_Y_" + w, AngriffX[i]);
                Z("DEFEND_" + w, Abwehr[i]);
                Z("SNEAK_" + w, "SNEAK_L");
            }
            foreach (
                var z in new[]
                {
                    "CREEP_S CREEP_S",
                    "CREEP_L CREEP_L",
                    "CREEP_E CREEP_E",
                    "CREEP_IDLE CREEP_IDLE",
                    "SNEAK_IDLE SNEAK_IDLE",
                    "SNEAK_S SNEAK_S",
                    "SNEAK_E SNEAK_E",
                    "PICKPOCKET PICKPOCKET",
                    "PICKUP PICK_UP",
                    "ACTION DOORS_OPEN PICK_UP",
                    "ACTIVATE DOORS_OPEN PICK_UP",
                    "DEACTIVATE DOORS_OPEN PICK_UP",
                    "JUMP JUMP",
                    "HIT HIT D_AVOID",
                    "TALK TALK_L",
                    "CLIMB_S CLIMB_S",
                    "CLIMB_L CLIMB_L",
                    "CLIMB_E CLIMB_E",
                    "HORSE_MOUNT RIDE_S",
                    "HORSE_RIDE RIDE_L",
                    "HORSE_DISMOUNT RIDE_E",
                    "HORSE_IDLE RIDE_IDLE",
                    "HORSE_DEATH RIDE_DYING",
                    "HORSE_HIT RIDE_HIT",
                    "HORSE_ATTACK RIDE_ACTION",
                    "HORSE_DEFEND RIDE_HIT",
                    "MAGIC01 M_FIGHT M_CONJ M_ANTI",
                }
            )
            {
                int i = z.IndexOf(' ');
                Z(z.Substring(0, i), z.Substring(i + 1));
            }
            return l;
        }

        static readonly string[] Helden =
            "AMAZONE SORCERESS ELVE_SORCESS WITCH BOR_PRIESTES PX_THIEF_FEM MAGICAN ELVE_MAGICAN DRUID BOR_PRIEST PX_THIEF_MAL".Split(' ');

        public static void Reparieren(Bau b)
        {
            var roh = b.Original("dez", @"PAK\MODELS.PAK", Fassungen.DezModelle);
            var tmp = b.Original("dez", @"PAK\MODELS.TMP");
            b.Halt.ThrowIfCancellationRequested();
            var dez = new Modelle(roh, tmp);
            var alt = new Modelle(roh, tmp);
            var sep = new Modelle(b.Original("sep", @"PAK\MODELS.PAK", Fassungen.SepModelle), null);
            b.Halt.ThrowIfCancellationRequested();
            var lose = Directory
                .GetFiles(Path.Combine(b.Dez, "PAK"))
                .Where(f => f.EndsWith(".GRN", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var ein = dez.LoseEinbauen(lose);
            foreach (var f in ein)
                b.Loeschen(@"PAK\" + f);
            b.Sagen(
                T.X(
                    "Einzelne Bewegungsdateien von ArmaFIX in MODELS.PAK übernommen: ",
                    "Single motion files by ArmaFIX moved into MODELS.PAK: "
                ) + ein.Count
            );
            foreach (var h in Helden)
            {
                int neu = Uebertragen(dez, sep, h, out int vor, out int nach);
                b.Sagen(
                    h
                        + T.X(": belegte Plätze ", ": filled slots ")
                        + vor
                        + " -> "
                        + nach
                        + ", "
                        + neu
                        + T.X(" Bewegungen aus der September-Fassung", " motions from the September version")
                );
                b.Halt.ThrowIfCancellationRequested();
            }
            var diebin = dez.Figur("PX_THIEF_FEM");
            if (diebin.Platz(D["MAGIC01"]) == 0)
                diebin.Platz(D["MAGIC01"], dez.Nummer("SHARED_FEM_M_FIGHT"));
            var ritt = lose.FirstOrDefault(f => Path.GetFileName(f).Equals("BARB_HORSE_RIDE.GRN", StringComparison.OrdinalIgnoreCase));
            Krieger(dez, alt, ritt);
            if (ritt != null)
                b.Loeschen(@"PAK\BARB_HORSE_RIDE.GRN");
            b.Sagen(
                T.X("Krieger: ", "Warrior: ")
                    + HalbGedreht.Length
                    + T.X(" Bewegungen neu gedreht statt halb, ", " motions turned properly instead of halfway, ")
                    + Ungedreht.Length
                    + T.X(" erstmals gedreht", " turned for the first time")
            );
            Luecken(dez, out int nb, out int nt, out int ns);
            b.Sagen(
                T.X("Übrige Figuren: ", "Other characters: ")
                    + nb
                    + T.X("-mal zweiter Angriff wie der erste, ", " times second attack like the first, ")
                    + nt
                    + T.X("-mal Reden wie Stehen, ", " times talking like standing, ")
                    + ns
                    + T.X(" Bogenplätze wie ohne Waffe", " bow slots like unarmed")
            );
            dez.Schreiben(b.Pfad(@"PAK\MODELS.PAK"), b.Pfad(@"PAK\MODELS.TMP"));
            b.Sagen(
                "MODELS.PAK: "
                    + dez.Figuren.Count()
                    + T.X(" Modelle, ", " models, ")
                    + dez.Bewegungen.Count()
                    + T.X(" Bewegungen", " motions")
            );
        }

        static int Belegt(Eintrag m) => Enumerable.Range(0, 256).Count(i => m.Platz(i) != 0);

        static int Uebertragen(Modelle dez, Modelle sep, string held, out int vor, out int nach)
        {
            var sb = sep.Bewegungen.ToList();
            var m = dez.Figur(held);
            var q = sep.Figur(held);
            vor = Belegt(m);
            var neu = new HashSet<string>();
            void Setz(string ziel, string[] quellen, bool ersetzen)
            {
                if (m.Platz(D[ziel]) != 0 && !ersetzen)
                    return;
                foreach (var s in quellen)
                {
                    int w = q.Platz(S[s]);
                    if (w == 0)
                        continue;
                    neu.Add(sb[w].Name);
                    m.Platz(D[ziel], dez.Dazu(sb[w]));
                    return;
                }
            }
            foreach (var z in Karte)
                Setz(z.Key, z.Value, false);

            if (sb[q.Platz(S["IDLE3"])].Name.ToUpperInvariant().Contains("FIGHT"))
                foreach (var w in Waffen)
                    Setz("FIDLE_" + w, new[] { "IDLE3" }, true);
            nach = Belegt(m);
            return neu.Count;
        }

        static readonly string[] HalbGedreht = "ATTACK_A_2H ATTACK_B_2H ATTACK_A_BH TALK PICKUP SNEAK_S SNEAK_BH SNEAK_E SNEAK_IDLE CREEP_S CREEP_L CREEP_E CREEP_IDLE".Split(
                ' '
            ),
            Ungedreht = "DEFEND_BH DEFEND_2H JUMP DEATH_A HORSE_ATTACK HORSE_DEFEND HORSE_HIT HORSE_DEATH HORSE_DISMOUNT CLIMB_S CLIMB_L CLIMB_E".Split(
                ' '
            );

        static void Krieger(Modelle dez, Modelle alt, string ritt)
        {
            foreach (var n in HalbGedreht.Concat(Ungedreht))
            {
                int i = dez.Nummer("BARB_" + n);
                dez.Bewegungen.ElementAt(i).Daten = new Stueck(Drehung.Rechtsherum(alt.Bewegungen.ElementAt(i).Daten.Kopie()));
            }
            {
                int i = dez.Nummer("BARB_ATTACK_Y_1H");
                dez.Bewegungen.ElementAt(i).Daten = alt.Bewegungen.ElementAt(i).Daten;
            }
            var m = dez.Figur("WARRIOR");
            if (ritt != null)
            {
                var d = File.ReadAllBytes(ritt);
                int i = dez.Dazu(new Eintrag(false, dez.Bewegung("BARB_HORSE_IDLE").Satz, new Stueck(d)), "BARB_HORSE_RIDE.GRN");
                m.Platz(D["HORSE_RIDE"], i);
                var e = dez.Bewegungen.ElementAt(i);
                e.Zahl(48, Drehung.Dauer(e.Daten.Kopie()));
            }
            foreach (var p in new[] { "CLIMB_S", "CLIMB_L", "CLIMB_E" })
                if (m.Platz(D[p]) == 0)
                    m.Platz(D[p], dez.Nummer("BARB_" + p));
        }

        static void Luecken(Modelle dez, out int nb, out int nt, out int ns)
        {
            nb = nt = ns = 0;
            foreach (var m in dez.Figuren)
            {
                foreach (var w in Waffen)
                    if (m.Platz(D["ATTACK_A_" + w]) != 0 && m.Platz(D["ATTACK_B_" + w]) == 0)
                    {
                        m.Platz(D["ATTACK_B_" + w], m.Platz(D["ATTACK_A_" + w]));
                        nb++;
                    }
                foreach (var w in new[] { "BOW", "XBOW" })
                {
                    if (m.Platz(D["ATTACK_A_" + w]) == 0)
                        continue;
                    foreach (var g in new[] { "FIDLE_", "DEFEND_", "WALK_", "RUN_" })
                    {
                        int q = m.Platz(D[g + "BH"]);
                        if (q == 0 && g == "FIDLE_")
                            q = m.Platz(D["IDLE_BH"]);
                        if (q != 0 && m.Platz(D[g + w]) == 0)
                        {
                            m.Platz(D[g + w], q);
                            ns++;
                        }
                    }
                }
                if (m.Platz(D["IDLE_A"]) != 0 && m.Platz(D["WALK_BH"]) != 0 && m.Platz(D["TALK"]) == 0)
                {
                    m.Platz(D["TALK"], m.Platz(D["IDLE_A"]));
                    nt++;
                }
            }
        }
    }

    static class Drehung
    {
        struct Teil
        {
            public int Art,
                Ort;
        }

        static int Z(byte[] b, int o) => BitConverter.ToInt32(b, o);

        static float F(byte[] b, int o) => BitConverter.ToSingle(b, o);

        static void F(byte[] b, int o, double v) => BitConverter.GetBytes((float)v).CopyTo(b, o);

        static List<Teil> Liste(byte[] b)
        {
            int s = -1;
            for (int o = 0x60; (uint)Z(b, o) >> 16 == 0xCA5E; o += 20)
                if ((Z(b, o) & 0xFFFF) == 0x103)
                    s = Z(b, o + 8);
            if (s < 0)
                throw new InvalidDataException("GRN");
            var l = new List<Teil>();
            int n = Z(b, s);
            for (int i = 0; i < n; i++)
                l.Add(new Teil { Art = Z(b, s + 16 + 12 * i) & 0xFFFF, Ort = s + Z(b, s + 20 + 12 * i) });
            return l;
        }

        static void Spur(byte[] b, string knochen, out int orte, out int zahlOrte, out int drehungen, out int zahlDrehungen)
        {
            var l = Liste(b);
            int t = l.First(x => x.Art == 0x200).Ort;
            var s = Modelle.Latein.GetString(b, t + 8, Z(b, t + 4)).Split('\0').Take(Z(b, t)).ToList();
            var namen = new List<string>();
            bool name = false;
            var bb = l.Where(x => x.Art == 0xB00).Select(x => x.Ort).ToList();
            foreach (var x in l)
            {
                if (x.Art == 0xF00)
                    namen.Add(null);
                else if (x.Art == 0xF01 && namen.Count > 0)
                    name = s[Z(b, x.Ort)] == "__ObjectName";
                else if (x.Art == 0xF02 && namen.Count > 0 && name)
                {
                    int v = Z(b, x.Ort + 4);
                    namen[namen.Count - 1] = v >= 0 && v < s.Count ? s[v] : null;
                }
            }
            foreach (var x in l.Where(x => x.Art == 0x1204))
            {
                int h = Z(b, x.Ort),
                    np = Z(b, x.Ort + 24),
                    nr = Z(b, x.Ort + 28),
                    ns = Z(b, x.Ort + 32),
                    i = h > 0 && h <= bb.Count ? Z(b, bb[h - 1]) : h;
                if (i <= 0 || i > namen.Count || namen[i - 1] != knochen)
                    continue;
                orte = x.Ort + 52 + 4 * (np + nr + ns);
                zahlOrte = np;
                drehungen = orte + 12 * np;
                zahlDrehungen = nr;
                return;
            }
            throw new InvalidDataException("GRN: " + knochen);
        }

        public static byte[] Rechtsherum(byte[] b)
        {
            const double c = 6.123233995736766e-17,
                s = -1.0,
                hs = -0.7071067811865476,
                hc = 0.7071067811865476;
            Spur(b, "Bip01", out int po, out int pn, out int qo, out int qn);
            for (int i = 0; i < pn; i++)
            {
                int o = po + 12 * i;
                double x = F(b, o),
                    y = F(b, o + 4);
                F(b, o, c * x - s * y);
                F(b, o + 4, s * x + c * y);
            }
            for (int i = 0; i < qn; i++)
            {
                int o = qo + 16 * i;
                double x = F(b, o),
                    y = F(b, o + 4),
                    z = F(b, o + 8),
                    v = F(b, o + 12);
                F(b, o, hc * x - hs * y);
                F(b, o + 4, hc * y + hs * x);
                F(b, o + 8, hc * z + hs * v);
                F(b, o + 12, hc * v - hs * z);
            }
            return b;
        }

        public static int Dauer(byte[] b)
        {
            double t = 0;
            foreach (var x in Liste(b).Where(x => x.Art == 0x1204))
            {
                int n = Z(b, x.Ort + 24) + Z(b, x.Ort + 28);
                if (n > 0 && n < 10000)
                    for (int i = 0; i < n; i++)
                        t = Math.Max(t, F(b, x.Ort + 52 + 4 * i));
            }
            return (int)Math.Round(t * 1000);
        }
    }
}
