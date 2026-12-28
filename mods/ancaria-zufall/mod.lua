return {
    id = 'ancaria-zufall',
    name = 'Ancaria: Zufalls-Ancaria',
    version = '0.1.0',
    author = 'Ancaria-Werkstatt',
    recommended = {'sacred-theme'},
    description = 'Ein Startwort mischt Gegner, Händlerware und Beute neu. Gleiches Wort, gleiche Mischung: vergleiche dich mit Freunden. Quests bleiben, wie sie sind. Nur im Einzelspieler. / One start word shuffles enemies, merchants and loot. Same word, same mix: compare with friends. Quests stay as they are. Single player only.',
    settings = {
        {id = 'meldung', type = 'bool', label = 'Meldung beim Mischen / Message when shuffling', default = true, section = 'Zufalls-Ancaria'},
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto', section = 'Zufalls-Ancaria',
            choices = {{value = 'auto', label = 'Automatisch / Automatic'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
    },
    keys = {
        {id = 'fenster', label = 'Fenster öffnen und schließen / Open and close the window', default = 'ctrl+z'},
    },
}
