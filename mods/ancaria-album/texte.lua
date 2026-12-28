local N = require('namen')

local T = {
    titel = {'Sammelalbum', 'Collector\'s Album'},
    album = {'Album', 'Album'}, stand = {'Fortschritt', 'Progress'}, tausch = {'Fehlt & doppelt', 'Missing & spare'},
    suche = {'Set oder Teil suchen', 'Search set or piece'},
    alle_klassen = {'Alle Klassen', 'All classes'}, jeder = {'Für jeden Helden', 'For every hero'},
    f_alle = {'Alle', 'All'}, f_begonnen = {'Begonnen', 'Started'}, f_fertig = {'Fertig', 'Complete'}, f_leer = {'Leer', 'Empty'},
    gesamt = {'%d von %d Teilen  ·  %d von %d Sets fertig', '%d of %d pieces  ·  %d of %d sets complete'},
    nichts = {'Kein Set passt zu dieser Auswahl.', 'No set matches this selection.'},
    unterzeile = {'Set %d  ·  %s  ·  alle Teile tragbar ab Stufe %d', 'Set %d  ·  %s  ·  all pieces usable from level %d'},
    zaehler = {'%d von %d eingeklebt', '%d of %d stuck in'}, fertig = {'Vollständig!', 'Complete!'},
    fehlt = {'fehlt noch', 'missing'}, zurueck = {'Vorige Seite', 'Previous page'}, weiter = {'Nächste Seite', 'Next page'},
    seite = {'Seite %d von %d', 'Page %d of %d'},
    hinweis_leer = {'Zeige mit der Maus auf ein Teil oder einen Knopf, dann steht hier mehr dazu.', 'Point at a piece or a button to read more here.'},
    h_suche = {'Tippe einen Teil des Namens, zum Beispiel „Ring“. Das Album zeigt nur noch passende Sets.', 'Type part of a name, for example "ring". The album then shows only matching sets.'},
    h_klasse = {'Zeigt nur Sets einer Heldenklasse.', 'Shows only the sets of one hero class.'},
    h_zustand = {'Zeigt nur Sets in diesem Zustand.', 'Shows only sets in this state.'},
    h_zurueck = {'Blättert zum Set davor in der Liste links.', 'Turns back to the set before in the list on the left.'},
    h_weiter = {'Blättert zum nächsten Set in der Liste links.', 'Turns to the next set of the list on the left.'},
    h_set = {'Schlägt die Seite dieses Sets auf.', 'Opens the page of this set.'},
    h_zu = {'Schließt das Album.', 'Closes the album.'},
    h_album = {'Die Seiten mit allen Sets.', 'The pages with all sets.'},
    h_stand = {'Wie weit du bist, für jede Klasse.', 'How far you are, for each class.'},
    h_tausch = {'Listen zum Tauschen mit Freunden.', 'Lists for trading with friends.'},
    h_klassenzeile = {'Zeigt die Sets dieser Klasse im Album.', 'Shows the sets of this class in the album.'},
    h_kopieren = {'Legt beide Listen als Text in die Zwischenablage. Danach mit Strg+V in einen Chat einfügen.', 'Puts both lists on the clipboard as text. Then paste them into a chat with Ctrl+V.'},
    h_begonnen = {'Nur Sets auflisten, von denen du schon ein Teil hast.', 'List only sets of which you already have a piece.'},
    h_alles = {'Wirklich alle fehlenden Teile auflisten.', 'List every missing piece.'},
    h_teil = {'Daneben stehen die Werte dieses Teils und welcher Held es hat.', 'Beside it are the values of this piece and which hero has it.'},
    t_fehlt = {'%s fehlt dir noch.', 'You are still missing %s.'},
    t_gefunden = {'%s: eingeklebt am %s durch %s.', '%s: stuck in on %s by %s.'},
    t_wer = {'Jetzt bei: %s.', 'Now with: %s.'}, t_niemand = {'Im Moment hat es keiner deiner Helden mehr.', 'None of your heroes has it any more.'},
    i_fehlt = {'Fehlt noch in deinem Album.', 'Still missing in your album.'}, i_gefunden = {'Eingeklebt am %s durch %s.', 'Stuck in on %s by %s.'},
    wo_g = {'angelegt', 'worn'}, wo_r = {'Rucksack', 'backpack'}, wo_t = {'Truhe', 'chest'},
    s_klasse = {'Klasse', 'Class'}, s_teile = {'Teile', 'pieces'}, s_sets = {'%d von %d Sets', '%d of %d sets'},
    s_zuletzt = {'Zuletzt eingeklebt', 'Stuck in last'}, s_noch_nichts = {'Noch ist das Album leer. Sobald dein Held ein Set-Teil aufhebt, klebt es hier.', 'The album is still empty. As soon as your hero picks up a set piece it is stuck in here.'},
    s_naechstes = {'Fast fertig', 'Almost complete'}, s_nur_noch = {'Es fehlt nur noch: %s', 'Only missing: %s'},
    s_helden = {'Helden im Album', 'Heroes in the album'}, s_held = {'%s, Stufe %d: %d Set-Teile dabei', '%s, level %d: carries %d set pieces'}, s_held_eins = {'%s, Stufe %d: 1 Set-Teil dabei', '%s, level %d: carries 1 set piece'},
    s_helden_hinweis = {'Ein Held kommt dazu, sobald du ihn einmal mit diesem Mod geladen hast.', 'A hero is added as soon as you have loaded it once with this mod.'},
    s_mehr_helden = {'und noch %d', 'and %d more'},
    x_fehlt = {'Das fehlt mir', 'I am missing'}, x_doppelt = {'Habe ich doppelt', 'I have to spare'},
    x_begonnen = {'Nur begonnene Sets', 'Started sets only'}, x_alles = {'Alle Sets', 'All sets'},
    x_kopieren = {'Als Text kopieren', 'Copy as text'}, x_kopiert = {'Kopiert! Jetzt in einen Chat einfügen (Strg+V).', 'Copied! Now paste it into a chat (Ctrl+V).'},
    x_fehler = {'Die Zwischenablage ist gerade belegt. Bitte noch einmal klicken.', 'The clipboard is busy. Please click again.'},
    x_keine_doppelt = {'Im Moment nichts. Doppelt ist ein Teil, wenn deine Helden zusammen mehr als eines haben.', 'Nothing right now. A piece is spare when your heroes have more than one of it together.'},
    x_keine_begonnen = {'Im Moment ist kein Set angefangen und noch unvollständig.', 'Right now no set is started and still incomplete.'},
    x_nichts = {'im Moment nichts', 'nothing right now'},
    x_alles_da = {'Nichts mehr. Das Album ist voll!', 'Nothing any more. The album is full!'},
    x_kopf = {'Mein Sammelalbum in Sacred Gold (%s): %s', 'My collector\'s album in Sacred Gold (%s): %s'},
    neu = {'Neu im Album', 'New in the album'}, neu_set = {'Set vollständig!', 'Set complete!'},
    neu_zeile = {'%s  ·  %d von %d', '%s  ·  %d of %d'}, neu_viele = {'%d neue Teile eingeklebt', '%d new pieces stuck in'},
    neu_viele_zeile = {'aus dem Gepäck von %s', 'from the bags of %s'},
    keine_bilder = {'Die Bilder der Teile zeigt das Spiel nur im Einzelspieler.', 'The game shows the pictures of the pieces in single player only.'},
}

