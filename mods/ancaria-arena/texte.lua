local X = {}

X.de = {
    titel = 'Arena von Ancaria',
    kaempfen = 'Kämpfen', kaempfen_t = 'Ort und Schwierigkeit wählen, dann geht es los.',
    code = 'Code eingeben', code_t = 'Dieselben Wellen spielen wie ein Freund.',
    liste = 'Bestenliste', liste_t = 'Die besten Kämpfe deiner Helden.',
    zurueck = 'Zurück', schliessen = 'Schließen',
    wahl_stufe = 'Schwierigkeit', wahl_ort = 'Ort', los = 'In die Arena', zufall = 'Neue Wellen',
    dein_code = 'Dein Code', kopieren = 'Code kopieren', kopiert = 'Kopiert.', kopiert_nicht = 'Kopieren hat nicht geklappt.',
    stufen = {[0] = 'Leicht', 'Normal', 'Schwer', 'Albtraum'},
    stufen_t = {[0] = 'Zum Kennenlernen. Weniger Punkte und Gold.', 'Welle 5 ist gut zu schaffen, Welle 20 ist hart.', 'Mehr Gegner, die härter zuschlagen. Mehr Punkte.', 'Für starke Helden. Mehr als doppelte Punkte.'},
    orte = {kolosseum = 'Kolosseum', dunkel = 'Dunkle Arena', wueste = 'Wüste', friedhof = 'Friedhof', lava = 'Lavafeld', eis = 'Eissee'},
    orte_t = {kolosseum = 'Eng, mit Zuschauern auf den Rängen.', dunkel = 'Die gleiche Arena im dunklen Land.', wueste = 'Weites Feld, Gegner von überall.',
        friedhof = 'Zäune und Gräber im Moor.', lava = 'Fester Boden, ringsum Glut.', eis = 'Gefrorener See mit Ruinen.'},
    erste = 'Die ersten Wellen: %s',
    code_frage = 'Füge einen Code oder eine ganze Ergebniskarte ein.', einfuegen = 'Aus der Zwischenablage einfügen', code_feld = 'z. B. 7KQ4-M2XB',
    f_leer = 'Noch kein Code eingegeben.', f_laenge = 'Ein Code hat 8 Zeichen. Hier fehlt etwas oder es ist zu viel.', f_zeichen = 'In einem Code gibt es nur Buchstaben und Ziffern.',
    f_tippfehler = 'Da ist ein Tippfehler drin: Die Prüfstelle passt nicht.',
    code_gut = 'Der Code stimmt.', code_was = '%s, %s', karte_gut = 'Die Karte ist echt: %s (Stufe %d) schaffte %d Wellen und %s Punkte.',
    karte_schlecht = 'An der Karte wurde etwas geändert: Die Prüfziffer passt nicht.', spielen = 'Diesen Code spielen',
    dieser_held = 'Dieser Held', alle_helden = 'Alle Helden', l_leer = 'Noch kein Kampf. Geh in die Arena und hol dir den ersten Eintrag.',
    l_platz = 'Platz', l_held = 'Held', l_punkte = 'Punkte', l_wellen = 'Wellen', l_code = 'Code', l_ort = 'Ort',
    nochmal = 'Nochmal', karte_kopieren = 'Karte kopieren',
    truhe = 'Deine Beute wartet: %s', truhe_holen = 'Beute abholen', truhe_geholt = 'Beute ist im Rucksack.', truhe_voll = 'Im Rucksack ist kein Platz mehr. Der Rest bleibt hier für dich liegen.',
    dinge1 = '1 Gegenstand', dinge = '%d Gegenstände', goldmenge = '%s Gold',
    n_held = 'Lade zuerst einen Helden.', n_netz = 'Die Arena gibt es nur im Einzelspieler.', n_tot = 'Dein Held muss am Leben sein.', n_pferd = 'Steig zuerst vom Pferd ab.', n_ankunft = 'Dein Held kam nicht am Kampfplatz an. Es ist nichts passiert.', n_sonst = 'Gerade geht es nicht. Versuche es gleich noch einmal.',
    lauf_t = 'Du bist gerade in der Arena.', weiter = 'Weiterkämpfen', aufgeben = 'Aufgeben und zurück', aufgeben_t = 'Du behältst alle Gegenstände und das halbe Gold.',
    p_titel = 'Welle %d geschafft', p_punkte = 'Punkte', p_beute = 'Beute bisher', p_zeit = 'Tempo-Bonus (%d s)',
    leben = 'Leben', p_wahl = 'Such dir eine Belohnung aus', p_gewaehlt = 'Mehr gibt es für Gold aus der Arena', p_nimm = 'Nehmen', p_hast = 'Genommen', p_kauf = 'Kaufen: %s Gold', p_teuer = 'Kostet %s Gold', p_naechste = 'Als Nächstes: Welle %d', p_boss = 'Boss: %s', p_regeln = 'Sonderregel: %s', p_regeln2 = 'Sonderregeln: %s', p_keine_regeln = 'Keine Sonderregel',
    heilen = 'Heilen', heilen_t = 'Voll heilen', geheilt = 'Geheilt', p_weiter = 'Weiter zu Welle %d', p_raus = 'Aussteigen mit Beute', p_leer = 'noch nichts',
    gold_karte = 'Extra-Gold', gold_karte_t = '%s Gold zusätzlich zur Beute',
    segen = {kraft = 'Segen der Kraft', schutz = 'Segen des Schutzes', eile = 'Segen der Eile', kugeln = 'Segen des Lebens', beute = 'Segen des Reichtums'},
    segen_t = {kraft = 'Du machst 20 % mehr Schaden, bis der Kampf endet.', schutz = 'Du nimmst 15 % weniger Schaden, bis der Kampf endet.', eile = 'Du läufst schneller, bis der Kampf endet.',
        kugeln = 'Heilkugeln heilen 10 % mehr, bis der Kampf endet.', beute = '25 % mehr Gold, bis der Kampf endet.'},
    segen_kurz = {kraft = 'Kraft', schutz = 'Schutz', eile = 'Eile', kugeln = 'Leben', beute = 'Reichtum'},
    ding_stufe = 'Stufe %d', ding_ab = 'ab Stufe %d',
    e_raus = 'Mit Beute ausgestiegen', e_tot = 'Du bist gefallen', e_auf = 'Aufgegeben', e_weg = 'Kampf beendet',
    e_tot_t = 'Nichts von deinen Sachen ist verloren. Vom Arena-Gold bekommst du die Hälfte.', e_raus_t = 'Alles aus der Arena gehört dir.', e_auf_t = 'Die Gegenstände und das halbe Gold gehören dir.',
    e_rekord = 'Neuer Rekord für %s!', e_platz = 'Platz %d in der Bestenliste von %s', e_wellen = 'Geschaffte Wellen', e_gold = 'Gold', e_dinge = 'Gegenstände', e_karte = 'Ergebniskarte',
    e_karte_t = 'Schick die Karte einem Freund. Mit dem Code spielt er dieselben Wellen.', e_nochmal = 'Nochmal mit demselben Code', e_fertig = 'Fertig',
    a_welle = 'Welle %d', a_gegner = 'Gegner', a_punkte = 'Punkte', a_code = 'Code', a_boss = 'Boss', a_start = 'Gleich geht es los', a_los = 'Kämpfe!', a_geschafft = 'Geschafft!', a_schatz = 'Schatzgegner! Schnell, er haut bald ab.',
    a_schatz_weg = 'Der Schatzgegner ist entkommen.', a_schatz_gold = 'Schatz: %s Gold', a_feuer = 'Runter von den Feuerstellen!', a_ruf = '%s ruft Verstärkung', a_zurueck = 'Zurück in die Arena!', a_pause = 'Pause', a_pause_t = 'Weiter mit %s',
    regeln = {nebel = 'Nebel', schnell = 'Schnelle Gegner', schatz = 'Schatzgegner', zaeh = 'Dicke Haut', schwarm = 'Schwarm', feuer = 'Feuerboden'},
    regeln_t = {nebel = 'Du siehst nur, was nah ist.', schnell = 'Gegner laufen und schlagen schneller.', schatz = 'Einer trägt Gold. Er haut nach 25 Sekunden ab.', zaeh = 'Gegner halten mehr aus.', schwarm = 'Viel mehr Gegner, dafür schwächer.', feuer = 'Der Boden brennt stellenweise.'},
    zuege = {riese = 'Riese', flink = 'Flink', rufer = 'Ruft Verstärkung', dornen = 'Dornen', zaeh = 'Heilt sich'},
    themen = {goblins = 'Goblins', orks = 'Orks', untote = 'Untote', spinnen = 'Spinnen', tiere = 'Wilde Tiere', raeuber = 'Räuber', drachen = 'Drachenbrut', mumien = 'Mumien', riesen = 'Riesen', daemonen = 'Dämonen',
        harpyien = 'Harpyien', piraten = 'Piraten', kult = 'Blutkult', elfen = 'Dunkelelfen', hoelle = 'Höllenbrut', zwerge = 'Tote Zwerge'},
    m_titel = 'Arena', m_geladen = 'Der Spielstand war mitten in der Arena. Du bist wieder an deinem alten Platz.', m_aus = 'Die Arena wurde beendet.', m_beute = 'Deine Beute liegt im Rucksack.', m_rest = 'Ein Teil der Beute wartet im Arena-Fenster.',
    klassen = {gladiator = 'Gladiator', seraphim = 'Seraphim', battlemage = 'Kampfmagier', darkelf = 'Dunkelelf', dark_elf = 'Dunkelelf', woodelf = 'Waldelfe', wood_elf = 'Waldelfe', vampiress = 'Vampirin', dwarf = 'Zwerg', daemon = 'Dämonin'},
    h_leer = 'Zeig auf einen Knopf, dann steht hier, was er macht.',
    h = {['k-kampf'] = 'Du suchst dir Ort und Schwierigkeit aus. Dein Held wird erst geholt, wenn du auf „In die Arena“ klickst.', ['k-code'] = 'Mit einem Code bekommst du genau dieselben Wellen, Bosse und Sonderregeln wie dein Freund.',
        ['k-liste'] = 'Alle Ergebnisse auf diesem PC, für diesen Helden oder für alle.', zurueck = 'Zurück zur ersten Seite.', zu = 'Schließt das Fenster.', los = 'Dein Held wird zum Kampfplatz geholt. Danach kommt er genau hierher zurück.',
        zufall = 'Würfelt andere Wellen aus. Der Code ändert sich.', kopieren = 'Legt den Code in die Zwischenablage. Du kannst ihn verschicken.', einfuegen = 'Holt den Text, den du zuletzt kopiert hast.', spielen = 'Startet mit den Wellen dieses Codes. Ort und Schwierigkeit gehören zum Code.',
        feld = 'Tippe den Code ein. Groß oder klein ist egal, der Strich auch.', ['l-held'] = 'Nur die Kämpfe von diesem Helden.', ['l-alle'] = 'Die besten Kämpfe von allen Helden auf diesem PC.', truhe = 'Legt die Beute in deinen Rucksack.',
        ['r-weiter'] = 'Schließt das Fenster. Der Kampf läuft weiter.', ['r-auf'] = 'Beendet den Kampf. Dein Held kommt zurück an seinen alten Platz.', heilen = 'Heilt deinen Helden ganz. Kostet nichts.', weiter = 'Die nächste Welle beginnt nach drei Sekunden.',
        raus = 'Du nimmst alles mit und kommst zurück an deinen alten Platz.', fertig = 'Schließt das Fenster.', nochmal = 'Dieselben Wellen noch einmal von vorn.', karte = 'Legt die Ergebniskarte als Text in die Zwischenablage.'},
    h_stufe = 'Schwierigkeit: %s', h_ort = 'Ort: %s', h_lohn = 'Eine Belohnung ist geschenkt. Weitere bezahlst du mit Gold aus der Arena, nicht mit deinem eigenen.', h_l_nochmal = 'Spielt die Wellen dieses Eintrags noch einmal.', h_l_karte = 'Legt diese Ergebniskarte in die Zwischenablage.',
    k_kopf = 'ARENA VON ANCARIA', k_held = 'Held', k_stufe = 'Stufe', k_wellen = 'Geschaffte Wellen', k_punkte = 'Punkte', k_code = 'Code', k_pruef = 'Prüfziffer',
    tausender = '.',
}

