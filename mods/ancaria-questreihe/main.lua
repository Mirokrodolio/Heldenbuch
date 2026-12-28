require 'schnellladen'
local K, X, F = require 'kern', require 'extras', require 'fenster'
local guard = gear.guard

local function eintrag()
    local W = require 'worte'
    gear.emit('ancaria.eintrag', {id = 'glocke', reihenfolge = 20, ereignis = 'ancaria.glocke.oeffnen',
        de = {titel = W.de.titel, text = W.de.menue}, en = {titel = W.en.titel, text = W.en.menue}})
end
gear.on('load', guard('glocke.laden', eintrag))
gear.on('ancaria.suche', guard('glocke.suche', eintrag))
gear.on('ancaria.glocke.oeffnen', guard('glocke.oeffnen', F.oeffnen))
gear.keys.on('fenster', guard('glocke.taste', F.umschalten))

local seit, amulett, gewarnt
local function neu() seit = nil; X.neu() end
gear.on('session.start', guard('glocke.start', function() neu(); amulett = X.definiere() end))
gear.on('session.stop', guard('glocke.stop', function() neu(); F.schliessen() end))
gear.on('savegame.changed', guard('glocke.stand', function() neu(); F.schliessen() end))

local schritt = guard('glocke.schritt', function()
    amulett = amulett or X.definiere()
    if not gear.world.hero() then seit = nil return end
    seit = seit or gear.time()
    if gear.time() - seit < 1.5 then return end
    K.frage_spiel()
    local wer = K.verdraengt()
    if wer then
        if not gewarnt and K.sprache() then gewarnt = true; gear.toast.show(F.worte().titel, F.worte().verdraengt:format(wer)) end
        return
    end
    if not K.texte() or not K.einrichten() then return end
    X.schritt()
end)
gear.task(function() while true do schritt(); gear.wait(0.5) end end)

gear.on('draw', guard('glocke.zeichnen', function(z)
    F.gesperrt = type(z) == 'table' and z.escape_menu
    F.tasten()
    if type(z) ~= 'table' or z.mode ~= 'game' or z.escape_menu then return end
    X.zeichne()
    if not z.exclusive then F.zeichne() end
end))
gear.on('unload', guard('glocke.aus', function() F.schliessen(); F.tasten(true) end))
gear.on('settings.changed', guard('glocke.einstellung', function(id) if id == 'sprache' and seit then K.texte() end end))
gear.on('ancaria.glocke.zustand', guard('glocke.zustand', function(t)
    if type(t) ~= 'table' then return end
    t.K, t.X, t.F = K, X, F
    for k, v in pairs(t.setze or {}) do gear.settings.set(k, v) end
end))