local KLASSEN = {
    seraphim = {'Seraphim', 'Seraphim'}, gladiator = {'Gladiator', 'Gladiator'}, battlemage = {'Kampfmagier', 'Battle Mage'},
    darkelf = {'Dunkelelf', 'Dark Elf'}, woodelf = {'Waldelfin', 'Wood Elf'}, vampiress = {'Vampirin', 'Vampiress'},
    dwarf = {'Zwerg', 'Dwarf'}, daemon = {'Dämonin', 'Daemon'}, alle = {'Für jeden Helden', 'For every hero'},
}

local PLATZ = {
    [0] = {'Schwert', 'Sword'}, [1] = {'Dolch', 'Dagger'}, [3] = {'Säbel', 'Sabre'}, [4] = {'Zweihandschwert', 'Two-handed sword'}, [5] = {'Axt', 'Axe'},
    [6] = {'Zweihandaxt', 'Two-handed axe'}, [7] = {'Schild', 'Shield'}, [8] = {'Bogen', 'Bow'}, [9] = {'Armbrust', 'Crossbow'}, [10] = {'Klingen', 'Blades'},
    [13] = {'Rüstung', 'Armour'}, [14] = {'Ring', 'Ring'}, [15] = {'Amulett', 'Amulet'}, [16] = {'Helm', 'Helmet'}, [17] = {'Armschutz', 'Arm guards'},
    [18] = {'Beinschutz', 'Leg guards'}, [19] = {'Gürtel', 'Belt'}, [20] = {'Schulterschutz', 'Shoulder guards'}, [21] = {'Speer', 'Spear'},
    [22] = {'Hammer', 'Hammer'}, [23] = {'Stangenwaffe', 'Polearm'}, [24] = {'Magierstab', 'Mage staff'}, [26] = {'Stiefel', 'Boots'},
    [27] = {'Handschuhe', 'Gloves'}, [28] = {'Flügel', 'Wings'}, [29] = {'Statue', 'Statue'}, [30] = {'Pistole', 'Pistol'}, [31] = {'Gewehr', 'Rifle'},
    [32] = {'Kanone', 'Cannon'},
}

local function wahl(t) return t and (N.sprache() == 'en' and t[2] or t[1]) or nil end

local L = {}
setmetatable(L, {__index = function(_, k)
    local t = T[k]
    if not t then error('Text fehlt: ' .. tostring(k), 2) end
    return wahl(t)
end})

local M = {L = L, KLASSENFOLGE = {'seraphim', 'gladiator', 'battlemage', 'darkelf', 'woodelf', 'vampiress', 'dwarf', 'daemon', 'alle'}}
function M.klasse(k) return wahl(KLASSEN[k]) or tostring(k or '?') end
function M.platz(p) return wahl(PLATZ[p]) or '?' end
function M.datum(z) return os.date(N.sprache() == 'en' and '%d %b %Y' or '%d.%m.%Y', z) end
return M
