return {
    id = 'ancaria-lupe',
    name = 'Modder-Lupe / Modder\'s lens',
    version = '0.1.0',
    author = 'Ancaria-Werkstatt',
    description = 'Zeigt, was unter der Maus liegt: Name, Nummer, Werte, Position. Mit Kopierknöpfen, Merkliste und Suche. Öffnen mit F4. / '
        .. 'Shows what is under the mouse: name, number, values, position. With copy buttons, a list of places and a search. Open it with F4.',
    recommended = {'sacred-theme'},
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto',
            choices = {{value = 'auto', label = 'Wie das Spiel / Same as the game'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'klick', type = 'bool', label = 'Linksklick hält fest / Left click holds', default = true,
            tooltip = 'An: Bei offener Lupe hält ein Linksklick in die Welt die Anzeige fest, der Held läuft nicht los. / On: while the lens is open a left click into the world holds the display, the hero does not walk.'},
    },
    keys = {
        {id = 'lupe', label = 'Lupe öffnen und schließen / Open and close the lens', default = 'f4'},
        {id = 'festhalten', label = 'Anzeige festhalten / Hold the display', default = 'mouse3'},
    },
}