X.en = {
    titel = 'Arena of Ancaria',
    kaempfen = 'Fight', kaempfen_t = 'Pick a place and a difficulty, then off you go.',
    code = 'Enter a code', code_t = 'Play the same waves as a friend.',
    liste = 'High scores', liste_t = 'The best fights of your heroes.',
    zurueck = 'Back', schliessen = 'Close',
    wahl_stufe = 'Difficulty', wahl_ort = 'Place', los = 'Enter the arena', zufall = 'New waves',
    dein_code = 'Your code', kopieren = 'Copy code', kopiert = 'Copied.', kopiert_nicht = 'Copying did not work.',
    stufen = {[0] = 'Easy', 'Normal', 'Hard', 'Nightmare'},
    stufen_t = {[0] = 'To get to know it. Fewer points and less gold.', 'Wave 5 is quite doable, wave 20 is hard.', 'More enemies that hit harder. More points.', 'For strong heroes. More than double the points.'},
    orte = {kolosseum = 'Colosseum', dunkel = 'Dark Arena', wueste = 'Desert', friedhof = 'Graveyard', lava = 'Lava Field', eis = 'Ice Lake'},
    orte_t = {kolosseum = 'Small, with an audience on the ranks.', dunkel = 'The same arena in the dark land.', wueste = 'Wide field, enemies from everywhere.',
        friedhof = 'Fences and graves on the moor.', lava = 'Firm ground with embers all around.', eis = 'A frozen lake with ruins.'},
    erste = 'The first waves: %s',
    code_frage = 'Paste a code or a whole result card.', einfuegen = 'Paste from the clipboard', code_feld = 'e.g. 7KQ4-M2XB',
    f_leer = 'No code entered yet.', f_laenge = 'A code has 8 characters. Something is missing here, or there is too much.', f_zeichen = 'A code only has letters and digits.',
    f_tippfehler = 'There is a typo in it: the check character does not fit.',
    code_gut = 'The code is right.', code_was = '%s, %s', karte_gut = 'The card is genuine: %s (level %d) beat %d waves and scored %s points.',
    karte_schlecht = 'But the card was changed: the check code does not fit.', spielen = 'Play this code',
    dieser_held = 'This hero', alle_helden = 'All heroes', l_leer = 'No fight yet. Enter the arena and get the first entry.',
    l_platz = 'Rank', l_held = 'Hero', l_punkte = 'Points', l_wellen = 'Waves', l_code = 'Code', l_ort = 'Place',
    nochmal = 'Again', karte_kopieren = 'Copy card',
    truhe = 'Your loot is waiting: %s', truhe_holen = 'Collect loot', truhe_geholt = 'The loot is in your backpack.', truhe_voll = 'Your backpack is full. The rest stays here for you.',
    dinge1 = '1 item', dinge = '%d items', goldmenge = '%s gold',
    n_held = 'Load a hero first.', n_netz = 'The arena is for single player only.', n_tot = 'Your hero has to be alive.', n_pferd = 'Get off your horse first.', n_ankunft = 'Your hero did not reach the arena. Nothing happened.', n_sonst = 'Not possible right now. Try again in a moment.',
    lauf_t = 'You are in the arena right now.', weiter = 'Keep fighting', aufgeben = 'Give up and go back', aufgeben_t = 'You keep all items and half of the gold.',
    p_titel = 'Wave %d beaten', p_punkte = 'Points', p_beute = 'Loot so far', p_zeit = 'Speed bonus (%d s)',
    leben = 'Health', p_wahl = 'Pick one reward', p_gewaehlt = 'More rewards cost arena gold', p_nimm = 'Take it', p_hast = 'Taken', p_kauf = 'Buy: %s gold', p_teuer = 'Costs %s gold', p_naechste = 'Next: wave %d', p_boss = 'Boss: %s', p_regeln = 'Special rule: %s', p_regeln2 = 'Special rules: %s', p_keine_regeln = 'No special rule',
    heilen = 'Heal', heilen_t = 'Heal fully', geheilt = 'Healed', p_weiter = 'On to wave %d', p_raus = 'Leave with the loot', p_leer = 'nothing yet',
    gold_karte = 'Extra gold', gold_karte_t = '%s gold on top of your loot',
    segen = {kraft = 'Blessing of Strength', schutz = 'Blessing of Protection', eile = 'Blessing of Haste', kugeln = 'Blessing of Life', beute = 'Blessing of Riches'},
    segen_t = {kraft = 'You deal 20 % more damage until the fight ends.', schutz = 'You take 15 % less damage until the fight ends.', eile = 'You run faster until the fight ends.',
        kugeln = 'Healing orbs heal 10 % more until the fight ends.', beute = '25 % more gold until the fight ends.'},
    segen_kurz = {kraft = 'Strength', schutz = 'Protection', eile = 'Haste', kugeln = 'Life', beute = 'Riches'},
    ding_stufe = 'Level %d', ding_ab = 'from level %d',
    e_raus = 'Left with the loot', e_tot = 'You have fallen', e_auf = 'Gave up', e_weg = 'Fight over',
    e_tot_t = 'None of your things are lost. You get half of the arena gold.', e_raus_t = 'Everything from the arena is yours.', e_auf_t = 'The items and half of the gold are yours.',
    e_rekord = 'New record for %s!', e_platz = 'Rank %d in the list of %s', e_wellen = 'Waves beaten', e_gold = 'Gold', e_dinge = 'Items', e_karte = 'Result card',
    e_karte_t = 'Send the card to a friend. With the code they play the same waves.', e_nochmal = 'Again with the same code', e_fertig = 'Done',
    a_welle = 'Wave %d', a_gegner = 'Enemies', a_punkte = 'Points', a_code = 'Code', a_boss = 'Boss', a_start = 'Get ready', a_los = 'Fight!', a_geschafft = 'Wave beaten!', a_schatz = 'Treasure enemy! Quick, it will run off soon.',
    a_schatz_weg = 'The treasure enemy got away.', a_schatz_gold = 'Treasure: %s gold', a_feuer = 'Get off the burning spots!', a_ruf = '%s calls for help', a_zurueck = 'Back into the arena!', a_pause = 'Break', a_pause_t = 'Go on with %s',
    regeln = {nebel = 'Fog', schnell = 'Fast enemies', schatz = 'Treasure enemy', zaeh = 'Thick skin', schwarm = 'Swarm', feuer = 'Burning ground'},
    regeln_t = {nebel = 'You only see what is close.', schnell = 'Enemies run and hit faster.', schatz = 'One of them carries gold. It runs off after 25 seconds.', zaeh = 'Enemies can take more.', schwarm = 'Many more enemies, but weaker ones.', feuer = 'The ground burns in places.'},
    zuege = {riese = 'Giant', flink = 'Quick', rufer = 'Calls for help', dornen = 'Thorns', zaeh = 'Heals itself'},
    themen = {goblins = 'Goblins', orks = 'Orcs', untote = 'Undead', spinnen = 'Spiders', tiere = 'Wild animals', raeuber = 'Robbers', drachen = 'Dragon brood', mumien = 'Mummies', riesen = 'Giants', daemonen = 'Demons',
        harpyien = 'Harpies', piraten = 'Pirates', kult = 'Blood cult', elfen = 'Dark elves', hoelle = 'Hell spawn', zwerge = 'Dead dwarves'},
    m_titel = 'Arena', m_geladen = 'This savegame was made inside the arena. You are back at your old place.', m_aus = 'The arena was ended.', m_beute = 'Your loot is in your backpack.', m_rest = 'Some of the loot is waiting in the arena window.',
    klassen = {gladiator = 'Gladiator', seraphim = 'Seraphim', battlemage = 'Battle Mage', darkelf = 'Dark Elf', dark_elf = 'Dark Elf', woodelf = 'Wood Elf', wood_elf = 'Wood Elf', vampiress = 'Vampiress', dwarf = 'Dwarf', daemon = 'Daemon'},
    h_leer = 'Point at a button and this line tells you what it does.',
    h = {['k-kampf'] = 'You pick a place and a difficulty. Your hero is only taken there when you click "Enter the arena".', ['k-code'] = 'A code gives you exactly the same waves, bosses and special rules as your friend.',
        ['k-liste'] = 'All results on this PC, for this hero or for all of them.', zurueck = 'Back to the first page.', zu = 'Closes the window.', los = 'Your hero is taken to the arena and comes back exactly here afterwards.',
        zufall = 'Rolls other waves. The code changes.', kopieren = 'Puts the code into the clipboard, so you can send it.', einfuegen = 'Takes the text you copied last.', spielen = 'Starts with the waves of this code. Place and difficulty are part of it.',
        feld = 'Type the code. Capitals do not matter, neither does the dash.', ['l-held'] = 'Only the fights of this hero.', ['l-alle'] = 'The best fights of all heroes on this PC.', truhe = 'Puts the loot into your backpack.',
        ['r-weiter'] = 'Closes the window. The fight goes on.', ['r-auf'] = 'Ends the fight. Your hero returns to the old place.', heilen = 'Heals your hero fully. It is free.', weiter = 'The next wave starts after three seconds.',
        raus = 'You take everything with you and return to your old place.', fertig = 'Closes the window.', nochmal = 'The same waves again from the start.', karte = 'Puts the result card into the clipboard as text.'},
    h_stufe = 'Difficulty: %s', h_ort = 'Place: %s', h_lohn = 'One reward is free. More of them cost gold from the arena, never your own.', h_l_nochmal = 'Plays the waves of this entry again.', h_l_karte = 'Puts this result card into the clipboard.',
    k_kopf = 'ARENA OF ANCARIA', k_held = 'Hero', k_stufe = 'level', k_wellen = 'Waves beaten', k_punkte = 'Points', k_code = 'Code', k_pruef = 'Check',
    tausender = ',',
}

local deutsch
function X.sprache()
    local wahl = gear.settings.get('sprache')
    if wahl == 'de' or wahl == 'en' then return wahl end
    if deutsch == nil then
        local t = gear.data.object_types
        local id = t and t:find('ORC_WARRIOR.GRN')
        local name = id and t:display_name(id)
        if not name then return 'de' end
        deutsch = name == 'Orkkrieger'
    end
    return deutsch and 'de' or 'en'
end
function X.L() return X[X.sprache()] end

function X.taste()
    local t = gear.keys.label('fenster')
    if X.sprache() == 'de' then t = t:gsub('Home', 'Pos1'):gsub('End$', 'Ende'):gsub('Ctrl', 'Strg'):gsub('Shift', 'Umschalt') end
    return t
end

function X.zahl(n)
    local s = tostring(math.floor((n or 0) + 0.5))
    local p = X.L().tausender
    local r
    repeat s, r = s:gsub('^(-?%d+)(%d%d%d)', '%1' .. p .. '%2') until r == 0
    return s
end

return X
