local X = {}
local T = {
    de = {
        titel = 'Bugfix-Paket',
        menue = 'Zeigt, welche Fehler des Spiels repariert sind.',
        aktiv = 'Alles eingebaut. Deine Spieldateien sind unverändert.',
        warten = 'Die Reparaturen greifen, sobald du einen Spielstand lädst.',
        neustart = 'Noch nicht aktiv. Beende das Spiel und starte es neu.',
        fremd = 'Der Mod „%s“ bringt eigene Quest-Dateien mit. Solange er an ist, wirken die Quest-Reparaturen nicht.',
        vermischt = 'Achtung: Ein anderer Mod ändert auch die Quest-Dateien. Seine neuen Quests können fehlen, solange das Bugfix-Paket an ist. Schalte eines von beiden aus.',
        unpassend = 'Deine Fassung des Spiels sieht anders aus als erwartet. Die Quest-Reparaturen sind deshalb nicht eingebaut. Deine Spieldateien sind unverändert.',
        mehrspieler = 'Im Mehrspieler müssen alle Mitspieler das Paket haben.',
        voll_titel = 'Dein Rucksack ist voll',
        voll_text = 'Questbelohnungen gehen verloren, wenn kein Platz ist. Mach erst Platz, dann hol die Belohnung ab.',
        flasche_titel = 'Wasserflasche gefunden',
        flasche_text = 'Das Spiel hatte sie nicht hingelegt. Sprich mit dem Soldaten.',
        baron_titel = 'Der Raubritter kämpft wieder',
        baron_text = 'Er war durch die Hauptquest friedlich geworden.',
        arena_titel = 'Panem et Circensis geht wieder',
        arena_text = 'Sprich mit Vladimir vor der Arena.',
        teil_quests = 'Quests',
        teil_rest = 'Gegenstände und Texte',
        teil_hilfe = 'Hilfen während des Spiels',
        liste = {
            {'Das Rätsel in der Wüste', 'Der Schlüssel aus der richtigen Vase blockierte danach alle Questgegenstände. Deshalb hingen später „Der verschollene Schmied“, „Windgeflüster“ und „Das Werk“, und beim „Kompendium der Weisheit“ fehlte die Rune.'},
            {'Schon hängende Spielstände', 'Diese vier Quests gehen auch dann weiter, wenn der Schlüssel dein Spiel schon blockiert hat.'},
            {'Falsche Vase', 'Eine falsche Vase beendet das Rätsel nicht mehr. Die Monster kommen weiterhin. Ist das Rätsel in deinem Spielstand schon verloren, bleibt es verloren.'},
            {'Whiskylieferant', 'Der Wirt nimmt die Lieferung für 8.000 Gold an, auch wenn du noch ein Fass aus „Pures Wasser“ trägst.'},
            {'Panem et Circensis', 'Der Kampf beginnt erst, wenn du die Quest angenommen hast. Vorher war sie für immer verloren.'},
            {'Zwei Quests, ein Gegner', '„Ork-Ringe sammeln“ und „Gestohlene Eisenbarren“, „Bücher des Glaubens“ und „Zeremonienstab“, „Gegengift“ und „Das besondere Aroma“, „Hilfe für den Bruder“ und „Neue Tränke“: Du kannst jetzt beide zugleich annehmen. Weiterhin nicht zugleich: „Die Erlösung des Verdammten“ und „Die Seuche“.'},
            {'Belohnung auf Niob', 'Das Rätsel in der Wüste gibt auf Niob wieder eine Belohnung, die zu deiner Stufe passt.'},
        },
        rest = {
            {'Verfluchtes Gold auf Platin', 'Es gab dort nichts. Jetzt sind es 20.000 Gold.'},
            {'Vergessene Fundstücke', 'Das Schwert „Soldatenstahl der Magie“ und drei Rüstungen des Gladiators konnten nie fallen, darunter „Kluges Reptilleder“. Jetzt kannst du sie finden, sie bleiben aber selten.'},
            {'Ein Helm mit falschem Bild', 'Er trug die Farben einer Rüstung.'},
            {'Leere Zeilen im Questbuch', 'Fehlende Texte sind ersetzt.'},
        },
        hilfe = {
            {'Wasserflasche des Soldaten', 'Liegt sie nicht da, bekommst du sie nach kurzer Zeit trotzdem.'},
            {'Der Raubritter', 'Wird er durch die Hauptquest friedlich, greift er wieder an.'},
            {'Voller Rucksack', 'Du bekommst eine Warnung, bevor Belohnungen verloren gehen.'},
        },
    },
    en = {
        titel = 'Bugfix package',
        menue = 'Shows which bugs of the game are repaired.',
        aktiv = 'Everything is in place. Your game files are unchanged.',
        warten = 'The repairs start as soon as you load a savegame.',
        neustart = 'Not active yet. Quit the game and start it again.',
        fremd = 'The mod "%s" brings its own quest files. While it is on, the quest repairs have no effect.',
        vermischt = 'Careful: another mod changes the quest files too. Its new quests may be missing while the bugfix package is on. Switch one of the two off.',
        unpassend = 'Your version of the game looks different from what was expected. The quest repairs are therefore not in place. Your game files are unchanged.',
        mehrspieler = 'In multiplayer every player needs the package.',
        voll_titel = 'Your backpack is full',
        voll_text = 'Quest rewards are lost when there is no room. Make room first, then collect the reward.',
        flasche_titel = 'Water bottle found',
        flasche_text = 'The game had not placed it. Talk to the soldier.',
        baron_titel = 'The robber baron fights again',
        baron_text = 'The main quest had made him peaceful.',
        arena_titel = 'Panem et Circensis works again',
        arena_text = 'Talk to Vladimir in front of the arena.',
        teil_quests = 'Quests',
        teil_rest = 'Items and texts',
        teil_hilfe = 'Help while you play',
        liste = {
            {'The Riddle in the Desert', 'The key from the right vase blocked every later quest item. That is why Where is the Blacksmith?, Whispers in the Wind and The Painting got stuck later, and the Compendium of Wisdom gave no rune.'},
            {'Savegames that are already stuck', 'These four quests go on even if the key has already blocked your game.'},
            {'Wrong vase', 'A wrong vase no longer ends the riddle. The monsters still come. If the riddle is already lost in your savegame, it stays lost.'},
            {'Whisky Supplier', 'The innkeeper takes the delivery for 8,000 gold even if you still carry a barrel from Pure Water.'},
            {'Panem et Circensis', 'The fight only starts once you have accepted the quest. Before, the quest was lost for good.'},
            {'Two quests, one enemy', 'Orc rings and iron bars, books of faith and ritual staff, antidote and special flavor, a brother in need and new potions: you can now take both at once. One pair is left: the redemption of the damned and the plague.'},
            {'Reward on Niobium', 'The Riddle in the Desert gives a reward that fits your level on Niobium again.'},
        },
        rest = {
            {'Cursed gold on Platinum', 'It gave nothing there. Now it is 20,000 gold.'},
            {'Forgotten finds', 'One sword and three gladiator armours could never drop. Now you can find them, but they stay rare.'},
            {'A helmet with the wrong picture', 'It wore the colours of a body armour.'},
            {'Empty lines in the quest book', 'Missing texts are replaced.'},
        },
        hilfe = {
            {'The soldier\'s water bottle', 'If it is not there, you get it anyway after a short time.'},
            {'The Robber Baron', 'If the main quest makes him peaceful, he attacks again.'},
            {'Full backpack', 'You get a warning before rewards are lost.'},
        },
    },
}
X.alle = T
function X.deutsch()
    local w = gear.settings.get('sprache')
    if w ~= 'auto' then return w == 'de' end
    if X.auto == nil then
        local t = gear.data.object_types
        local id = t:find('ORC_WARRIOR.GRN')
        X.auto = id ~= nil and t:display_name(id) == 'Orkkrieger'
    end
    return X.auto
end
function X.L() return X.deutsch() and T.de or T.en end
return X
