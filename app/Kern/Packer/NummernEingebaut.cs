namespace Ancaria.Kern.Packer
{
    static class NummernEingebaut
    {
        public const string Json =
            @"[
 {
  ""art"": ""quest"",
  ""von"": 0,
  ""bis"": 99,
  ""mod"": ""Sacred Gold (Hauptquests)"",
  ""kontakt"": ""Spiel""
 },
 {
  ""art"": ""quest"",
  ""von"": 151,
  ""bis"": 2504,
  ""mod"": ""Sacred Gold (Nebenquests)"",
  ""kontakt"": ""Spiel""
 },
 {
  ""art"": ""quest"",
  ""von"": 2600,
  ""bis"": 3056,
  ""mod"": ""Sacred Gold (Zufallsquests)"",
  ""kontakt"": ""Spiel""
 },
 {
  ""art"": ""quest"",
  ""von"": 5000,
  ""bis"": 5999,
  ""mod"": ""W77-Karteneditor, jedes Projekt"",
  ""kontakt"": ""nickname, Discord sacred-gold""
 },
 {
  ""art"": ""quest"",
  ""von"": 6000,
  ""bis"": 6003,
  ""mod"": ""Sacred Gold (Unterwelt)"",
  ""kontakt"": ""Spiel""
 },
 {
  ""art"": ""quest"",
  ""von"": 7300,
  ""bis"": 7349,
  ""mod"": ""ancaria-questreihe"",
  ""kontakt"": ""Ancaria-Werkstatt""
 },
 {
  ""art"": ""quest"",
  ""von"": 9000,
  ""bis"": 9522,
  ""mod"": ""Sacred Gold"",
  ""kontakt"": ""Spiel""
 },
 {
  ""art"": ""quest"",
  ""von"": 10000,
  ""bis"": 15084,
  ""mod"": ""Sacred Gold (auch laufend vergebene Zufallsquests)"",
  ""kontakt"": ""Spiel""
 },
 {
  ""art"": ""item"",
  ""von"": 6150,
  ""bis"": 6150,
  ""mod"": ""town-portal"",
  ""kontakt"": ""github.com/kirides/sacred-gear-mods""
 },
 {
  ""art"": ""item"",
  ""von"": 6180,
  ""bis"": 6184,
  ""mod"": ""item-effects"",
  ""kontakt"": ""github.com/kirides/sacred-gear-mods""
 },
 {
  ""art"": ""item"",
  ""von"": 6190,
  ""bis"": 6193,
  ""mod"": ""weapon-veils"",
  ""kontakt"": ""github.com/kirides/sacred-gear-mods""
 },
 {
  ""art"": ""item"",
  ""von"": 7822,
  ""bis"": 7967,
  ""mod"": ""W77-Karteneditor, jedes Projekt"",
  ""kontakt"": ""nickname, Discord sacred-gold""
 },
 {
  ""art"": ""pak"",
  ""von"": 3,
  ""bis"": 3,
  ""mod"": ""Sacred Gold (Zusatz-Pak 03)"",
  ""kontakt"": ""Spiel""
 },
 {
  ""art"": ""quest"",
  ""von"": 0,
  ""bis"": 99,
  ""mod"": ""Sacred Gold (Hauptquests)"",
  ""kontakt"": ""Spiel"",
  ""status"": ""spiel"",
  ""en"": {
   ""mod"": ""Sacred Gold (main quests)"",
   ""kontakt"": ""game""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 151,
  ""bis"": 2504,
  ""mod"": ""Sacred Gold (Nebenquests)"",
  ""kontakt"": ""Spiel"",
  ""status"": ""spiel"",
  ""hinweis"": ""Region mal 100 plus laufende Nummer. Lücken dazwischen bleiben frei, damit nichts durcheinanderkommt."",
  ""en"": {
   ""mod"": ""Sacred Gold (side quests)"",
   ""kontakt"": ""game"",
   ""hinweis"": ""Region times 100 plus a running number. Gaps in between stay empty to avoid mix-ups.""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 2600,
  ""bis"": 3056,
  ""mod"": ""Sacred Gold (Zufallsquests)"",
  ""kontakt"": ""Spiel"",
  ""status"": ""spiel"",
  ""en"": {
   ""mod"": ""Sacred Gold (random quests)"",
   ""kontakt"": ""game""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 3100,
  ""bis"": 4999,
  ""mod"": ""Mod-Baukasten der Ancaria-Werkstatt (Quests)"",
  ""kontakt"": ""Ancaria-Werkstatt"",
  ""status"": ""vorgabe"",
  ""hinweis"": ""Die Kennung des Mods bestimmt, welche Nummer eine gebaute Quest bekommt. Zwei Quests können selten dieselbe treffen, dann einer von beiden eine andere Kennung geben."",
  ""en"": {
   ""mod"": ""Mod builder of the Ancaria-Werkstatt (quests)"",
   ""hinweis"": ""The id of the mod decides which number a built quest gets. Two quests may rarely get the same one; give one of them another id then.""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 5000,
  ""bis"": 5999,
  ""mod"": ""W77-Karteneditor (Standardnummern jedes Projekts)"",
  ""kontakt"": ""nickname, Discord sacred-gold"",
  ""status"": ""vorgabe"",
  ""hinweis"": ""Der Editor gibt jedem Projekt die ersten Nummern ab 5000, die im Spiel frei sind. Zwei Projekte bekommen also dieselben. Ändere sie im Editor bei jeder Quest auf deinen eigenen Block. Das Spiel selbst belegt 5001 bis 5003, 5005 und 5081 bis 5089."",
  ""en"": {
   ""mod"": ""W77 map editor (default numbers of every project)"",
   ""hinweis"": ""The editor gives every project the first numbers from 5000 on that the game does not use. So two projects get the same ones. Change them in the editor, quest by quest, to a block of your own. The game itself uses 5001 to 5003, 5005 and 5081 to 5089.""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 6000,
  ""bis"": 6003,
  ""mod"": ""Sacred Gold (Unterwelt)"",
  ""kontakt"": ""Spiel"",
  ""status"": ""spiel"",
  ""en"": {
   ""mod"": ""Sacred Gold (Underworld)"",
   ""kontakt"": ""game""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 7300,
  ""bis"": 7349,
  ""mod"": ""Ancaria-Werkstatt (Questreihe)"",
  ""kontakt"": ""Ancaria-Werkstatt"",
  ""status"": ""fest"",
  ""hinweis"": ""7349 ist die Probequest."",
  ""en"": {
   ""mod"": ""Ancaria-Werkstatt (quest series)"",
   ""hinweis"": ""7349 is the test quest.""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 7350,
  ""bis"": 7359,
  ""mod"": ""Ancaria-Werkstatt (Armalion in Ancaria)"",
  ""kontakt"": ""Ancaria-Werkstatt"",
  ""status"": ""fest"",
  ""hinweis"": ""Benutzt wird bisher nur 7350."",
  ""en"": {
   ""mod"": ""Ancaria-Werkstatt (Armalion in Ancaria)"",
   ""hinweis"": ""Only 7350 is used so far.""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 7600,
  ""bis"": 7630,
  ""mod"": ""Sacred Gold (Unterwelt)"",
  ""kontakt"": ""Spiel"",
  ""status"": ""spiel"",
  ""en"": {
   ""mod"": ""Sacred Gold (Underworld)"",
   ""kontakt"": ""game""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 9000,
  ""bis"": 9522,
  ""mod"": ""Sacred Gold"",
  ""kontakt"": ""Spiel"",
  ""status"": ""spiel"",
  ""en"": {
   ""kontakt"": ""game""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 9900,
  ""bis"": 9900,
  ""mod"": ""Sacred Gold"",
  ""kontakt"": ""Spiel"",
  ""status"": ""spiel"",
  ""en"": {
   ""kontakt"": ""game""
  }
 },
 {
  ""art"": ""quest"",
  ""von"": 10000,
  ""bis"": 15084,
  ""mod"": ""Sacred Gold (auch laufend vergebene Zufallsquests)"",
  ""kontakt"": ""Spiel"",
  ""status"": ""spiel"",
  ""hinweis"": ""Das Spiel vergibt ab 10000 während des Spielens selbst Nummern."",
  ""en"": {
   ""mod"": ""Sacred Gold (also random quests numbered while you play)"",
   ""kontakt"": ""game"",
   ""hinweis"": ""From 10000 on the game hands out numbers itself while you play.""
  }
 },
 {
  ""art"": ""item"",
  ""von"": 6150,
  ""bis"": 6150,
  ""mod"": ""town-portal"",
  ""kontakt"": ""github.com/kirides/sacred-gear-mods"",
  ""status"": ""fest""
 },
 {
  ""art"": ""item"",
  ""von"": 6180,
  ""bis"": 6184,
  ""mod"": ""item-effects"",
  ""kontakt"": ""github.com/kirides/sacred-gear-mods"",
  ""status"": ""fest""
 },
 {
  ""art"": ""item"",
  ""von"": 6190,
  ""bis"": 6193,
  ""mod"": ""weapon-veils"",
  ""kontakt"": ""github.com/kirides/sacred-gear-mods"",
  ""status"": ""fest""
 },
 {
  ""art"": ""item"",
  ""von"": 6151,
  ""bis"": 6152,
  ""mod"": ""Gear-Beispiele (settest)"",
  ""kontakt"": ""github.com/kirides/sacred-bild"",
  ""status"": ""beispiel"",
  ""hinweis"": ""Nur ein Testmod für Entwickler, der auch 6150 benutzt. Er stört erst, wenn du ihn selbst startest."",
  ""en"": {
   ""mod"": ""Gear examples (settest)"",
   ""hinweis"": ""Only a test mod for developers, which also uses 6150. It gets in the way only if you start it yourself.""
  }
 },
 {
  ""art"": ""item"",
  ""von"": 6160,
  ""bis"": 6162,
  ""mod"": ""Gear-Beispiele (itemfx, itempfx)"",
  ""kontakt"": ""github.com/kirides/sacred-bild"",
  ""status"": ""beispiel"",
  ""hinweis"": ""Nur Testmods für Entwickler. Sie stören erst, wenn du sie selbst startest."",
  ""en"": {
   ""mod"": ""Gear examples (itemfx, itempfx)"",
   ""hinweis"": ""Only test mods for developers. They get in the way only if you start them yourself.""
  }
 },
 {
  ""art"": ""item"",
  ""von"": 7822,
  ""bis"": 7967,
  ""mod"": ""W77-Karteneditor (freie Plätze jedes Projekts)"",
  ""kontakt"": ""nickname, Discord sacred-gold"",
  ""status"": ""vorgabe"",
  ""hinweis"": ""Leere Plätze in Weapon.pak. Der Editor nimmt für jedes Projekt dieselben: 7822 bis 7897, 7928 bis 7940 und 7942 bis 7967."",
  ""en"": {
   ""mod"": ""W77 map editor (free slots of every project)"",
   ""hinweis"": ""Empty slots in Weapon.pak. The editor takes the same ones for every project: 7822 to 7897, 7928 to 7940 and 7942 to 7967.""
  }
 },
 {
  ""art"": ""pak"",
  ""von"": 3,
  ""bis"": 3,
  ""mod"": ""Sacred Gold (Unterwelt)"",
  ""kontakt"": ""Spiel"",
  ""status"": ""spiel"",
  ""hinweis"": ""Items03.pak, Models03.pak und Texture03.pak gehören zum Spiel."",
  ""en"": {
   ""mod"": ""Sacred Gold (Underworld)"",
   ""kontakt"": ""game"",
   ""hinweis"": ""Items03.pak, Models03.pak and Texture03.pak belong to the game.""
  }
 }
]";
    }
}
