local MODI = {
    {value = 'original', label = 'Wie im Original / Original'},
    {value = 'langsam', label = 'Langsamer / Slower'},
    {value = 'viel', label = 'Viel langsamer / Much slower'},
    {value = 'sitzung', label = 'Bis zum Laden / Until loading'},
    {value = 'nie', label = 'Nie wieder / Never again'},
}
local function gegend(nr, name)
    local w = {{value = 'wie', label = 'Wie oben / Same as above'}}
    for i = 1, #MODI do w[i + 1] = MODI[i] end
    return {id = 'region' .. nr, type = 'choice', label = name, default = 'wie', choices = w, section = 'Einzelne Regionen / Single regions'}
end
return {
    id = 'ancaria-nachschub',
    name = 'Ancaria: Gegner-Nachschub',
    version = '0.1.0',
    author = 'Ancaria-Werkstatt',
    recommended = {'sacred-theme'},
    description = 'Du bestimmst, wie schnell besiegte Gegner wiederkommen: wie im Original, langsamer oder gar nicht. Auch für jede Region einzeln. Nur im Einzelspieler. / You decide how fast beaten enemies come back: as in the original, slower or not at all. Also per region. Single player only.',
    settings = {
        {id = 'modus', type = 'choice', label = 'Gegner kommen wieder / Enemies come back', default = 'original', choices = MODI, section = 'Nachschub / Respawn'},
        {id = 'langsam_min', type = 'number', label = 'Langsamer: Minuten Pause / Slower: minutes of rest', default = 20, min = 1, max = 60, step = 1, section = 'Nachschub / Respawn'},
        {id = 'viel_min', type = 'number', label = 'Viel langsamer: Minuten Pause / Much slower: minutes of rest', default = 60, min = 10, max = 300, step = 10, section = 'Nachschub / Respawn'},
        {id = 'nur_leer', type = 'bool', label = 'Nur wo du aufgeräumt hast / Only where you cleaned up', default = false, section = 'Nachschub / Respawn',
            tooltip = 'An: Die Pause gilt nur an Orten, an denen du mindestens drei Viertel der Gegner besiegt hast. / On: the rest only counts in places where you beat at least three quarters of the enemies.'},
        gegend(1, 'Südliches Kernland / Southern Heartland'),
        gegend(2, 'Nördliches Kernland / Northern Heartland'),
        gegend(3, 'Sumpfregion / Swamp region'),
        gegend(4, 'Wüste / Desert'),
        gegend(5, 'Nordregion / Northern region'),
        gegend(6, 'Lavaregion / Lava region'),
        gegend(7, 'Shaddar Nur'),
        gegend(8, 'Obere Unterwelt / Upper Underworld'),
        gegend(9, 'Niedere Unterwelt / Lower Underworld'),
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto', section = 'Fenster / Window',
            choices = {{value = 'auto', label = 'Automatisch / Automatic'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
    },
    keys = {
        {id = 'fenster', label = 'Fenster öffnen und schließen / Open and close the window', default = 'ctrl+x'},
    },
}
