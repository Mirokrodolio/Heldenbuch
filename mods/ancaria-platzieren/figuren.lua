local W, G = gear.world, gear
local K = require('katalog')
local F = {liste = {}, HOECHSTENS = 60, PUNKTE = 12, NICHTS = {}}
local DATEI, SCHLUESSEL = 'platziert.json', 'platzieren:'
local ARTEN = {figur = true, gegner = true, haendler = true, schmied = true, kampfkunst = true}
local STAERKEN = {schwach = 'weak', stark = 'strong', riese = 'mighty'}
local FELDER = {'name', 'spruch', 'stufe', 'staerke', 'jagt', 'wieder', 'weg', 'rueck', 'rennen', 'pause'}
F.RICHTUNG = {[0] = {1, 1}, {0, 1}, {-1, 1}, {-1, 0}, {-1, -1}, {0, -1}, {1, -1}, {1, 0}}
F.sitzung = nil
local schritte = {}

function F.solo() return G.mp.mode() == 'single' and W.hero() ~= nil end

function F.blick(c, richtung)
    local r, x, y = F.RICHTUNG[richtung] or F.RICHTUNG[0], c:position()
    if x then c:order_move(x + r[1] * 20, y + r[2] * 20); c:order_stop() end
end

local function friedlich(c)
    local held, x, y, layer = W.hero(), c:position()
    local feinde = {}
    for _, o in ipairs(W.creatures_near(x, y, 900, {layer = layer, limit = 40})) do
        if o ~= c and not F.von(o) and held and held:is_enemy(o) then feinde[#feinde + 1] = o end
    end
    for _, f in ipairs({3, 4, 7, 0}) do
        c:set_allegiance{faction = f, aggressive = false}
        local gut = not held or not (c:is_enemy(held) or held:is_enemy(c))
        for _, o in ipairs(feinde) do if gut and (c:is_enemy(o) or o:is_enemy(c)) then gut = false end end
        if gut then return end
    end
    c:set_allegiance{faction = 3, aggressive = false}
end

function F.vorschau(kreatur, x, y, ebene, richtung, name, kennung)
    local c, grund = W.spawn(kreatur, x, y, {layer = ebene, temporary = true})
    if not c then return nil, grund end
    if not c:is_creature() then c:remove() return nil, 'keine Kreatur' end
    if not c:is_temporary() then c:set_temporary(true) end
    friedlich(c)
    c:set_flags('behavior', W.FLAGS.behavior.STANDS_800)
    local text = G.text.key(SCHLUESSEL .. (kennung or 'hand'), name or K.name(kreatur))
    if text then c:set_name_text(text) end
    F.blick(c, richtung)
    return c
end

local ECKE, BREITE, nr = 6340, 52, 1300
function F.fort(c)
    if not c or not c:exists() then return end
    for _ = 1, 4 do
        nr = (nr + 1) % (BREITE * BREITE)
        if c:teleport((ECKE + nr % BREITE + 0.5) * W.TILE, (ECKE + math.floor(nr / BREITE) + 0.5) * W.TILE, 0) then break end
    end
    c:remove()
end

local function lebt(c, kennung) return c and c:exists() and c:name_key() == SCHLUESSEL .. kennung end
function F.von(c)
    for _, e in ipairs(F.liste) do if e.c and c and e.c.id == c.id and lebt(e.c, e.id) then return e end end
end
function F.stelle(e)
    if lebt(e.c, e.id) then return e.c end
    local grund
    e.c, grund = F.vorschau(e.kreatur, e.x, e.y, e.ebene, e.richtung, e.name, e.id)
    if not e.c then print('Figur ' .. e.kreatur .. ' ging nicht: ' .. tostring(grund)) end
    return e.c
end
function F.steht() for _, e in ipairs(F.liste) do if lebt(e.c, e.id) then return true end end return false end
function F.zeigen() if F.solo() then for _, e in ipairs(F.liste) do F.stelle(e) end end end
function F.verstecken() for _, e in ipairs(F.liste) do if lebt(e.c, e.id) then F.fort(e.c) end e.c = nil end end
function F.vergiss() for _, e in ipairs(F.liste) do e.c = nil end end

local function ganz(n) return type(n) == 'number' and n == n and math.abs(n) < 1e9 and math.floor(n + 0.5) or nil end
local function eintrag(e)
    if type(e) ~= 'table' or type(e.id) ~= 'string' or not e.id:match('^[%w_-]+$') or #e.id > 12 or not ARTEN[e.art] then return nil end
    local k, x, y, l, r = ganz(e.kreatur), ganz(e.x), ganz(e.y), ganz(e.ebene), ganz(e.richtung or 0)
    if not (k and x and y and l and r) or x < 1 or y < 1 or x > 400000 or y > 400000 or l < 0 or l > 40 then return nil end
    local f = {id = e.id, art = e.art, kreatur = k, x = x, y = y, ebene = l, richtung = r % 8, name = type(e.name) == 'string' and e.name ~= '' and e.name or nil}
    if e.weg ~= nil then
        if type(e.weg) ~= 'table' or #e.weg > F.PUNKTE then return nil end
        local weg = {}
        for i, p in ipairs(e.weg) do
            local a, b = type(p) == 'table' and ganz(p[1]), type(p) == 'table' and ganz(p[2])
            if not (a and b) or a < 1 or b < 1 or a > 400000 or b > 400000 then return nil end
            weg[i] = {a, b}
        end
        f.weg = weg[1] and weg or nil
    end
    local function zahl(n, bis) n = ganz(n); return n and n > 0 and math.min(n, bis) or nil end
    f.spruch = type(e.spruch) == 'string' and e.spruch ~= '' and #e.spruch <= 1600 and e.spruch or nil
    f.stufe, f.wieder, f.pause = zahl(e.stufe, 250), zahl(e.wieder, 600), zahl(e.pause, 60)
    f.staerke = STAERKEN[e.staerke] and e.staerke or nil
    f.jagt, f.rueck, f.rennen = e.jagt == true or nil, e.rueck == true or nil, e.rennen == true or nil
    return f
end
function F.pruefe(d)
    if type(d) ~= 'table' or d.format ~= 1 or type(d.figuren) ~= 'table' or #d.figuren > F.HOECHSTENS then return nil end
    local l, da = {}, {}
    for i, e in ipairs(d.figuren) do
        l[i] = eintrag(e)
        if not l[i] or da[l[i].id] then return nil end
        da[l[i].id] = true
    end
    return l
end

function F.speichern()
    F.sitzung.stand = F.sitzung.stand + 1
    return F.schreiben()
end
function F.schreiben()
    local s = F.sitzung
    local l = {}
    for i, e in ipairs(F.liste) do
        l[i] = {id = e.id, art = e.art, kreatur = e.kreatur, x = e.x, y = e.y, ebene = e.ebene, richtung = e.richtung}
        for _, k in ipairs(FELDER) do l[i][k] = e[k] end
    end
    local t = G.json.encode({format = 1, felder = 2, nummer = s.nummer, stand = s.stand, auftrag = s.auftrag, projekt = s.projekt, name = s.name, fertig = s.fertig, zeit = os.time(), anzahl = #l, figuren = #l > 0 and l or nil, ende = 'ganz'})
    return G.save(DATEI, t)
end
function F.im_mod() return #F.liste > 0 and F.sitzung.projekt ~= '' and F.sitzung.fertig ~= nil and F.sitzung.fertig >= F.sitzung.stand end
function F.gebaut(projekt, name, stand)
    F.sitzung.projekt, F.sitzung.name, F.sitzung.fertig = projekt, name, stand
    return F.schreiben()
end
local function neue_nummer() return ('%d-%d'):format(os.time(), math.floor(G.time() * 1000) % 1000000) end
function F.neue_sitzung(a)
    a = a or {}
    F.sitzung = {nummer = neue_nummer(), stand = 0, auftrag = a.nr, projekt = a.projekt or '', name = a.name or ''}
    schritte = {}
end
function F.lesen()
    local text = G.read(DATEI)
    F.neue_sitzung()
    if not text then return true end
    local ok, d = pcall(G.json.decode, text)
    if ok and type(d) == 'table' and d.figuren == nil and d.anzahl == 0 then d.figuren = {} end
    local l = ok and type(d) == 'table' and d.ende == 'ganz' and F.pruefe(d)
    if not l or d.anzahl ~= #l or type(d.nummer) ~= 'string' or not ganz(d.stand) then G.save('platziert-kaputt.txt', text) return false end
    F.liste = l
    F.sitzung = {nummer = d.nummer, stand = d.stand, auftrag = d.auftrag, projekt = d.projekt or '', name = d.name or '', fertig = ganz(d.fertig)}
    return true
end

local function merke(s) schritte[#schritte + 1] = s; if #schritte > 200 then table.remove(schritte, 1) end end
function F.kann_zurueck() return #schritte > 0 end
local function stelle_in(id) for i, e in ipairs(F.liste) do if e.id == id then return i end end end
local letzte = 0
local function freie_kennung()
    letzte = math.max(letzte + 1, os.time() - 1700000000)
    while stelle_in('f' .. letzte) do letzte = letzte + 1 end
    return 'f' .. letzte
end

function F.gibt(e) return e ~= nil and stelle_in(e.id) ~= nil end
function F.neu(art, kreatur, x, y, ebene, richtung, c)
    if #F.liste >= F.HOECHSTENS then return nil, 'voll' end
    local e = {id = freie_kennung(), art = art, kreatur = kreatur, x = math.floor(x), y = math.floor(y), ebene = ebene or 0, richtung = richtung or 0}
    F.liste[#F.liste + 1] = e
    if c and c:exists() then
        local text = G.text.key(SCHLUESSEL .. e.id, K.name(kreatur))
        if text and c:set_name_text(text) then e.c = c; c:teleport(e.x, e.y, e.ebene); F.blick(c, e.richtung) else F.fort(c) end
    end
    if not F.stelle(e) then table.remove(F.liste) return nil, 'nicht' end
    merke({was = 'neu', id = e.id})
    F.speichern()
    return e
end
local function setze(e, x, y, ebene, richtung)
    e.x, e.y, e.ebene, e.richtung = math.floor(x), math.floor(y), ebene, richtung
    if F.stelle(e) then e.c:teleport(e.x, e.y, e.ebene); F.blick(e.c, e.richtung) end
end
F.setze = setze
function F.versetze(e, x, y, ebene)
    merke({was = 'ort', id = e.id, x = e.x, y = e.y, ebene = e.ebene, richtung = e.richtung})
    setze(e, x, y, ebene or e.ebene, e.richtung)
    F.speichern()
end
function F.drehe(e, um)
    merke({was = 'ort', id = e.id, x = e.x, y = e.y, ebene = e.ebene, richtung = e.richtung})
    setze(e, e.x, e.y, e.ebene, (e.richtung + um) % 8)
    F.speichern()
end
function F.weg(e)
    local i = stelle_in(e.id)
    if not i then return end
    table.remove(F.liste, i)
    if lebt(e.c, e.id) then F.fort(e.c) end
    e.c = nil
    merke({was = 'weg', e = e, platz = i})
    F.speichern()
end
function F.aendere(e, neu, gruppe)
    local s, alt = schritte[#schritte], {}
    for k in pairs(neu) do alt[k] = e[k] == nil and F.NICHTS or e[k] end
    if not (gruppe and s and s.gruppe == gruppe and s.id == e.id) then merke({was = 'feld', id = e.id, alt = alt, gruppe = gruppe}) end
    F.uebernimm(e, neu)
    F.speichern()
end
function F.uebernimm(e, neu)
    for k, v in pairs(neu) do if v == F.NICHTS then e[k] = nil else e[k] = v end end
    if neu.name ~= nil and lebt(e.c, e.id) then
        local text = G.text.key(SCHLUESSEL .. e.id, e.name or K.name(e.kreatur))
        if text then e.c:set_name_text(text) end
    end
end
function F.punkt(e, i, x, y)
    local weg = {}
    for j, p in ipairs(e.weg or {}) do weg[j] = p end
    if x then weg[i] = {math.floor(x), math.floor(y)} else weg[#weg] = nil end
    F.aendere(e, {weg = weg[1] and weg or F.NICHTS})
end
local ART = {figur = 'figure', gegner = 'enemy', haendler = 'trader', schmied = 'smith', kampfkunst = 'master'}
function F.leben(e)
    return {id = e.id, kind = ART[e.art], type = e.kreatur, x = e.x, y = e.y, layer = e.ebene, facing = e.richtung, name = e.name, says = e.art == 'figur' and e.spruch or nil,
        level = e.stufe or 0, strength = STAERKEN[e.staerke], hunts = e.jagt, returns = e.wieder, route = e.weg, back = e.rueck, run = e.rennen, pause = e.pause}
end
function F.zurueck()
    local s = table.remove(schritte)
    if not s then return nil, false end
    local i, e = s.id and stelle_in(s.id), nil
    if s.was == 'neu' and i then
        e = table.remove(F.liste, i)
        if lebt(e.c, e.id) then F.fort(e.c) end
        e = nil
    elseif s.was == 'ort' and i then
        e = F.liste[i]
        setze(e, s.x, s.y, s.ebene, s.richtung)
    elseif s.was == 'feld' and i then
        e = F.liste[i]
        F.uebernimm(e, s.alt)
    elseif s.was == 'weg' then
        e = s.e
        table.insert(F.liste, math.min(s.platz, #F.liste + 1), e)
        F.stelle(e)
    end
    F.speichern()
    return e, true
end
function F.leeren(a, neue)
    F.verstecken()
    F.liste = neue or {}
    F.neue_sitzung(a)
    F.speichern()
    F.zeigen()
end
return F
