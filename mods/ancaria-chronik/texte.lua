local N = require('namen')

local T = {
    titel = {'Heldenchronik', 'Hero\'s Chronicle'},
    buch = {'Erzählung', 'Story'}, zahlen = {'Zahlen', 'Numbers'}, reise = {'Reiseweg', 'Journey'},
    zurueck = {'Zurückblättern', 'Turn back'}, weiter = {'Weiterblättern', 'Turn page'}, inhalt = {'Alle Kapitel', 'All chapters'},
    kopieren = {'Als Text kopieren', 'Copy as text'}, webseite = {'Als Webseite sichern', 'Save as web page'},
    blatt = {'Seite %d von %d', 'Page %d of %d'},
    leer = {'Noch steht hier nichts. Lade einen Spielstand oder beginne ein neues Spiel, dann schreibt die Chronik mit.', 'Nothing is written here yet. Load a savegame or start a new game, and the chronicle writes along.'},
    kopiert = {'Kopiert! Jetzt mit Strg+V einfügen.', 'Copied! Now paste it with Ctrl+V.'},
    kopier_fehler = {'Die Zwischenablage ist gerade belegt. Bitte noch einmal klicken.', 'The clipboard is busy. Please click again.'},
    gesichert = {'Gesichert! Öffne im Spielordner: mods\\ancaria-chronik\\Chronik.html', 'Saved! Open in the game folder: mods\\ancaria-chronik\\Chronik.html'},
    sicher_fehler = {'Das Sichern hat nicht geklappt. Einzelheiten stehen in SacredGear.log.', 'Saving did not work. Details are in SacredGear.log.'},
    hinweis_leer = {'Zeige mit der Maus auf einen Knopf, dann steht hier, was er tut.', 'Point at a button to read here what it does.'},
    h_zu = {'Schließt die Chronik.', 'Closes the chronicle.'},
    h_buch = {'Die Geschichte deines Helden, Kapitel für Kapitel.', 'The story of your hero, chapter by chapter.'},
    h_zahlen = {'Siege, Orte, Funde und Tode in Zahlen.', 'Victories, places, finds and deaths in numbers.'},
    h_reise = {'Der Weg deines Helden auf der Karte.', 'The way of your hero on the map.'},
    h_zurueck = {'Eine Seite zurück.', 'One page back.'}, h_weiter = {'Eine Seite weiter.', 'One page on.'},
    h_inhalt = {'Zeigt die Liste aller Kapitel zum Aussuchen.', 'Shows the list of all chapters to choose from.'},
    h_kapitel = {'Schlägt dieses Kapitel auf.', 'Opens this chapter.'},
    h_kopieren = {'Legt die ganze Chronik als Text in die Zwischenablage. Danach mit Strg+V einfügen.', 'Puts the whole chronicle on the clipboard as text. Then paste it with Ctrl+V.'},
    h_webseite = {'Schreibt die Chronik als Seite für den Browser. Du kannst sie außerhalb des Spiels lesen und verschicken.', 'Writes the chronicle as a page for the browser. You can read and share it outside the game.'},
    k_weg = {'Mein Weg', 'My way'}, k_ganz = {'Ganze Karte', 'Whole map'}, k_naeher = {'Näher heran', 'Closer'}, k_weiter = {'Weiter weg', 'Further away'},
    h_weg = {'Zeigt den Teil der Karte, in dem du unterwegs warst.', 'Shows the part of the map you travelled.'},
    h_ganz = {'Zeigt ganz Ancaria.', 'Shows all of Ancaria.'},
    h_naeher = {'Vergrößert die Karte.', 'Enlarges the map.'}, h_kweiter = {'Verkleinert die Karte.', 'Makes the map smaller.'},
    h_karte = {'Ein Klick rückt diese Stelle in die Mitte.', 'A click moves this spot to the middle.'},
    stationen = {'Stationen', 'Stops'}, keine_stationen = {'Noch kein Ort besucht, seit die Chronik mitschreibt.', 'No place visited yet since the chronicle writes along.'},
    nach = {'nach %s', 'after %s'}, sofort = {'von Anfang an', 'from the start'},
    z_held = {'Der Held', 'The hero'}, z_siege = {'Besiegt', 'Defeated'}, z_familien = {'Nach Art', 'By kind'}, z_tode = {'Gefallen gegen', 'Fallen to'},
    z_stufe = {'Stufe', 'Level'}, z_von_bis = {'%d, am Anfang %d', '%d, at the start %d'}, z_zeit = {'Mitgeschriebene Spielzeit', 'Recorded playing time'}, z_tage = {'Tage in Ancaria', 'Days in Ancaria'},
    z_gesamt = {'Siege', 'Victories'}, z_arten = {'Verschiedene Gegner', 'Different foes'}, z_bosse = {'Siege über Bosse', 'Victories over bosses'},
    z_tod = {'Tode', 'Deaths'}, z_orte = {'Besuchte Orte', 'Places visited'}, z_regionen = {'Betretene Regionen', 'Regions entered'}, z_von = {'%d von %d', '%d of %d'},
    z_tiefen = {'Höhlen, Verliese, Hallen', 'Caves, dungeons, halls'},
    z_quests = {'Beendete Aufgaben', 'Finished tasks'}, z_funde = {'Set-Teile und Unikate', 'Set pieces and uniques'}, z_weg = {'Zurückgelegter Weg', 'Distance travelled'}, z_felder = {'%s Felder', '%s tiles'},
    z_gold = {'Meistes Gold im Beutel', 'Most gold in the purse'}, z_keine_siege = {'Noch kein Sieg notiert.', 'No victory recorded yet.'},
    z_seit = {'Mitgeschrieben seit', 'Recorded since'},
    std = {'%d Std. %d Min.', '%d h %d min'}, min = {'%d Min.', '%d min'}, knapp = {'weniger als 1 Min.', 'less than 1 min'},
}
local GRUPPEN = {ungeheuer = {'Ungeheuer', 'Monsters'}, volk = {'Einfaches Volk', 'Common folk'}, tiere = {'Tiere', 'Animals'}, untote = {'Untote', 'Undead'}, soldaten = {'Soldaten', 'Soldiers'},
    orks = {'Orks und Goblins', 'Orcs and goblins'}, daemonen = {'Dämonen', 'Demons'}, echsen = {'Echsen und Drachen', 'Lizards and dragons'}, geister = {'Geister', 'Spirits'},
    elfen = {'Elfen', 'Elves'}, gesindel = {'Banditen', 'Bandits'}}
