return {
    id = 'ancaria-arena',
    name = 'Arena von Ancaria',
    version = '0.1.0',
    author = 'Ancaria-Werkstatt',
    recommended = {'sacred-theme'},
    description = 'Kämpfe gegen immer stärkere Wellen, alle fünf Wellen gegen einen Boss, und nimm Beute mit nach Hause. Mit Code für Freunde. Öffnen mit Pos1. Nur im Einzelspieler. / '
        .. 'Fight stronger and stronger waves, a boss every fifth wave, and take loot home. With a code for friends. Open it with Home. Single player only.',
    settings = {
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto',
            choices = {{value = 'auto', label = 'Wie das Spiel / Same as the game'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
        {id = 'anzeige', type = 'bool', label = 'Anzeige beim Kämpfen / Display while fighting', default = true,
            tooltip = 'Welle, übrige Gegner, Punkte und Code links oben. Das Bossleben bleibt immer sichtbar. / Wave, enemies left, points and code at the top left. The boss health always stays visible.'},
        {id = 'nebel', type = 'bool', label = 'Nebel anzeigen / Show fog', default = true,
            tooltip = 'Aus: Die Sonderregel Nebel verdunkelt den Bildschirm nicht. / Off: the special rule Fog does not darken the screen.'},
    },
    keys = {
        {id = 'fenster', label = 'Arena öffnen und schließen / Open and close the arena', default = 'home'},
    },
}
