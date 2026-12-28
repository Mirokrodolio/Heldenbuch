return {
    id = 'ancaria-chronik',
    name = 'Ancaria: Heldenchronik',
    version = '0.1.1',
    author = 'Ancaria-Werkstatt',
    recommended = {'sacred-theme'},
    description = 'Schreibt still mit, was dein Held erlebt, und erzählt es als Buch mit Kapiteln, Zahlen und Reisekarte. Je Spielstand. / Quietly records what your hero lives through and tells it as a book with chapters, numbers and a travel map. Per savegame.',
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto', section = 'Chronik',
            choices = {{value = 'auto', label = 'Automatisch / Automatic'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'webseite', type = 'bool', label = 'Webseite bei jedem Speichern auffrischen / Refresh the web page with every save', default = true, section = 'Chronik'},
    },
    keys = {
        {id = 'fenster', label = 'Chronik öffnen und schließen / Open and close the chronicle', default = 'f12'},
    },
}
