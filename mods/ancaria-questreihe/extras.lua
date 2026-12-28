local K = require 'kern'
local X = {}
local W, S = gear.world, gear.script
local TEXTE = require 'texte'

X.AMULETT = 6170
X.PAUSE = 180
do
    local r = {}
    for i = 1, 130 do r[i] = 0 end
    local function u16(o, v) r[o + 1], r[o + 2] = v % 256, math.floor(v / 256) % 256 end
    r[5], r[6], r[7], r[8] = 0x3F, 15, 0xCF, 0x80
    u16(8, 9000)
    r[21], r[26] = 1, 1
    u16(50, 8) u16(52, 8) u16(54, 8) u16(56, 8)
    for i, b in ipairs{{847, 10}, {843, 5}, {840, 8}, {844, 1}, {845, 1}, {865, 25}} do u16(74 + (i - 1) * 4, b[1]); u16(106 + (i - 1) * 2, b[2]) end
    for i = 1, 130 do r[i] = string.char(r[i]) end
    X.werte = table.concat(r)
end
function X.definiere()
    local ok, warum = gear.inv.define_type(X.AMULETT, 4806, K.textnummer('GL_AMULETT'), {look = 5109, size = {1, 1}, icon_scale = 1.6, values = X.werte})
    X.warum = warum
    return ok
end

local rettung = -1e9
local function traegt(h)
    for _, e in ipairs(h:equipment() or {}) do if e.item.type == X.AMULETT then return true end end
    return false
end
local function gloeckchen(h)
    local hp, max = h:hp() or 0, h:max_hp() or 1
    if hp <= 0 or hp > max * 0.3 or gear.time() - rettung < X.PAUSE or not traegt(h) then return end
    rettung = gear.time()
    h:set_hp(math.min(max, math.floor(hp + max * 0.4)))
    S.call('gl_laut')
    local de = K.sprache() == 'de'
    gear.toast.show(K.text('GL_AMULETT'), de and 'Bong! Ein Teil deines Lebens ist zurück.' or 'Bong! Some of your health is back.')
    X.geklingelt = (X.geklingelt or 0) + 1
end

local function besitzt(h)
    if traegt(h) then return true end
    for _, wo in ipairs{'backpack', 'chest'} do
        local c = gear.inv.container(wo)
        for _, it in ipairs(c and c:items() or {}) do if it.type == X.AMULETT then return true end end
    end
    return false
end
local function nimm(h, it, text)
    local ok = h:pickup(it)
    if ok and not besitzt(h) then text = K.sprache() == 'de' and 'Dein Rucksack ist voll. Es liegt vor deinen Füßen.' or 'Your backpack is full. It is lying at your feet.' end
    if ok and text then gear.toast.show(K.text('GL_AMULETT'), text) end
    return ok
end
local gesucht, vorher = 6, nil
local function aufheben(h)
    if gesucht >= 6 then return end
    gesucht = gesucht + 1
    local x, y, l = h:position()
    for _, it in ipairs(W.items_near(x, y, 500, {layer = l, limit = 200})) do
        if it.type == X.AMULETT and nimm(h, it, K.sprache() == 'de' and 'Trag es am Hals. Wird dein Leben knapp, heilt es dich.' or 'Wear it. When your health runs low, it heals you.') then gesucht = 6 return end
    end
end

local vermisst = 0
local function behalten(h)
    local merker = S.var('gl_seite')
    if besitzt(h) then
        vermisst = nil
        if merker ~= 7 then S.set_var('gl_seite', 7) end
    elseif not vermisst then
        if merker == 7 then S.set_var('gl_seite', 8) end
    elseif merker == 7 then
        vermisst = vermisst + 1
        if vermisst < 5 then return end
        vermisst = nil
        local x, y, l = h:position()
        local neu, warum = W.spawn(X.AMULETT, x, y, {layer = l})
        if not neu then print('Gloeckchen: ' .. tostring(warum)) return end
        nimm(h, neu, K.sprache() == 'de' and 'Dein Glöckchen ist wieder da.' or 'Your little bell is back.')
    end
end

X.WERTE = {
    [1] = {health = {0.55, 1.5}, damage = {0.25, 1.4}, taken = 1.35},
    [2] = {health = {0.55, 1.5}, damage = {0.3, 1.8}, taken = 1},
}
X.VORSPRUNG = 2
local merk = gear.store.game('boss.json', {})
local boss, stufe
X.ansage = nil

