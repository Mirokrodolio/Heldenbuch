return {
    id = 'ancaria-bugfix',
    name = 'Ancaria: Bugfix-Paket',
    version = '0.2.1',
    author = 'Ancaria-Werkstatt',
    recommended = {'sacred-theme'},
    incompatible = {'reborn'},
    description = 'Repariert Fehler des Originalspiels, vor allem Quests, die sich gegenseitig kaputt machen. Deine Spieldateien bleiben, wie sie sind. Die ganze Liste: Klicke auf „Settings“, dann oben auf „More“. / Repairs bugs of the original game, mostly quests that break each other. Your game files stay as they are. For the full list click "Settings", then "More" at the top.',
    settings = {
        {id = 'rucksack', type = 'bool', label = 'Bei vollem Rucksack warnen / Warn when the backpack is full', default = true, section = 'Hilfen / Helpers',
            tooltip = 'Das Spiel verliert Questbelohnungen, wenn der Rucksack voll ist. / The game loses quest rewards when the backpack is full.'},
        {id = 'helfer', type = 'bool', label = 'Hängende Quests lösen / Unstick quests', default = true, section = 'Hilfen / Helpers',
            tooltip = 'Hilft bei der Wasserflasche, beim Raubritter und in der Arena. Nur im Einzelspieler. / Helps with the water bottle, the robber baron and the arena. Single player only.'},
        {id = 'sprache', type = 'choice', label = 'Sprache / Language', default = 'auto', section = 'Sprache / Language',
            choices = {{value = 'auto', label = 'Wie das Spiel / Like the game'}, {value = 'de', label = 'Deutsch'}, {value = 'en', label = 'English'}}},
    },
}
