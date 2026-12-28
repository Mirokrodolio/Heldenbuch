local K, X, D, F, A = require('kern'), require('texte'), require('kampf'), require('fenster'), require('anzeige')
local guard = gear.guard

X.neu()
D.bei_ende = F.ergebnis

local function eintrag()
    gear.emit('ancaria.eintrag', {id = 'schatten', reihenfolge = 70, ereignis = 'ancaria.schatten.oeffnen', de = X.de.menue, en = X.en.menue})
end
gear.on('load', guard('load', eintrag))
gear.on('ancaria.suche', guard('suche', eintrag))
gear.on('ancaria.schatten.oeffnen', guard('oeffnen', function() F.oeffnen() end))
gear.keys.on('fenster', guard('taste', function()
    if F.offen then if not F.tippt then F.schliessen() end elseif gear.input.context() then F.oeffnen() end
end))
gear.on('ancaria.schatten.text', guard('text', function(a) if type(a) == 'table' then a.text = F.schatten_text() end end))
gear.on('ancaria.schatten.stand', guard('stand', function(a)
    if type(a) ~= 'table' then return end
    local d = D.laeuft()
    a.laeuft, a.fenster = d ~= nil, F.offen
    if d then a.phase, a.id, a.x, a.y, a.ebene, a.abstand, a.treffer, a.getroffen, a.spruenge = d.phase, d.c and d.c.id, d.x, d.y, d.ebene, d.abstand, d.treffer, d.getroffen, d.spruenge end
end))
gear.on('ancaria.schatten.testablage', guard('ablage', function(z) if type(z) == 'table' and z.set and z.get then F.zwischen, z.kern = z, K end end))

gear.on('damage', guard('schaden', D.schaden))
gear.on('creature.ability', guard('zauber', D.zauber))
gear.on('simulation.tick', guard('takt', function(dt) D.takt(tonumber(dt) or 0.1) end))

gear.on('savegame.changed', guard('stand', function() D.vergessen(); F.neuer_stand() end))
gear.on('session.stop', guard('stop', function() D.vergessen(); F.neuer_stand() end))
gear.on('unload', guard('unload', function() D.abbrechen(true) end))
gear.on('settings.changed', guard('einstellung', function(id) if id == 'sprache' then F.neue_sprache() else F.auffrischen() end end))

gear.on('draw', guard('draw', function(z)
    if type(z) ~= 'table' or z.mode ~= 'game' or z.exclusive or z.escape_menu then return end
    if not F.offen then A.zeichnen() end
    F.zeichnen()
end))
