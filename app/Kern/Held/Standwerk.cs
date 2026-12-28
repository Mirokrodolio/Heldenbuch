using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Spielstand;

namespace Ancaria.Kern.Held
{
    public sealed class Taschenstueck
    {
        public int Nr,
            Typ,
            X,
            Y,
            B,
            H;
    }

    public sealed partial class Heldenwerk
    {
        const int PortalOrt = 0x3AF;
        public const int AllePortale = 0x1FFF;
        byte[] skript;
        byte[] skriptAlt;
        byte[] items;
        byte[] Skript => skript ?? skriptAlt ?? (skriptAlt = f.Lesen(0xA1) ?? throw SacredDatei.Kaputt());

        public int Portale => Lies.I32(held, o + PortalOrt);
        public byte[] Skriptteil => IstHeld ? null : Skript;

        void Schatten()
        {
            if (IstHeld)
                return;
            skript = Skript;
            var m = new byte[] { 0xBE, 0xBA, 0x0D, 0xF0, 0xEF, 0xEF, 0xEF, 0xEF };
            int q = -1;
            for (int p = Lies.Suche(skript, m, Math.Max(0, skript.Length - 0x10000)); p >= 0; p = Lies.Suche(skript, m, p + 1))
                q = p;
            if (q < 0 || q + 20 > skript.Length)
                throw new LeseFehler(
                    T.X(
                        "In diesem Spielstand lassen sich Stufe und Gold nicht sicher ändern.",
                        "Level and gold cannot be changed safely in this save."
                    )
                );
            const uint k = 0xEFEFEFEF;
            BitConverter.GetBytes((uint)Erfahrung ^ k).CopyTo(skript, q + 8);
            BitConverter.GetBytes((uint)Gold ^ k).CopyTo(skript, q + 12);
            BitConverter.GetBytes((uint)Stufe ^ k).CopyTo(skript, q + 16);
        }

        public List<Taschenstueck> Rucksack()
        {
            var l = new List<Taschenstueck>();
            int z = tasche + Zellen;
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 20; x++)
            {
                int c = z + 12 * (y * 20 + x),
                    nr = Lies.I32(taschen, c);
                if (nr != 0 && ort.TryGetValue(nr, out int r))
                    l.Add(
                        new Taschenstueck
                        {
                            Nr = nr,
                            Typ = Lies.I32(dinge, r + 0x16),
                            X = x,
                            Y = y,
                            B = Math.Max(1, (int)taschen[c + 5]),
                            H = Math.Max(1, (int)taschen[c + 6]),
                        }
                    );
            }
            return l;
        }

        void StandAendern(Heldwunsch h)
        {
            if (h.Portale is int po)
            {
                int m = AllePortale & (h.Portalmaske ?? AllePortale);
                I(held, o + PortalOrt, Portale & ~m | po & m);
            }
            if (h.Dazu != null)
                foreach (var t in h.Dazu)
                {
                    if (!satzVon.TryGetValue(t, out int q))
                        throw new LeseFehler(T.X("Diesen Gegenstand kennt das Spiel nicht: ", "The game does not know this item: ") + t);
                    int nr = Neu(t, q);
                    Hineinlegen(nr, t);
                    Zustand(ort[nr], false);
                }
            if (h.Quests != null && h.Quests.Count > 0)
            {
                if (IstHeld)
                    throw new LeseFehler(
                        T.X(
                            "Quests gibt es nur im Spielstand, nicht in der Heldendatei.",
                            "Quests exist only in a save, not in a hero file."
                        )
                    );
                foreach (var q in h.Quests)
                    QuestSetzen(int.Parse(q.Key), q.Value);
            }
        }

