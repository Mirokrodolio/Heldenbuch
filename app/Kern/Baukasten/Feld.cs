using System.Collections.Generic;

namespace Ancaria.Kern.Baukasten
{
    public enum Feldart
    {
        Text,
        Mehrzeilig,
        Zahl,
        Schalter,
        Auswahl,
        Kreatur,
        Gegenstand,
        Ort,
        Taste,
        Spieltext,
        Liste,
    }

    public sealed class Feld
    {
        public string Id,
            Name,
            Hilfe = "",
            Vorgabe = "";
        public Feldart Art = Feldart.Text;
        public bool Pflicht;
        public int Laenge = 60;
        public double Min = 0,
            Max = 100,
            Schritt = 1;
        public string Einheit = "";

        public bool Ganz => Art == Feldart.Zahl && Schritt >= 1 && Einheit != "×" && Einheit != "%";
        public List<KeyValuePair<string, string>> Auswahl;
        public Feld[] Unterfelder;
        public int MaxZeilen = 5;
        public string ZeileName = "";

        public int[] Vorschlaege;

        public bool Gruppe;

        public string Nur;

        public bool Selten;

        public string Bei;

        public bool Gilt(Dictionary<string, string> zeile) =>
            Bei == null || zeile.TryGetValue("art", out var a) && System.Array.IndexOf(Bei.Split(','), a) >= 0;

        public bool Englisch;

        public static Feld T(string id, string name, string hilfe, string vorgabe = "", int laenge = 60, bool pflicht = false) =>
            new Feld
            {
                Id = id,
                Name = name,
                Hilfe = hilfe,
                Vorgabe = vorgabe,
                Laenge = laenge,
                Pflicht = pflicht,
            };

        public static Feld M(string id, string name, string hilfe, string vorgabe = "", int laenge = 400, bool pflicht = false) =>
            new Feld
            {
                Id = id,
                Art = Feldart.Mehrzeilig,
                Name = name,
                Hilfe = hilfe,
                Vorgabe = vorgabe,
                Laenge = laenge,
                Pflicht = pflicht,
            };

        public static Feld Z(
            string id,
            string name,
            string hilfe,
            double vorgabe,
            double min,
            double max,
            double schritt = 1,
            string einheit = ""
        ) =>
            new Feld
            {
                Id = id,
                Art = Feldart.Zahl,
                Name = name,
                Hilfe = hilfe,
                Vorgabe = vorgabe.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Min = min,
                Max = max,
                Schritt = schritt,
                Einheit = einheit,
            };

        public static Feld S(string id, string name, string hilfe, bool an) =>
            new Feld
            {
                Id = id,
                Art = Feldart.Schalter,
                Name = name,
                Hilfe = hilfe,
                Vorgabe = an ? "1" : "0",
            };

        public static Feld K(string id, string name, string hilfe, int vorgabe, params int[] vorschlaege) =>
            new Feld
            {
                Id = id,
                Art = Feldart.Kreatur,
                Name = name,
                Hilfe = hilfe,
                Vorgabe = vorgabe > 0 ? vorgabe.ToString() : "",
                Vorschlaege = vorschlaege,
                Pflicht = true,
            };

        public static Feld G(string id, string name, string hilfe, int vorgabe = 0, bool pflicht = false) =>
            new Feld
            {
                Id = id,
                Art = Feldart.Gegenstand,
                Name = name,
                Hilfe = hilfe,
                Vorgabe = vorgabe > 0 ? vorgabe.ToString() : "",
                Pflicht = pflicht,
            };

        public static Feld O(string id, string name, string hilfe, bool pflicht = true) =>
            new Feld
            {
                Id = id,
                Art = Feldart.Ort,
                Name = name,
                Hilfe = hilfe,
                Pflicht = pflicht,
            };

        public static Feld W(string id, string name, string hilfe, string vorgabe, params string[] paare)
        {
            var f = new Feld
            {
                Id = id,
                Art = Feldart.Auswahl,
                Name = name,
                Hilfe = hilfe,
                Vorgabe = vorgabe,
                Auswahl = new List<KeyValuePair<string, string>>(),
            };
            for (int i = 0; i + 1 < paare.Length; i += 2)
                f.Auswahl.Add(new KeyValuePair<string, string>(paare[i], paare[i + 1]));
            return f;
        }

        public static Feld L(string id, string name, string hilfe, string zeile, int max, params Feld[] unter) =>
            new Feld
            {
                Id = id,
                Art = Feldart.Liste,
                Name = name,
                Hilfe = hilfe,
                ZeileName = zeile,
                MaxZeilen = max,
                Unterfelder = unter,
            };

        public Feld AlsGruppe()
        {
            Gruppe = true;
            return this;
        }

        public Feld Nebenbei()
        {
            Selten = true;
            return this;
        }

        public Feld NurBei(string arten)
        {
            Bei = arten;
            return this;
        }

        public string BeiWas;

        public Feld NurBeiWas(string was)
        {
            BeiWas = was;
            return this;
        }

        public Feld NurWenn(string bedingung)
        {
            Nur = bedingung;
            return this;
        }
    }

    public sealed class Werte
    {
        public Dictionary<string, string> Einzeln = new Dictionary<string, string>();
        public Dictionary<string, List<Dictionary<string, string>>> Listen = new Dictionary<string, List<Dictionary<string, string>>>();
        public string this[string id]
        {
            get => Einzeln.TryGetValue(id, out var v) ? v ?? "" : "";
            set => Einzeln[id] = value ?? "";
        }

        public List<Dictionary<string, string>> Liste(string id)
        {
            if (!Listen.TryGetValue(id, out var l))
                Listen[id] = l = new List<Dictionary<string, string>>();
            return l;
        }

        public bool An(string id) => this[id] == "1";

        public Werte Kopie()
        {
            var k = new Werte();
            foreach (var p in Einzeln)
                k.Einzeln[p.Key] = p.Value;
            foreach (var l in Listen)
                k.Listen[l.Key] = l.Value.ConvertAll(z => new Dictionary<string, string>(z));
            return k;
        }

        public double Zahl(string id, double sonst = 0) =>
            double.TryParse(
                this[id].Replace(',', '.'),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out double d
            )
                ? d
                : sonst;
    }
}
