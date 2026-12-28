using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ancaria.Kern.Quellen
{
    public enum PaketArt
    {
        GearMod,
        Erweiterung,
        Spieldateien,
        Unbekannt,
    }

    public sealed class PaketDatei
    {
        public string Von,
            Nach;
        public long Groesse;
    }

    public sealed class Angebot
    {
        public string Id,
            Name,
            Version,
            Autor,
            Beschreibung,
            BildUrl,
            Seite,
            Aenderungen;
        public PaketArt Art = PaketArt.Unbekannt;
        public string PaketUrl;
        public string Sha256;
        public DateTime? Datum;
        public bool NurBrowser;
        public string PfadImPaket = "";
        public List<PaketDatei> Dateien;
        public List<string> Braucht = new List<string>(),
            Empfohlen = new List<string>(),
            Unvertraeglich = new List<string>();
        public List<Angebot> Aeltere = new List<Angebot>();

        public string Lokal;
        public string DateiName,
            Md5;
        public long DateiGroesse;
        public bool AusQuelltext;
    }

    public sealed class Quellenstand
    {
        public string Titel,
            Etag,
            Hinweis;
        public bool Unveraendert;
        public List<Angebot> Angebote = new List<Angebot>();
    }

    public sealed class Antwort
    {
        public int Status;
        public string Etag,
            EndUrl;
        public byte[] Daten;
    }

    public interface IHoler
    {
        Task<Antwort> Holen(string url, string etag, long maxBytes, CancellationToken ct);
    }

    public interface IQuelle
    {
        string Id { get; }
        int Reihenfolge { get; }
        bool Erkennt(string eingabe);
        Task<Quellenstand> Lesen(string eingabe, string etag, IHoler holer, CancellationToken ct);
    }
}
