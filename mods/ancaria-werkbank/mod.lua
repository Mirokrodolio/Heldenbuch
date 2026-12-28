return {
    id = 'ancaria-werkbank',
    name = 'Live-Helfer der Werkbank',
    version = '0.1.1',
    author = 'Ancaria-Werkstatt',
    description = 'Für Modder: Lädt deinen Mod im laufenden Spiel neu, sobald die Werkbank ihn geändert hat. '
        .. '/ For modders: reloads your mod in the running game as soon as the workbench has changed it.',
    priority = 900,
    settings = {
        {id = 'selbst', type = 'bool', label = 'Mods von allein neu laden / Reload mods by itself', default = true,
         tooltip = 'Aus: Du schaltest den Mod selbst mit F11 aus und wieder an. / Off: you switch the mod off and on yourself with F11.'},
        {id = 'meldung', type = 'bool', label = 'Kurz anzeigen, was neu geladen wurde / Show what was reloaded', default = true},
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto',
         choices = {{value = 'auto', label = 'Wie im Spiel / Same as the game'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
    },
}
