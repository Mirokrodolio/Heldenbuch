return {
    id = 'ancaria-cheats',
    name = 'Ancaria: Cheats',
    version = '0.1.0',
    author = 'Ancaria-Werkstatt',
    description = 'Schummeln mit der Maus, nur im Einzelspieler: unverwundbar, Gold, Stufen, jeder Gegenstand, Kampfkünste aller Klassen, Reisen. Esc, dann „Mods“ und „Cheats“. '
        .. '/ Cheats for single player, all by mouse: god mode, gold, levels, any item, arts of all classes, travel. Esc, then "Mods" and "Cheats".',
    recommended = {'ancaria-menue', 'sacred-theme'},
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto',
         choices = {{value = 'auto', label = 'Wie im Spiel / Same as the game'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'erholung', type = 'number', label = 'Schnelle Erholung: wievielmal so schnell / Fast recovery: how many times faster', default = 10, min = 2, max = 100, step = 1},
        {id = 'tempo', type = 'number', label = 'Schneller laufen: Bonus / Faster running: bonus', default = 120, min = 10, max = 400, step = 10},
    },
    keys = {
        {id = 'fenster', label = 'Cheats öffnen / Open the cheats', default = ''},
    },
}
