require 'schnellladen'
local X, G, B = require 'texte', require 'kampf', require 'beute'
local F, A = require 'fenster', require 'anzeige'
local guard = gear.guard

local function eintrag()
    gear.emit('ancaria.eintrag', {id = 'arena', reihenfolge = 10, ereignis = 'ancaria.arena.oeffnen',
        de = {titel = 'Arena', text = 'Kämpfe gegen immer stärkere Wellen und Bosse und nimm Beute mit.'},
        en = {titel = 'Arena', text = 'Fight stronger and stronger waves and bosses and take loot home.'}})
end
gear.on('load', guard('arena.laden', eintrag))
gear.on('ancaria.suche', guard('arena.suche', eintrag))
gear.on('ancaria.arena.oeffnen', guard('arena.oeffnen', function() if not F.offen then F.oeffnen() end end))
gear.keys.on('fenster', guard('arena.taste', F.umschalten))

local pruefen, streng
gear.on('session.start', guard('arena.start', function() if not pruefen then pruefen, streng = gear.time() + 1.2, true end end))
gear.on('savegame.changed', guard('arena.stand', function() G.lauf, G.ergebnis, G.tote = nil, nil, {}; F.schliessen(); pruefen, streng = gear.time() + 1.2, false end))
gear.on('session.stop', guard('arena.stop', function() G.lauf, G.ergebnis, G.tote = nil, nil, {}; F.schliessen() end))
gear.on('frame', guard('arena.frame', function()
    if not pruefen or gear.time() < pruefen then return end
    if not gear.world.hero() or not gear.world.can_change() then return end
    pruefen = nil
    if G.lauf or not B.d().aktiv then return end
    if streng and not G.am_kampfplatz() then return G.vergiss() end
    local ok, _, rest = G.heimkehr()
    if ok then local L = X.L(); gear.toast.show(L.m_titel, L.m_geladen, rest > 0 and L.m_rest or nil) end
end))

gear.on('unload', guard('arena.aus', function() if G.lauf then G.beende('still') end; F.schliessen() end))
gear.on('settings.changed', guard('arena.einstellung', function(id) if id == 'sprache' then F.neu_laden() end end))

gear.on('draw', guard('arena.zeichnen', function(z)
    if type(z) ~= 'table' or z.mode ~= 'game' then return end
    if not z.escape_menu then A.zeichne(F.offen, F.oeffnen) end
    if z.exclusive or z.escape_menu then return end
    F.zeichne()
end))

gear.on('ancaria.arena.zustand', guard('arena.zustand', function(t) if type(t) == 'table' then t.G, t.F, t.B, t.K, t.T, t.X = G, F, B, require 'kern', require 'themen', X; t.S = require 'setzen' end end))
