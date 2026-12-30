return {
    id = 'ancaria-questreihe',
    name = 'Die stumme Glocke',
    version = '0.1.1',
    author = 'Ancaria-Werkstatt',
    recommended = {'sacred-theme'},
    incompatible = {'reborn'},
    description = 'Sechs neue Aufgaben rund um Schönblick: eine stumme Glocke, ein verschnupfter Goblin, ein toter Chor und ein Boss ohne Kopf. Magda wartet am Brunnen von Schönblick. Übersicht mit Einfg. Nur im Einzelspieler. / '
        .. 'Six new quests around Bellevue: a silent bell, a goblin with a cold, a dead choir and a boss without a head. Magda is waiting by the well in Bellevue. Overview with Insert. Single player only.',
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto',
            choices = {{value = 'auto', label = 'Wie das Spiel / Same as the game'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'reisen', type = 'bool', label = 'Hinreisen erlauben / Allow travelling', default = true,
            tooltip = 'In der Übersicht gibt es einen Knopf, der dich zum nächsten Ziel bringt. / The overview has a button that takes you to the next goal.'},
    },
    keys = {
        {id = 'fenster', label = 'Übersicht öffnen und schließen / Open and close the overview', default = 'insert'},
    },
}