local KLASSEN = {
    seraphim = {'Seraphim', 'Seraphim'}, gladiator = {'Gladiator', 'Gladiator'}, battlemage = {'Kampfmagier', 'Battle Mage'},
    darkelf = {'Dunkelelf', 'Dark Elf'}, woodelf = {'Waldelfin', 'Wood Elf'}, vampiress = {'Vampirin', 'Vampiress'},
    dwarf = {'Zwerg', 'Dwarf'}, daemon = {'Dämonin', 'Daemon'},
}

local function wahl(t) return t and (N.sprache() == 'en' and t[2] or t[1]) or nil end
local L = {}
setmetatable(L, {__index = function(_, k)
    local t = T[k]
    if not t then error('Text fehlt: ' .. tostring(k), 2) end
    return wahl(t)
end})
local M = {L = L}
function M.klasse(k) return wahl(KLASSEN[k]) or tostring(k or '?') end
function M.gruppe(k) return wahl(GRUPPEN[k]) or k end
function M.datum(z) return os.date(N.sprache() == 'en' and '%d %b %Y' or '%d.%m.%Y', z) end
function M.dauer(s)
    local m = math.floor((s or 0) / 60)
    if m < 1 then return L.knapp end
    if m < 60 then return L.min:format(m) end
    return L.std:format(math.floor(m / 60), m % 60)
end
return M
