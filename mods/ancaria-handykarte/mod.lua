return {
    id = 'ancaria-handykarte',
    name = 'Handykarte / Phone map',
    version = '0.1.0',
    author = 'Ancaria-Werkstatt',
    description = 'Schickt Position, Leben, Region, Portale und laufende Aufträge deines Helden an die Ancaria-Zentrale auf diesem PC. Dort startest du die Live-Karte für dein Handy. Im Spiel ändert der Mod nichts.\nSends your hero\'s position, health, region, portals and running quests to the Ancaria program on this PC. Start the live map for your phone there. The mod changes nothing in the game.',
    pipes = {'ancaria-handykarte'},
    settings = {
        {id = 'auftraege', label = 'Laufende Aufträge mitschicken / Send running quests', type = 'bool', default = true},
    },
}
