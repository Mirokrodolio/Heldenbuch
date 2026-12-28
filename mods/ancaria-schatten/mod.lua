return {
    id = 'ancaria-schatten',
    name = 'Ancaria: Schattenhelden',
    version = '0.1.0',
    author = 'Ancaria-Werkstatt',
    recommended = {'sacred-theme'},
    description = 'Schicke einem Freund deinen Helden als Schatten: ein kurzer Text genügt. Er kämpft bei ihm als Gegner, nur im Einzelspieler. / Send a friend your hero as a shadow: a short text is enough. It fights as an opponent in their game, single player only.',
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto', section = 'Schattenhelden',
            choices = {{value = 'auto', label = 'Automatisch / Automatic'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'schwere', type = 'choice', label = 'Stärke des Schattens / Strength of the shadow', default = 'normal', section = 'Schattenhelden',
            choices = {{value = 'leicht', label = 'Leicht / Easy'}, {value = 'normal', label = 'Normal'}, {value = 'schwer', label = 'Schwer / Hard'}}},
    },
    keys = {
        {id = 'fenster', label = 'Fenster öffnen und schließen / Open and close the window', default = 'f1'},
    },
}