        void Weg(int nr)
        {
            var t = Rucksack().FirstOrDefault(x => x.Nr == nr)
                ?? throw new LeseFehler(T.X("Dieses Stück liegt nicht mehr im Rucksack.", "This item is no longer in the backpack."));
            for (int j = 0; j < t.H && t.Y + j < 8; j++)
            for (int i = 0; i < t.B && t.X + i < 20; i++)
                Array.Clear(taschen, tasche + Zellen + 12 * ((t.Y + j) * 20 + t.X + i), 12);
            if (Besitz().ContainsKey(nr))
                return;

            if (!Ding(nr, out int r, out int s))
                return;
            int p0 = r + 4 - Vor,
                p1 = s + Satz + 12;
            if (Lies.U32(dinge, p1 - 4) != Ende)
                return;
            if (!IstHeld)
            {
                if (Lies.U32(dinge, p1) == 0xBAADF00D)
                    p1 += 20;
                else if (Lies.U16(dinge, p1) == 0)
                    p1 += 2;
                if (Lies.U32(dinge, p1) != Anfang)
                    return;
                p1 += 4;
            }
            var neu = new byte[dinge.Length - (p1 - p0) + 4];
            Buffer.BlockCopy(dinge, 0, neu, 0, p0);
            Buffer.BlockCopy(dinge, p1, neu, p0 + 4, dinge.Length - p1);
            bool eins = ReferenceEquals(held, dinge);
            dinge = neu;
            if (eins)
                held = neu;
            Suchen();
        }

        void QuestSetzen(int nr, string lage)
        {
            skript = Skript;
            Questbuch.Orte(skript, out _, out int tafel, out int zahl, out int buch);
            int stelle = -1;
            for (int i = 0; i < zahl && stelle < 0; i++)
                if (Lies.I32(skript, tafel + 8 + i * Questbuch.QuestLaenge) == nr)
                    stelle = tafel + 8 + i * Questbuch.QuestLaenge + 0x120;
            int n = Lies.I32(skript, buch + 0x88),
                platz = -1,
                e = 0;
            for (int i = 0; i < n && platz < 0; i++)
                if (Lies.I32(skript, (e = buch + 0x8C + i * Questbuch.EintragLaenge) + 8) == nr)
                    platz = i;
            if (stelle < 0)
                throw new LeseFehler(T.X("Diese Quest gibt es hier nicht: ", "This quest does not exist here: ") + nr);
            int bits = Lies.I32(skript, stelle) & ~7;
            void Merker(int v) => I(skript, stelle, bits | v);
            if (lage == "erledigt" || lage == "gescheitert")
            {
                if (platz < 0 && lage == "gescheitert")
                    throw new LeseFehler(T.X("Diese Quest hast du noch gar nicht angenommen.", "You have not taken this quest yet."));
                Merker(3);
                if (platz >= 0)
                {
                    I(skript, e + 4, lage == "erledigt" ? 100 : 101);
                    Verfolgen(platz, false);
                }
            }
            else if (lage == "laeuft")
            {
                if (platz < 0)
                    throw new LeseFehler(
                        T.X(
                            "Diese Quest hast du noch nicht angenommen, sie lässt sich nur im Spiel starten.",
                            "You have not taken this quest yet, it can only be started in the game."
                        )
                    );
                Merker(5);
                I(skript, e + 4, 2);
            }
            else if (lage == "neu")
            {
                Merker(1);
                if (platz < 0)
                    return;
                Verfolgen(platz, true);
                var neu = new byte[skript.Length - Questbuch.EintragLaenge];
                Buffer.BlockCopy(skript, 0, neu, 0, e);
                Buffer.BlockCopy(skript, e + Questbuch.EintragLaenge, neu, e, neu.Length - e);
                I(neu, buch + 0x88, n - 1);
                skript = neu;
            }
            else
                throw new LeseFehler(T.X("Unbekannter Queststand: ", "Unknown quest state: ") + lage);

            void Verfolgen(int i, bool raus)
            {
                for (int k = 0; k < 32; k++)
                {
                    int v = Lies.I32(skript, buch + 4 + 4 * k);
                    if (v == i)
                        I(skript, buch + 4 + 4 * k, -1);
                    else if (raus && v > i && v < n)
                        I(skript, buch + 4 + 4 * k, v - 1);
                }
            }
        }

        int Modellart(int quelle)
        {
            if (items == null)
                items = SacredDatei.Roh(Path.Combine(ordner, @"PAK\Items.pak"));
            int zahl = Lies.I32(items, 4);
            int Art(int t)
            {
                if (t <= 0 || t >= zahl)
                    return 0;
                int q = Lies.I32(items, 0x104 + 12 * t);
                return q > 0 && q + 0x2F < items.Length ? items[q + 0x2E] : 0;
            }
            int a = Art(Lies.I32(w, quelle));
            if (a == 0)
                a = Art(Lies.I32(w, quelle - 0x80 + 0x24));
            return a == 0 ? 15 : a;
        }
    }
}
