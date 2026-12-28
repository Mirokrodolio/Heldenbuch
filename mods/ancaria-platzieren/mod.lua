return {
    id = 'ancaria-platzieren',
    name = 'Figuren aufstellen / Place figures',
    version = '0.2.2',
    author = 'Ancaria-Werkstatt',
    description = 'Für Modder: Figuren, Gegner und Händler mit der Maus in die Welt stellen, ihnen einen Laufweg geben, alles gleich ausprobieren und als Mod speichern. Öffnen mit J oder im Ancaria-Menü. Nur im Einzelspieler. '
        .. '/ For modders: put figures, enemies and merchants into the world with the mouse, give them a route, try everything out at once and save it as a mod. Open with J or from the Ancaria menu. Single player only.',
    recommended = {'ancaria-menue', 'sacred-theme'},
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto',
            choices = {{value = 'auto', label = 'Wie das Spiel / Same as the game'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'schutz', type = 'bool', label = 'Held ist beim Aufstellen geschützt / The hero is safe while placing', default = true,
            tooltip = 'Solange das Fenster offen ist, verliert dein Held kein Leben. / While the window is open your hero loses no health.'},
    },
    keys = {
        {id = 'fenster', label = 'Aufstellen öffnen und schließen / Open and close placing', default = 'j'},
    },
}
