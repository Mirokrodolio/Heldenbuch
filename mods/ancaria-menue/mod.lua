return {
    id = 'ancaria-menue',
    name = 'Ancaria-Menü',
    version = '0.2.0',
    author = 'Ancaria-Werkstatt',
    description = 'Ein großes Fenster mit Bildern: ein Klick öffnet jeden Ancaria-Mod. Esc und dann „Mods“, oder die Taste Ende. '
        .. '/ One big window with pictures: one click opens any Ancaria mod. Esc and then "Mods", or the End key.',
    recommended = {'sacred-theme'},
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto',
         choices = {{value = 'auto', label = 'Wie im Spiel / Same as the game'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'esc_knopf', type = 'bool', label = 'Knopf im Esc-Menü / Button in the Esc menu', default = true,
         tooltip = 'Zeigt „Mods“ unter dem Menü, das mit Esc aufgeht. / Shows "Mods" below the menu that Esc opens.'},
    },
    keys = {
        {id = 'menue', label = 'Ancaria-Menü öffnen / Open the Ancaria menu', default = 'end'},
    },
}