local function sage(name) X.ansage = {name = name, bis = gear.time() + 4} end
local SCHATTEN = 'ancaria.glocke.schatten'
local function schatten_art() gear.npc.define(SCHATTEN, {type = 46, name = K.text('GL_SCHATTEN'), stance = 'hostile', tint = 0xFF9090B8}) end
schatten_art()
local function helfer(b)
    local x, y, l = b:position()
    local T = W.TILE
    schatten_art()
    for i = -1, 1, 2 do
        local s, warum = gear.npc.spawn(SCHATTEN, x + i * 2 * T, y + 2 * T, {layer = l})
        if s then s, warum = gear.npc.hostile(s, {level = math.max(1, (b:level() or 6) - 4), health = 0.4, damage = 0.35, tint = 0xFF9090B8}) end
        if not s then print('Schatten: ' .. tostring(warum)) end
    end
end
function X.boss_da() return boss and boss:exists() and not boss:is_dead() and boss or nil end
local RAUCH = 7301
gear.pfx.emitter{id = RAUCH, texture = 'PARTICLE_GLOW01.TGA', duration = 0.6, rate = 26, life = {0.8, 1.6}, size = {5, 12}, speed = {25, 70}, spread = 60, radius = 26,
    color_start = 0x8070E0, color_end = 0x302050, alpha = 0.6, fade_in = 0.1, fade_out = 0.6}
local leiche, weg_um
local function aufloesen(c)
    if not c:exists() then return end
    local x, y, l = c:position()
    if c:remove() then gear.pfx.emit(RAUCH, x, y, {layer = l, height = 20}) end
end
local function bosskampf(besiegt)
    if leiche and gear.time() >= weg_um then aufloesen(leiche); leiche = nil end
    if besiegt and not boss then
        local b = K.figur('GL_PSST', 3500)
        if b and not leiche then aufloesen(b) end
        return
    end
    if boss and (not boss:exists() or boss:is_dead()) then
        if boss:exists() then leiche, weg_um = boss, gear.time() + 1.5 end
        boss, X.ansage = nil, nil
        merk.data.base = nil; merk:changed()
        for _, n in ipairs(gear.npc.list(SCHATTEN)) do gear.npc.remove(n.creature) end
        return
    end
    if not boss then
        local b = K.figur('GL_PSST', 3500)
        if not b then return end
        local anteil = 1
        local neu = not merk.data.base
        if not neu then anteil = b:hp() / math.max(1, b:max_hp())
        else
            local h = W.hero()
            local soll = math.min(230, (h and h:level() or 1) + X.VORSPRUNG)
            b:set_level(math.max(soll, 6))
            merk.data.base = b:max_hp(); merk.data.wellen = 0; merk.data.kraft = math.max(0, math.min(1, (soll - 6) / 20)); merk:changed()
        end
        local v, k = X.WERTE[S.var('gl_gnade') == 1 and 1 or 2], merk.data.kraft or 0
        local w = {health = v.health[1] + (v.health[2] - v.health[1]) * k, damage = v.damage[1] + (v.damage[2] - v.damage[1]) * k, taken = v.taken, base_hp = not neu and merk.data.base or nil}
        local ok, warum = b:set_modifiers(w)
        if not ok then print('Boss: ' .. tostring(warum)) return end
        if anteil < 1 then b:set_hp(math.max(1, math.floor(b:max_hp() * anteil))) end
        b:set_tint(0xFFB0A0E0)
        boss = b
        return
    end
    local anteil = boss:hp() / math.max(1, boss:max_hp())
    local wellen = merk.data.wellen or 0
    if wellen < 2 and anteil < (wellen == 0 and 0.66 or 0.33) then
        merk.data.wellen = wellen + 1; merk:changed()
        helfer(boss); sage(wellen == 0 and 'GL_I_PSST1' or 'GL_I_PSST2')
    end
end

