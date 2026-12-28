local H = require('held')
local X = require('texte')
local W = gear.world
local D = {}
local d = nil

local ZAUBERER = 271
local ZAUBER = {5, 34, 33, 26, 5, 34}
local NAME = 'ancaria.schatten.name'
gear.text.key(NAME, X.L.titel)
local WECKEN = 620

D.SCHWERE = {
    leicht = {leben = 2, treffer = {0.010, 0.030}, takt = 0.008, strom = 0.011, stand = {0.050, 0.120}, stand_takt = 0.030, stand_strom = 0.070},
    normal = {leben = 3, treffer = {0.015, 0.045}, takt = 0.014, strom = 0.019, stand = {0.035, 0.090}, stand_takt = 0.020, stand_strom = 0.050},
    schwer = {leben = 5, treffer = {0.025, 0.075}, takt = 0.024, strom = 0.033, stand = {0.022, 0.060}, stand_takt = 0.013, stand_strom = 0.034},
}

local uhr = gear.clock.game
local function zahl(a, x, b) return math.max(a, math.min(b, x)) end

local spur = {}
local function spur_merken(h)
    local x, y, e = h:position()
    if not x then return end
    local l = spur[#spur]
    if l and l.e == e and math.abs(l.x - x) + math.abs(l.y - y) < 60 then return end
    spur[#spur + 1] = {x = x, y = y, e = e}
    if #spur > 60 then table.remove(spur, 1) end
end
local function von_spur(hx, hy, e, von, bis)
    for i = #spur, 1, -1 do
        local p = spur[i]
        local w = math.sqrt((p.x - hx) ^ 2 + (p.y - hy) ^ 2)
        if p.e == e and w >= von and w <= bis then return p.x, p.y end
    end
end
local FAECHER = {0, 40, -40, 80, -80, 120, -120, 180}
local function davor(hx, hy, von, bis, versuch)
    local w = math.rad(45 + FAECHER[((versuch or 1) - 1) % #FAECHER + 1] + math.random(-12, 12))
    local r = von + (bis - von) * math.random()
    return math.floor(hx + math.cos(w) * r), math.floor(hy + math.sin(w) * r)
end
function D.zuschauer(x, y, e)
    local n = 0
    for _, c in ipairs(W.creatures_near(x, y, 900, {layer = e, limit = 60})) do
        local f = c:allegiance()
        if (f == 3 or f == 4 or f == 7) and not c:is_dead() then n = n + 1 end
    end
    return n
end
local function platz(h, von, bis, weit, versuch)
    local hx, hy, e = h:position()
    if not weit then
        local x, y = von_spur(hx, hy, e, von, bis)
        if not x then x, y = davor(hx, hy, von, bis, versuch) end
        return x, y, e
    end
    local gut = {}
    for _, c in ipairs(W.creatures_near(hx, hy, bis, {layer = e, limit = 200})) do
        local w = c:distance(h)
        if w and w >= von and not c:is_dead() and not c:is_hero() then gut[#gut + 1] = c end
    end
    local bx, by, wenigste
    for _ = 1, math.min(10, #gut) do
        local x, y = gut[math.random(#gut)]:position()
        local n = x and D.zuschauer(x, y, e) or 99
        if x and (not wenigste or n < wenigste) then bx, by, wenigste = x, y, n end
    end
    if bx then local nx, ny = W.around(bx, by, 40, 80); return nx, ny, e end
    local x, y = W.around(hx, hy, von, math.min(bis, von * 1.3))
    return x, y, e
end

local function entfernen(c)
    if not c or not c:exists() then return end
    local x, y, e = c:position()
    pcall(c.set_allegiance, c, {faction = 0, aggressive = false})
    if x then
        for _, weg in ipairs({{9000, 9000}, {-9000, -9000}, {9000, -9000}, {-9000, 9000}, {4000, 4000}, {-4000, -4000}}) do
            if c:teleport(x + weg[1], y + weg[2], e) then break end
        end
    end
    c:remove()
end

local FACH = 31
local function wegwerfen(id)
    local fach, b, h = gear.inv.container(FACH), gear.inv.size(id)
    local spalte, reihe
    if fach and b then spalte, reihe = fach:free_spot(b, h) end
    if spalte and fach:put(id, spalte, reihe) then gear.inv.remove(fach, id) end
end

local function geschaerft(it, angriff)
    local b = gear.inv.export(it.id)
    if not b or #b < 136 then return end
    local p = 6 + (b:byte(5) + b:byte(6) * 256) * 130 + 44
    if #b < p + 2 then return end
    local id = gear.inv.create(b:sub(1, p) .. string.char(angriff % 256, math.floor(angriff / 256)) .. b:sub(p + 3))
    if id then wegwerfen(it.id) end
    return id
end

local function ausruesten(c, daten, x, y, e)
    local angriff = math.min(30000, 200 + 100 * d.stufe)
    for platz, typ in pairs((H.ausruestung(daten))) do
        local it = W.spawn(typ, x, y, {layer = e})
        if it then
            local id = daten.stil ~= H.ZAUBER and H.gattung(typ) and geschaerft(it, angriff) or it.id
            if not c:carry(platz, id) then wegwerfen(id) end
        end
    end
end

local function feind_werden(c, h)
    local hx, hy, e = h:position()
    local andere = {}
    for _, o in ipairs(W.creatures_near(hx, hy, 1200, {layer = e, limit = 40})) do if o.id ~= c.id and not o:is_hero() then andere[#andere + 1] = o end end
    local beste, wenigste
    for _, f in ipairs({2, 14, 8, 12, 5, 9, 10, 11, 15}) do
        c:set_allegiance{faction = f, aggressive = true}
        if c:is_enemy(h) then
            local n = 0
            for _, o in ipairs(andere) do if c:is_enemy(o) then n = n + 1 end end
            if not wenigste or n < wenigste then beste, wenigste = f, n end
            if n == 0 then break end
        end
    end
    if beste then c:set_allegiance{faction = beste, aggressive = true} end
    return beste ~= nil
end

function D.laeuft() return d end
function D.moeglich()
    if gear.mp.mode() ~= 'single' then return nil, 'netz' end
    local h = W.hero()
    if not h or not h:exists() or h:is_dead() or not W.can_change() then return nil, 'held' end
    if d then return nil, 'laeuft' end
    return h
end

local function erscheinen(x, y, e)
    local daten = d.daten
    local c = W.spawn(daten.stil == H.ZAUBER and ZAUBERER or daten.klasse, x, y, {layer = e, temporary = true, label = 'ancaria-schatten'})
    if not c then return false end
    c:set_level(d.stufe)
    c:set_allegiance{faction = 0, aggressive = false}
    if daten.stil == H.ZAUBER then c:set_model(daten.klasse) end
    ausruesten(c, daten, x, y, e)
    local text = gear.text.key(NAME, X.L.schatten_von:format(daten.name))
    if text then c:set_name_text(text) end
    local leben = math.floor(math.max(40, c:max_hp() or 100) * d.s.leben * (1 + d.vorsprung))
    if not c:set_modifiers{max_hp = zahl(120, leben, 2000000000)} then entfernen(c); return false end
    c:set_tint((H.FARBEN[daten.farbe] or H.FARBEN[1]).ton)
    d.c, d.max, d.x, d.y, d.ebene = c, c:max_hp(), x, y, e
    return true
end

function D.fordern(daten, wahl)
    local h, grund = D.moeglich()
    if not h then return nil, grund end
    local s = D.SCHWERE[wahl.schwere] or D.SCHWERE.normal
    local stufe = math.max(1, math.min(250, h:level() or 1))
    local vorsprung = zahl(-10, daten.stufe - stufe, 10) * 0.02
    d = {daten = daten, wahl = wahl, s = s, stufe = stufe, vorsprung = vorsprung, strom = s.strom * (1 + vorsprung), wucht = (1 + vorsprung) * (daten.stil == H.ZAUBER and 0.55 or 1),
        phase = 'warte', topf = s.strom * 3, stand_topf = s.stand_strom * 2, naechster_befehl = 0, spruenge = 0, treffer = 0, getroffen = 0}
    if wahl.ort == 'suche' then
        d.x, d.y, d.ebene = platz(h, 1700, 3600, true)
        d.abstand = h:distance(d.x, d.y)
        return true
    end
    for versuch = 1, 6 do
        if erscheinen(platz(h, 260 + 20 * versuch, 400, false, versuch)) then D.wecken(h); return true end
    end
    d = nil
    return nil, 'platz'
end

function D.wecken(h)
    if not d or not d.c or d.phase ~= 'warte' then return end
    d.phase, d.start, d.letzter, d.stand_letzter, d.treffer_zeit = 'kampf', uhr(), uhr(), uhr(), uhr()
    d.nah_bei, d.nah_seit = d.c:distance(h) or 0, uhr()
    feind_werden(d.c, h)
    d.c:order_attack(h)
end

local function springen(h, von, bis)
    local x, y, e = h:position()
    local zx, zy = von_spur(x, y, e, von, bis)
    if not zx then zx, zy = davor(x, y, von, bis, d.spruenge + 1) end
    if d.c:teleport(zx, zy, e) then d.ebene = e end
    d.nah_bei, d.nah_seit = d.c:distance(h) or 0, uhr()
    d.spruenge = d.spruenge + 1
end

local function seite_wechseln(h)
    local x, y, e = h:position()
    local cx, cy = d.c:position()
    if not cx then return end
    local dx, dy = cx - x, cy - y
    local w = math.sqrt(dx * dx + dy * dy)
    if w < 1 then return springen(h, 200, 320) end
    local f = zahl(200, w, 320) / w
    if not d.c:teleport(math.floor(x - dy * f), math.floor(y + dx * f), e) then return springen(h, 200, 320) end
    d.ebene = e
    d.nah_bei, d.nah_seit, d.spruenge = d.c:distance(h) or 0, uhr(), d.spruenge + 1
    d.c:order_attack(h); d.naechster_befehl = uhr() + 6
end

function D.herrufen()
    local h = W.hero()
    if not d or d.phase ~= 'warte' or not h or h:is_dead() then return false end
    if d.c and d.c:exists() then springen(h, 260, 380); D.wecken(h); return true end
    for versuch = 1, 6 do
        if erscheinen(platz(h, 260 + 20 * versuch, 400, false, versuch)) then D.wecken(h); return true end
    end
    return false
end

local leiche = nil
local function zerfallen()
    if leiche then local c = leiche.c; leiche = nil; entfernen(c) end
end

local function ende(ergebnis)
    local e = d
    d = nil
    if e.start then e.sekunden = uhr() - e.start end
    if ergebnis == 'sieg' then zerfallen(); leiche = {c = e.c, ab = uhr() + 5} elseif e.c then entfernen(e.c) end
    if D.bei_ende then D.bei_ende(ergebnis, e) end
end
function D.abbrechen(still)
    if still and leiche then local c = leiche.c; leiche = nil; entfernen(c) end
    if not d then return end
    if still then local c = d.c; d = nil; entfernen(c) else ende('abbruch') end
end
local nachsehen = 0
function D.vergessen() d, leiche = nil, nil; spur = {}; nachsehen = 12 end
local function uebrige_entfernen(h)
    local x, y, e = h:position()
    for _, c in ipairs(W.creatures_near(x, y, 9000, {layer = e, limit = 2000})) do
        if not c:is_hero() and c:name_key() == NAME then gear.log('Schattenhelden: uebrigen Schatten entfernt, ' .. c.id); entfernen(c) end
    end
end

local function auf_seite_des_helden(id)
    if id == 0 or id >= 1 and id <= 16 then return true end
    local h, a = W.hero(), W.object(id)
    return h ~= nil and a ~= nil and a:allegiance() == h:allegiance()
end

function D.schaden(t)
    if not d or not d.c then return end
    local id = d.c.id
    if t.victim == id then
        if t.attacker == id then return 0 end
        if d.phase ~= 'kampf' or not auf_seite_des_helden(t.attacker) then return 0 end
        if t.damage <= 0 then return end
        local wert = zahl(d.s.stand[1], t.damage / d.max, d.s.stand[2])
        wert = math.max(wert, math.min(d.s.stand_takt * (uhr() - d.stand_letzter), d.s.stand[2]))
        wert = math.min(wert, math.max(0, d.stand_topf))
        d.stand_topf = d.stand_topf - wert
        d.getroffen, d.stand_letzter = d.getroffen + 1, uhr()
        return math.max(1, math.floor(wert * d.max))
    elseif t.attacker == id then
        local h = W.hero()
        if d.phase ~= 'kampf' then return 0 end
        if h and t.victim == h.id then
            if d.verloren or t.damage <= 0 then return 0 end
            local max, hp = h:max_hp() or 1, h:hp() or 1
            local wert = zahl(d.s.treffer[1], t.damage / max, d.s.treffer[2])
            wert = math.max(wert, math.min(d.s.takt * (uhr() - d.letzter), d.s.treffer[2] * 1.8)) * d.wucht * (0.9 + 0.2 * math.random())
            wert = math.min(wert, math.max(0, d.topf))
            d.topf = d.topf - wert
            d.treffer, d.letzter, d.treffer_zeit = d.treffer + 1, uhr(), uhr()
            local schaden = math.max(1, math.floor(wert * max))
            local rest = math.max(1, math.floor(max * 0.03))
            if hp - schaden <= rest then d.verloren = true; return math.max(0, hp - rest) end
            return schaden
        end
        local o = W.object(t.victim)
        if o and auf_seite_des_helden(t.victim) then
            local max, hp = o:max_hp() or 1, o:hp() or 1
            local schaden = math.min(t.damage, math.floor(max * 0.05))
            return hp - schaden > max * 0.1 and schaden or 0
        end
        return 0
    end
end

function D.zauber(typ)
    if typ == ZAUBERER and d and d.daten.stil == H.ZAUBER then return ZAUBER[math.random(#ZAUBER)] end
end

function D.takt(dt)
    local h = W.hero()
    if not h or not h:exists() then return end
    if leiche and uhr() >= leiche.ab then zerfallen() end
    if not h:is_dead() then spur_merken(h) end
    if nachsehen > 0 then
        local vor = nachsehen
        nachsehen = nachsehen - dt
        if not d and not leiche and math.floor(vor) ~= math.floor(nachsehen) then uebrige_entfernen(h) end
    end
    if not d then return end
    if h:is_dead() then return ende('abbruch') end
    local jetzt = uhr()
    local hx, hy, e = h:position()
    if d.phase == 'warte' then
        if d.c and not d.c:exists() then d.c = nil end
        if d.c then local x, y = d.c:position(); if x then d.x, d.y = x, y end end
        local weit = math.sqrt((d.x - hx) ^ 2 + (d.y - hy) ^ 2)
        d.abstand = weit
        if not d.c then
            if weit > 1100 or jetzt < (d.versuch or 0) then return end
            d.versuch = jetzt + 1
            local x, y = d.x, d.y
            if d.versuche then x, y = W.around(x, y, 60, 200) end
            d.versuche = true
            if not erscheinen(x, y, d.ebene) then return end
        end
        if weit <= WECKEN then
            if e ~= d.ebene then springen(h, 200, 330) end
            D.wecken(h)
        end
        return
    end
    local c = d.c
    if not c:exists() then return ende('weg') end
    if c:is_dead() then return ende('sieg') end
    if d.verloren then
        h:set_hp(math.max(h:hp() or 1, math.floor((h:max_hp() or 1) * 0.35)))
        return ende('niederlage')
    end
    local weit = c:distance(h) or 0
    d.abstand = weit
    d.topf = math.min(d.strom * 3, d.topf + d.strom * dt)
    d.stand_topf = math.min(d.s.stand_strom * 2, d.stand_topf + d.s.stand_strom * dt)
    if e ~= d.ebene or weit > 7000 then
        d.fort = (d.fort or 0) + dt
        if d.fort > 25 then return ende('weg') end
        if d.fort > 3 and e ~= d.ebene and von_spur(hx, hy, e, 90, 330) then springen(h, 90, 330) end
        return
    end
    d.fort = nil
    local nahkampf = d.daten.stil == H.NAH
    if weit < d.nah_bei - 30 or nahkampf and weit < 190 or not nahkampf and weit < 620 then d.nah_bei, d.nah_seit = weit, jetzt end
    if weit > d.nah_bei then d.nah_bei = weit end
    if jetzt - d.nah_seit > (weit > 900 and 2.5 or 4) then
        if nahkampf then springen(h, 90, 170) else springen(h, 240, 420) end
    end
    if jetzt - d.treffer_zeit > (nahkampf and 14 or 4.5) then
        d.treffer_zeit = jetzt
        if nahkampf then springen(h, 90, 170) else seite_wechseln(h) end
    end
    if jetzt >= d.naechster_befehl then d.naechster_befehl = jetzt + (nahkampf and (weit > 170 and 1.4 or 4.5) or 6); c:order_attack(h) end
end

return D
