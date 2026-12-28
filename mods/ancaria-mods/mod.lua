return {
    id = 'ancaria-mods',
    name = 'Mods im Spiel / Mods in the game',
    version = '0.2.0',
    author = 'Ancaria-Werkstatt',
    description = 'Alle deine Mods in einer verständlichen Liste: was an ist, was neu ist und welcher Mod Probleme macht. Mit der Ancaria-Zentrale suchst du dir hier auch neue Mods und eine ganze Mod-Auswahl aus. Taste Bild auf. '
        .. '/ All your mods in one clear list: what is on, what is new and which mod causes trouble. Together with the Ancaria-Zentrale program you can also pick new mods and a whole mod selection here. Page Up key.',
    recommended = {'sacred-theme', 'ancaria-menue'},
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto',
         choices = {{value = 'auto', label = 'Wie im Spiel / Same as the game'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'hinweise', type = 'bool', label = 'Kurze Hinweise / Short messages', default = true,
         tooltip = 'Meldet Updates und Mods, die Probleme machen. Nie mitten im Kampf. / Tells you about updates and mods with trouble. Never in a fight.'},
        {id = 'kampf', type = 'bool', label = 'Im Kampf geschlossen / Closed in a fight', default = true,
         tooltip = 'Das Fenster geht im Kampf nicht auf und schließt sich, wenn du verletzt wirst. / The window does not open in a fight and closes when you get hurt.'},
    },
    keys = {
        {id = 'fenster', label = 'Mods öffnen und schließen / Open and close the mods window', default = 'pageup'},
    },
}
