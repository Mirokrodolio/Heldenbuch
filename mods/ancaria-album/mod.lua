return {
    id = 'ancaria-album',
    name = 'Ancaria: Sammelalbum',
    version = '0.1.0',
    author = 'Ancaria-Werkstatt',
    recommended = {'sacred-theme'},
    description = 'Ein Album für alle 65 Item-Sets: Was deine Helden finden, wird eingeklebt. Für alle Helden zusammen. / An album for all 65 item sets: whatever your heroes find is stuck in, for all heroes together.',
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto', section = 'Album',
            choices = {{value = 'auto', label = 'Automatisch / Automatic'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'meldung', type = 'bool', label = 'Meldung bei neuem Teil / Message for a new piece', default = true, section = 'Album'},
        {id = 'werte', type = 'bool', label = 'Werte unter der Maus / Item details at the mouse', default = true, section = 'Album'},
    },
    keys = {
        {id = 'fenster', label = 'Album öffnen und schließen / Open and close the album', default = 'ctrl+t'},
    },
}
