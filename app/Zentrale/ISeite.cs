using System;
using System.Windows;

namespace Ancaria.Zentrale
{
    public interface ISeite
    {
        string Id { get; }
        int Reihenfolge { get; }
        string Titel { get; }
        string Untertitel { get; }
        FrameworkElement Erzeugen(IApp app);
    }

    public interface IApp
    {
        string Spielordner { get; }
        event Action SpielordnerGeaendert;
        void Zeige(string seitenId, object uebergabe = null);
        object Uebergabe { get; }
        void Meldung(string text, bool fehler = false);
        bool Frage(string titel, string text, string ja, string nein);
        Window Fenster { get; }
    }

    public interface IAppMehr : IApp
    {
        Ancaria.Kern.Startzentrale.SpielInfo Info { get; }
        event Action InfoGeaendert;
        Ancaria.Kern.Startzentrale.Gemerkt Gemerkt { get; }
        string Eingabe(string titel, string text, string vorgabe, string ja);
        void Hinweis(string titel, string text);
        int Auswahl(string titel, string text, params string[] knoepfe);
        bool WirdGeschlossen { get; }
        System.Threading.Tasks.Task<bool> Arbeite(string text, Action arbeit);
        void Oeffnen(string ziel);
        void SpielordnerWaehlen();
        void SpielNeuLesen();
        bool HatSeite(string id);
    }
}
