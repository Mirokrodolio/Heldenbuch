local X = {}
local T = {
    de = {
        titel = 'Zufalls-Ancaria',
        k_wort = 'Dein Startwort', eingabe = 'z. B. WOLFSMOND-42', wuerfeln = 'Würfeln',
        s_wort = 'Gleiches Wort, gleiche Mischung: Gib es Freunden weiter und vergleicht eure Karten.',
        k_was = 'Was gemischt wird',
        w_gegner = 'Gegner', s_gegner = 'Jede Gegnerart wird in jeder Gegend durch eine andere ersetzt.',
        gerecht = 'Stufengerecht', wild = 'Wild',
        w_ware = 'Händler', s_ware = 'Jeder Händler bekommt andere Lieblingswaren und eine eigene Güte.',
        w_beute = 'Beute', s_beute = 'Jede Gegnerart lässt andere Dinge fallen als gewohnt.',
        los = 'Ancaria mischen', abbrechen = 'Zurück zur Karte',
        k_woche = 'Wochenprüfung', s_woche = 'Diese Woche haben alle dasselbe Wort. Du hast 60 Minuten Spielzeit: Wie viele Siege schaffst du?',
        woche_los = 'Wochenprüfung starten',
        karte = 'Ergebniskarte', karte_woche = 'Wochenprüfung KW %d/%d',
        z_wort = 'Startwort', z_zeit = 'Spielzeit', z_siege = 'Siege', z_tode = 'Tode', z_fund = 'Bester Fund', z_held = 'Held', z_zeichen = 'Prüfzeichen', z_was = 'Gemischt',
        kein_fund = 'noch keiner', stufe = 'Stufe %d', stufe_von = 'Stufe %d bis %d',
        laeuft = 'Die Mischung läuft.', aus = 'Die Mischung ist ausgeschaltet. Gegner, Händler und Beute sind wie im Original.',
        rest = 'Noch %d Minuten.', fertig = 'Die 60 Minuten sind um. Das Ergebnis steht fest.',
        kopieren = 'Karte kopieren', kopiert = 'Kopiert. Füge sie mit Strg+V ein.', kopierfehler = 'Das Kopieren hat nicht geklappt. Versuch es noch einmal.',
        ausschalten = 'Ausschalten', einschalten = 'Wieder einschalten', neues = 'Neues Wort',
        k_hier = 'Hier in der Gegend', hier_nichts = 'Gerade ist kein getauschter Gegner in der Nähe.', statt = '%s statt %s',
        k_frage = 'Neu mischen', frage = 'Die Karte mit %s (%d Siege) wird dabei gelöscht.', ja = 'Neu mischen', nein = 'Abbrechen',
        m_an = 'Ancaria ist gemischt: %s', m_aus = 'Ancaria ist wieder wie im Original.', m_fertig = 'Wochenprüfung vorbei: %d Siege',
        mp = 'Zufalls-Ancaria gibt es nur im Einzelspieler.', kein_wort = 'Gib erst ein Wort ein oder würfle eins.',
        nichts_gewaehlt = 'Wähle mindestens eins aus: Gegner, Händler oder Beute.',
        hinweis = 'Zeig auf einen Knopf, dann steht hier, was er tut. Quests und ihre Gegner bleiben immer, wie sie sind.',
        h_zu = 'Fenster schließen. Die Mischung läuft weiter.', h_wort = 'Buchstaben und Zahlen, groß oder klein ist egal.',
        h_wuerfeln = 'Denkt sich ein neues Wort aus.', h_gegner = 'Gegner mischen: an oder aus.', h_ware = 'Händlerware mischen: an oder aus.', h_beute = 'Beute mischen: an oder aus.',
        h_gerecht = 'Es kommen nur Gegner, die ungefähr so stark sind wie die, die sie ersetzen.',
        h_wild = 'Jede Art kann überall auftauchen. Manche sind viel zäher als gewohnt. Die Stufe bleibt gleich.',
        h_los = 'Mischt ab sofort diesen Spielstand. Du kannst es jederzeit ausschalten.', h_abbrechen = 'Nichts ändern.',
        h_woche = 'Mischt mit dem Wort dieser Woche. Alles ist gemischt, die Gegner sind stufengerecht.',
        h_kopieren = 'Legt die Karte als Text in die Zwischenablage, zum Beispiel für einen Chat.',
        h_ausschalten = 'Alles wird wieder wie im Original. Die Karte bleibt erhalten.', h_einschalten = 'Mischt weiter mit demselben Wort und zählt weiter.',
        h_neues = 'Ein anderes Wort wählen.',
        menue = 'Ein Startwort mischt Gegner, Händler und Beute neu. Zum Vergleichen mit Freunden.',
        klassen = {seraphim = 'Seraphim', gladiator = 'Gladiator', battlemage = 'Kampfmagier', darkelf = 'Dunkelelf', woodelf = 'Waldelfin', vampiress = 'Vampirin', dwarf = 'Zwerg', daemon = 'Dämonin'},
        grade = {[0] = 'Bronze', 'Silber', 'Gold', 'Platin', 'Niob'},
        guete = {normal = 'gewöhnlich', magic = 'magisch', rare = 'selten', set = 'Set', unique = 'einzigartig'},
    },
    en = {
        titel = 'Random Ancaria',
        k_wort = 'Your start word', eingabe = 'e.g. WOLFMOON-42', wuerfeln = 'Roll the dice',
        s_wort = 'Same word, same mix: pass it on to friends and compare your cards.',
        k_was = 'What gets shuffled',
        w_gegner = 'Enemies', s_gegner = 'In every area each kind of enemy is replaced by another.',
        gerecht = 'Fair', wild = 'Wild',
        w_ware = 'Merchants', s_ware = 'Every merchant gets other favourite wares and a quality of their own.',
        w_beute = 'Loot', s_beute = 'Every kind of enemy drops other things than usual.',
        los = 'Shuffle Ancaria', abbrechen = 'Back to the card',
        k_woche = 'Weekly test', s_woche = 'This week everyone has the same word. You have 60 minutes of play time: how many wins can you get?',
        woche_los = 'Start the weekly test',
        karte = 'Result card', karte_woche = 'Weekly test, week %d/%d',
        z_wort = 'Start word', z_zeit = 'Play time', z_siege = 'Wins', z_tode = 'Deaths', z_fund = 'Best find', z_held = 'Hero', z_zeichen = 'Check code', z_was = 'Shuffled',
        kein_fund = 'none yet', stufe = 'level %d', stufe_von = 'level %d to %d',
        laeuft = 'The shuffle is running.', aus = 'The shuffle is switched off. Enemies, merchants and loot are as in the original.',
        rest = '%d minutes left.', fertig = 'The 60 minutes are over. The result is final.',
        kopieren = 'Copy the card', kopiert = 'Copied. Paste it with Ctrl+V.', kopierfehler = 'Copying did not work. Please try again.',
        ausschalten = 'Switch off', einschalten = 'Switch on again', neues = 'New word',
        k_hier = 'Around here', hier_nichts = 'No replaced enemy is near right now.', statt = '%s instead of %s',
        k_frage = 'Shuffle again', frage = 'This deletes the card of %s (%d wins).', ja = 'Shuffle again', nein = 'Cancel',
        m_an = 'Ancaria is shuffled: %s', m_aus = 'Ancaria is back to the original.', m_fertig = 'Weekly test over: %d wins',
        mp = 'Random Ancaria works in single player only.', kein_wort = 'Enter a word first, or roll one.',
        nichts_gewaehlt = 'Pick at least one: enemies, merchants or loot.',
        hinweis = 'Point at a button and this line tells you what it does. Quests and their enemies always stay as they are.',
        h_zu = 'Close the window. The shuffle keeps running.', h_wort = 'Letters and digits; upper or lower case does not matter.',
        h_wuerfeln = 'Makes up a new word.', h_gegner = 'Shuffle enemies: on or off.', h_ware = 'Shuffle merchants\' wares: on or off.', h_beute = 'Shuffle loot: on or off.',
        h_gerecht = 'Only enemies that are about as strong as the ones they replace.',
        h_wild = 'Any kind can turn up anywhere. Some are much tougher than usual. The level stays the same.',
        h_los = 'Shuffles this savegame from now on. You can switch it off at any time.', h_abbrechen = 'Change nothing.',
        h_woche = 'Shuffles with this week\'s word. Everything is shuffled, the enemies are fair.',
        h_kopieren = 'Puts the card on the clipboard as text, for a chat for example.',
        h_ausschalten = 'Everything goes back to the original. The card is kept.', h_einschalten = 'Goes on with the same word and keeps counting.',
        h_neues = 'Choose another word.',
        menue = 'A start word shuffles enemies, merchants and loot. Compare with friends.',
        klassen = {seraphim = 'Seraphim', gladiator = 'Gladiator', battlemage = 'Battle Mage', darkelf = 'Dark Elf', woodelf = 'Wood Elf', vampiress = 'Vampiress', dwarf = 'Dwarf', daemon = 'Daemon'},
        grade = {[0] = 'Bronze', 'Silver', 'Gold', 'Platinum', 'Niobium'},
        guete = {normal = 'common', magic = 'magic', rare = 'rare', set = 'set', unique = 'unique'},
    },
}
X.alle = T
function X.deutsch()
    local w = gear.settings.get('sprache')
    if w ~= 'auto' then return w == 'de' end
    if X.auto == nil then
        local t = gear.data.object_types
        local id = t:find('ORC_WARRIOR.GRN')
        X.auto = id ~= nil and t:display_name(id) == 'Orkkrieger'
    end
    return X.auto
end
X.L = setmetatable({}, {__index = function(_, k) return (X.deutsch() and T.de or T.en)[k] end})
function X.zahl(n)
    local s = tostring(math.floor(n))
    local p = X.deutsch() and '.' or ','
    while true do local m; s, m = s:gsub('^(%-?%d+)(%d%d%d)', '%1' .. p .. '%2'); if m == 0 then return s end end
end
return X