local fehlt, ERSATZ = {}, {[3] = {ort = 6, ruf = 'gl_3_ersatz'}, [5] = {ort = 8, ruf = 'gl_5_ersatz'}}
local function ersatz(h, s)
    local e = s.laeuft and ERSATZ[s.kapitel]
    if not e or s.ziel ~= e.ort then fehlt.n = 0 return end
    local o, T = K.ORTE[e.ort], W.TILE
    if h:is_dead() or h:distance((o[1] + 0.5) * T, (o[2] + 0.5) * T) > 900 then fehlt.n = 0 return end
    local da
    if s.kapitel == 5 then da = (boss or leiche or K.figur('GL_PSST', 5000)) ~= nil
    else local n = s.woelfe; for i = 1, 5 do if K.figur('GL_WOLF' .. i, 5000) then n = n + 1 end end da = n >= 4 end
    if not K.verloren(fehlt, da) then return end
    print('Gegner fehlte und kommt nach, Kapitel ' .. s.kapitel)
    if s.kapitel == 5 then merk.data.base = nil; merk:changed() end
    S.call(e.ruf)
end

local satt = {}
local function woelfe()
    for i = 1, 5 do
        local c = K.figur('GL_WOLF' .. i, 2500)
        if c and not satt[c.id] and c:set_modifiers{damage = 0.4, taken = 1.5} then satt[c.id] = true end
    end
end

local blass = {}
local function chor()
    for _, n in ipairs{'GL_KANTOR', 'GL_TILDA', 'GL_BODO', 'GL_SERAFINA', 'GL_KUNIBERT'} do
        local c = K.figur(n, 2500)
        if c and blass[n] ~= c.id then c:set_tint(0xFF7898FF); blass[n] = c.id end
    end
end

local GLITZER, glitzer = 7300, 0
gear.pfx.emitter{id = GLITZER, texture = 'PARTICLE_GLOW01.TGA', duration = 4, rate = 9, life = {0.8, 1.5}, size = {4, 9}, speed = {12, 30}, spread = 25, radius = 14,
    color_start = 0xA0FF60, color_end = 0x40A020, alpha = 0.9, fade_in = 0.2, fade_out = 0.5}
local function funkeln(h)
    if gear.time() < glitzer then return end
    glitzer = gear.time() + 3.5
    local o, T = K.ORTE[2], W.TILE
    if h:distance((o[1] + 0.5) * T, (o[2] + 0.5) * T) < 1800 then gear.pfx.emit(GLITZER, (o[1] + 0.5) * T, (o[2] + 0.5) * T, {layer = 0, height = 6}) end
end

function X.neu() leiche, satt = nil, {}; fehlt.n = 0; gesucht, vorher, vermisst = 6, nil, 0; boss, stufe, blass, X.ansage, rettung = nil, nil, {}, nil, -1e9 end
function X.schritt()
    local h = W.hero()
    if not h or not W.can_change() then return end
    gloeckchen(h)
    local s = K.stand()
    if not s then return end
    if vorher == 5 and s.fertig == 6 then gesucht = 0 end
    vorher = s.fertig
    aufheben(h)
    if not s.kapitel then behalten(h) end
    if s.kapitel == 1 and s.ziel == 2 then funkeln(h) end
    ersatz(h, s)
    if s.kapitel == 3 and s.laeuft then woelfe() end
    if s.kapitel == nil or s.kapitel >= 4 then chor() end
    if s.kapitel == 5 and s.laeuft and s.ziel == 8 or boss then bosskampf()
    elseif leiche or not s.kapitel or s.kapitel == 6 or s.kapitel == 5 and s.laeuft then bosskampf(true) end
end

local ui = gear.ui
function X.zeichne()
    local b = X.boss_da()
    local h = b and W.hero()
    if h and b:distance(h) < 1400 then
        local anteil = math.max(0, math.min(1, b:hp() / math.max(1, b:max_hp())))
        local x, y, w, d = 302, 40, 420, 18
        ui.text(K.text('GL_PSST'), x - 60, y - 27, {size = 20, color = 0xFFFFD780, width = w + 120, align = 'center', outline = true, bold = true})
        ui.rect(x - 2, y - 2, w + 4, d + 4, 0xFF1A120C)
        ui.rect(x, y, w, d, 0xC0201010)
        ui.rect(x, y, w * anteil, d, 0xFF6A4CA0)
        ui.rect(x, y, w * anteil, d * 0.45, 0x38FFFFFF)
        ui.frame(x - 2, y - 2, w + 4, d + 4, 0xFFB08A48, 1)
    end
    if X.ansage then
        if gear.time() > X.ansage.bis then X.ansage = nil
        else ui.text(K.text(X.ansage.name), 112, 150, {size = 26, color = 0xFFD8C8FF, width = 800, align = 'center', outline = true, bold = true}) end
    end
end

return X
