namespace Ancaria.Kern.Baukasten
{
    static class PlatzLua
    {
        public const string Aufstellen = """
--@teil kopf
require 'schnellladen'    -- damit der Mod auch nach dem Schnellladen (F8) Bescheid weiß--@de
require 'schnellladen'    -- so that the mod also knows about a quick load (F8)--@en
local new = require 'leben'    -- so leben die Figuren: laufen, reden, handeln, kämpfen--@de
local new = require 'leben'    -- how the figures live: walk, talk, trade, fight--@en
--@wenn gegner

--@teil frisch
--@ende

--@teil aendern
-- facing: 0 schaut nach vorn zum Spieler, 1 bis 7 drehen im Uhrzeigersinn weiter. level 0: so stark wie der Held.--@de
-- facing: 0 looks towards the player, 1 to 7 go on clockwise. level 0: as strong as the hero.--@en
--@wenn weg
-- route: die Punkte ihres Wegs, sie beginnt an ihrem Platz. back: hin und zurück statt im Kreis. run: rennen. pause: Sekunden an jedem Punkt.--@de
-- route: the points of their way, starting from their place. back: back and forth instead of a circle. run: running. pause: seconds at every point.--@en
--@ende
--@wenn gegner
-- hunts: greift schon von Weitem an. returns: Minuten, bis ein besiegter Gegner wieder da ist, ohne Angabe nie.--@de
-- hunts: attacks from far away. returns: minutes until a beaten enemy is back, never without a number.--@en
--@ende
local FIGURES = {
    {{figuren}}
}
--@wenn gegner
local ATTACK_FROM = 900    -- so nah darf der Held kommen, bevor Gegner angreifen (ein Schritt ist etwa 50)--@de
local ATTACK_FROM = 900    -- how close the hero may come before enemies attack (one step is about 50)--@en
--@ende
--@wenn staerke
local STRENGTH = {         -- so oft das Leben und der Schaden, die er sonst hätte--@de
local STRENGTH = {         -- times the health and the damage it would have--@en
    weak = {health = 0.5, damage = 0.5},
    strong = {health = 2, damage = 1.5},
    mighty = {health = 5, damage = 2},
}
--@ende
--@teil arbeit

local figures = new{
    figures = FIGURES,
    prefix = gear.mod.id .. '.',
    farewell = {{tschuess}},
--@wenn gegner
    attack_from = ATTACK_FROM,
    beaten = gear.store.game('besiegt.json', {}),    -- wer besiegt ist, gehört zum Spielstand--@de
    beaten = gear.store.game('besiegt.json', {}),    -- who is beaten belongs to the savegame--@en
--@ende
--@wenn staerke
    strength = STRENGTH,
--@ende
}

-- Wird dieser Mod gerade mit "Figuren aufstellen" umgestellt, zeigt jenes Fenster die Figuren. Unsere machen so lange Platz.--@de
-- While this mod is being changed with "Place figures", that window shows the figures. Ours make room meanwhile.--@en
local hidden, ready = false, false
local function place()
    hidden = false
--@wenn gegner
    if fresh then
        fresh = false
        figures.beaten.data = {}
        figures.beaten:changed()
    end
--@ende
    gear.emit('ancaria.platzieren.frage', {projekt = gear.mod.id})
    if hidden then return end
    print(figures:place() .. ' von ' .. #FIGURES .. ' Figuren stehen')--@de
    print(figures:place() .. ' of ' .. #FIGURES .. ' figures are in place')--@en
end
gear.on('ancaria.platzieren.sitzung', function(session)
    if session.projekt ~= gear.mod.id or session.an == hidden then return end
    hidden = session.an
    if hidden then figures:take_all() elseif ready then place() end
end)

-- place() läuft nach jedem Spielstart und nach jedem Laden genau einmal, danach leben die Figuren.--@de
-- place() runs exactly once after every start and after every load, then the figures live.--@en
gear.on('session.start', function() ready = false end)
gear.on('savegame.changed', function() ready = false end)
gear.on('simulation.tick', function()          -- zehnmal je Sekunde, sobald die Welt wirklich geladen ist--@de
gear.on('simulation.tick', function()          -- ten times a second, once the world is really there--@en
    if not gear.world.hero() or gear.mp.mode() ~= 'single' then return end
    if not ready then
        ready = true
        place()
    elseif not hidden then
        figures:tick()
    end
end)
-- Figuren, Händler und Leute verlieren kein Leben, egal was um sie herum geschieht.--@de
-- Figures, traders and people lose no health, whatever happens around them.--@en
gear.on('damage', function(hit) if figures:safe(hit.victim) then return 0 end end)
gear.on('unload', function() figures:take_all() end)
""";
    }
}
