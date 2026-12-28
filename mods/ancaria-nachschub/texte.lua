local X = {}
local T = {
    de = {
        titel = 'Gegner-Nachschub',
        ein1 = 'Wann besiegte Gegner wiederkommen',
        m_original = 'Wie im Original', s_original = 'Leere Orte füllen sich oft schon beim nächsten Besuch wieder.',
        m_langsam = 'Langsamer', s_langsam = 'Nach deinem letzten Sieg bleibt ein Ort mindestens %d Minuten so, wie er ist.',
        m_viel = 'Viel langsamer', s_viel = 'Nach deinem letzten Sieg bleibt ein Ort mindestens %d Minuten so, wie er ist.',
        m_sitzung = 'Gar nicht, bis du neu lädst', s_sitzung = 'Besiegte Gegner bleiben weg, bis du einen Spielstand lädst.',
        m_nie = 'Gar nicht mehr in diesem Spielstand', s_nie = 'Besiegte Gegner bleiben für immer weg, auch nach dem Laden.',
        s_eine = 'Nach deinem letzten Sieg bleibt ein Ort mindestens eine Minute so, wie er ist.', minuten = '%d Min.',
        wo = 'Wo die Pause gilt', wo_alle = 'Überall', wo_leer = 'Nur wo ich aufgeräumt habe',
        regionen = 'Jede Region für sich', wie = 'Wie links', zurueck = 'Zurück, nichts ändern',
        k_original = 'Original', k_langsam = 'Langsamer', k_viel = 'Viel langsamer', k_sitzung = 'Bis zum Laden', k_nie = 'Nie wieder',
        r_leer = 'noch nicht besucht', r_orte = '%d von %d Orten geräumt',
        hier = 'Hier: %s', hier_keine = 'Hier: keine Region mit Gegnern',
        leben = '%d von %d Gegnern dieses Ortes leben noch.',
        keine = 'An diesem Ort gibt es keine Gegner, die nachwachsen.',
        n_sofort = 'Nachschub wie im Original.', n_min = 'Nachschub frühestens in %d Minuten.', n_eine = 'Nachschub frühestens in einer Minute.', n_nie = 'Hier kommt kein Nachschub.',
        boss = 'Bis zum Regionsboss fehlen noch %s Siege.',
        alles = 'Alle Orte wieder füllen lassen', alles_ok = 'Erledigt: Beim nächsten Besuch füllen sich die Orte wieder.',
        mp = 'Der Nachschub lässt sich nur im Einzelspieler ändern.',
        hinweis = 'Zeig auf einen Knopf, dann steht hier, was er tut.',
        h_zu = 'Fenster schließen.', h_modus = 'Gilt für alle Regionen, die rechts auf „Wie links“ stehen.',
        h_weniger = 'Kürzere Pause.', h_mehr = 'Längere Pause.',
        h_wo_alle = 'Die Pause gilt an jedem Ort, an dem du gekämpft hast.',
        h_wo_leer = 'Die Pause gilt nur an Orten, an denen du mindestens drei Viertel der Gegner besiegt hast.',
        h_region = 'Für diese Region etwas anderes einstellen. Wer den Regionsboss rufen will, nimmt hier „Original“.',
        h_wahl = 'Klick wählt diese Einstellung für die Region.', h_zurueck = 'Zurück zur Liste der Regionen.',
        h_alles = 'Vergisst alle geräumten Orte in diesem Spielstand. Dort kommen wieder Gegner.',
        regionsnamen = {'Südliches Kernland', 'Nördliches Kernland', 'Sumpfregion', 'Wüste', 'Nordregion', 'Lavaregion', 'Shaddar Nur', 'Obere Unterwelt', 'Niedere Unterwelt'},
        menue = 'Bestimme, wie schnell besiegte Gegner wiederkommen.',
    },
    en = {
        titel = 'Enemy respawn',
        ein1 = 'When beaten enemies come back',
        m_original = 'As in the original', s_original = 'Empty places often fill up again on your very next visit.',
        m_langsam = 'Slower', s_langsam = 'After your last win a place stays as it is for at least %d minutes.',
        m_viel = 'Much slower', s_viel = 'After your last win a place stays as it is for at least %d minutes.',
        m_sitzung = 'Not until you load again', s_sitzung = 'Beaten enemies stay away until you load a savegame.',
        m_nie = 'Never again in this savegame', s_nie = 'Beaten enemies stay away for good, even after loading.',
        s_eine = 'After your last win a place stays as it is for at least one minute.', minuten = '%d min',
        wo = 'Where the pause counts', wo_alle = 'Everywhere', wo_leer = 'Only where I cleaned up',
        regionen = 'Each region on its own', wie = 'Same as left', zurueck = 'Back, change nothing',
        k_original = 'Original', k_langsam = 'Slower', k_viel = 'Much slower', k_sitzung = 'Until loading', k_nie = 'Never again',
        r_leer = 'not visited yet', r_orte = '%d of %d places cleared',
        hier = 'Here: %s', hier_keine = 'Here: no region with enemies',
        leben = '%d of %d enemies of this place are still alive.',
        keine = 'No enemies grow back in this place.',
        n_sofort = 'Respawn as in the original.', n_min = 'No respawn for another %d minutes.', n_eine = 'No respawn for another minute.', n_nie = 'Nothing respawns here.',
        boss = '%s more wins until the region boss appears.',
        alles = 'Let all places fill up again', alles_ok = 'Done: places fill up again on your next visit.',
        mp = 'Respawn can only be changed in single player.',
        hinweis = 'Point at a button and this line tells you what it does.',
        h_zu = 'Close the window.', h_modus = 'Counts for every region that is set to “Same as left”.',
        h_weniger = 'Shorter pause.', h_mehr = 'Longer pause.',
        h_wo_alle = 'The pause counts in every place where you fought.',
        h_wo_leer = 'The pause only counts in places where you beat at least three quarters of the enemies.',
        h_region = 'Choose something else for this region. To call the region boss, pick “Original” here.',
        h_wahl = 'Click to use this setting for the region.', h_zurueck = 'Back to the list of regions.',
        h_alles = 'Forgets all cleared places of this savegame. Enemies return there.',
        regionsnamen = {'Southern Heartland', 'Northern Heartland', 'Swamp region', 'Desert', 'Northern region', 'Lava region', 'Shaddar Nur', 'Upper Underworld', 'Lower Underworld'},
        menue = 'Choose how fast beaten enemies come back.',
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
