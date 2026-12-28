local X, weg = require('mischung'), require('weg')
local W = gear.world
local F = W.FLAGS
local FELD = 64 * W.TILE
local floor, abs = math.floor, math.abs
local M = {zahl = {getauscht = 0, zurueck = 0, fehler = 0}, geaendert = true}

local meine, neue, da, offen = {}, {}, {}, {}
local takt, hx, hy, erst = 0, nil, nil, nil
local reise, letzter_code = 0, nil
local frisch = true

local function leer() return {an = false, wort = '', wild = false, gegner = true, ware = true, beute = true, weggelegt = {}} end
M.datei = gear.store.game('zufall.json', leer(), {every = 20, on_change = function(h)
    meine, neue, da, offen, hx, erst, frisch = {}, {}, {}, {}, nil, nil, true
    if type(h.data) ~= 'table' or type(h.data.weggelegt) ~= 'table' then h.data = leer() end
    M.geaendert = true
end})
function M.d() return M.datei.data end

local function schluessel(x, y) return floor(x / FELD) .. ',' .. floor(y / FELD) end
local function feld_von(k) local a, b = k:match('^(%-?%d+),(%-?%d+)$'); return tonumber(a), tonumber(b) end
function M.aktiv() return gear.mp.mode() == 'single' and W.can_change() end

local function code_von(c)
    local _, code = gear.data.regions:of_creature(c)
    return code or 0
end

local function tauschbar(c, held)
    if not c or not c:exists() or c:is_hero() or c:is_dead() then return false end
    if c:is_enemy(held) ~= true or not W.has_flag(c:flags('object') or 0, F.object.MADE_BY_ENTER) then return false end
    local n = c:name_text() or 0
    if n < 0 or n >= 2147483648 then return false end
    return not W.has_flag(c:flags('rank') or 0, F.rank.CHAMPION) and not W.has_flag(c:flags('behavior') or 0, F.behavior.BOSS)
end

local schlicht = {}
local function schlicht_machen(id)
    local b = gear.inv.export(id)
    local v = b and gear.inv.values(b)
    if not v or #b < 128 or #v.entries > 0 then return nil end
    local neu_b = b:sub(1, 64) .. ('\0'):rep(64) .. b:sub(129)
    if v.damage.max[1] > 0 then
        neu_b = neu_b:sub(1, 36) .. ('\0'):rep(6) .. neu_b:sub(43, 44) .. ('\0'):rep(6) .. neu_b:sub(51)
    end
    local w = gear.inv.values(neu_b)
    if not w or #w.bonuses > 0 or w.type ~= v.type or w.damage.min[1] ~= v.damage.min[1] or w.damage.max[1] ~= v.damage.max[1] then return nil end
    return neu_b
end
local muster = 0
local function ding_id(typ, x, y, ebene)
    if schlicht[typ] == nil then
        muster = (muster + 1) % 64
        local rand = x / FELD > 90 and y / FELD > 85 and {3, 98} or {98, 92}
        local d = W.spawn(typ, (rand[1] * 64 + 40.5 + muster % 8) * W.TILE, (rand[2] * 64 + 56.5 + floor(muster / 8)) * W.TILE, {layer = 0})
        if d then schlicht[typ] = schlicht_machen(d.id) or false; gear.inv.destroy(d.id) end
    end
    if schlicht[typ] then
        local id = gear.inv.create(schlicht[typ])
        if id then return id end
    end
    local d = W.spawn(typ, x, y, {layer = ebene})
    return d and d.id
end

local function ausruesten(c, art, nr, x, y, ebene)
    local a = X.ausruestung(art, nr)
    if not a then return end
    for i = 1, #a, 2 do
        local id = ding_id(a[i + 1], x, y, ebene)
        if id then c:carry(a[i], id) end
    end
end

local function hinstellen(art, x, y, ebene, wie, stufe, fraktion, nr)
    local c = W.spawn(art, x, y, {layer = ebene, like = wie})
    if not c then M.zahl.fehler = M.zahl.fehler + 1; return nil end
    if not wie then c:set_level(stufe or 1); c:set_allegiance({faction = fraktion, aggressive = true}) end
    c:set_flags('object', F.object.MADE_BY_ENTER)
    c:set_flags('behavior', F.behavior.AGGRESSIVE + F.behavior.SIGHT)
    ausruesten(c, art, nr, x, y, ebene)
    return c
end

local function merke(c, art, ur, feld, nr)
    local x, y = c:position()
    meine[c.id] = {c = c, art = art, ur = ur, feld = feld, x = x, y = y, nr = nr, stufe = c:level() or 1, fraktion = (c:allegiance()), code = code_von(c)}
end

local function tausche(c, art, ur, k, nr)
    local x, y, ebene = c:position()
    local neu = hinstellen(art, x, y, ebene, c, nil, nil, nr)
    if not neu then return nil end
    gear.emit('ancaria.gegner.ersetzt', c.id, neu)
    weg(c)
    merke(neu, art, ur, k, nr)
    M.zahl.getauscht = M.zahl.getauscht + 1
    return neu
end

local function mische_feld(k, liste, held)
    local d = M.d()
    for _, c in ipairs(liste) do
        if tauschbar(c, held) and not meine[c.id] then
            local ur = c:type()
            local art = X.gegner(d.wort, ur, code_von(c), d.wild)
            if art and art ~= ur then tausche(c, art, ur, k, c.id) end
        end
    end
end

local function wiederholen(k, liste, held)
    local d = M.d()
    local p = d.weggelegt[k]
    d.weggelegt[k] = nil
    M.datei:changed()
    local ersatz = {}
    for _, c in ipairs(liste) do if tauschbar(c, held) and X.gegner('x', c:type(), 0, false) then ersatz[#ersatz + 1] = c end end
    for i, s in ipairs(p.l) do
        local art = d.an and d.gegner and X.gegner(d.wort, s[4], s[8] or 0, d.wild) or s[4]
        local wie = ersatz[i]
        local c = hinstellen(art, s[2], s[3], 0, wie, s[5], s[6], s[7])
        if c then
            if wie then gear.emit('ancaria.gegner.ersetzt', wie.id, c); weg(wie) else gear.emit('ancaria.gegner.zurueck', c) end
            merke(c, art, s[4], k, s[7])
            M.zahl.zurueck = M.zahl.zurueck + 1
        end
    end
    for i = #p.l + 1, #ersatz do gear.emit('ancaria.gegner.entfernt', ersatz[i].id); weg(ersatz[i]) end
end

local function gefuellt(k, liste, held)
    local d = M.d()
    local p = d.weggelegt[k]
    offen[k] = nil
    if p and #p.l > 0 and reise - (p.r or 0) <= 1 then return wiederholen(k, liste, held) end
    if p then d.weggelegt[k] = nil end
    if d.an and d.gegner then mische_feld(k, liste, held) end
end

local function verlassen(k)
    da[k], offen[k] = nil, nil
    local l = {}
    for id, v in pairs(meine) do
        if v.feld == k then
            if not v.tot then l[#l + 1] = {v.art, floor(v.x), floor(v.y), v.ur, v.stufe, v.fraktion, v.nr, v.code} end
            meine[id] = nil
        end
    end
    if #l > 0 then
        M.d().weggelegt[k] = {l = l, r = reise, t = floor(gear.time())}
        M.datei:changed()
    end
end

local function bestandsaufnahme(held, x, y)
    local d = M.d()
    local bekannt = d.bestand or {}
    d.bestand = nil
    local felder, da_stehend = {}, {}
    for _, c in ipairs(W.creatures_near(x, y, FELD * 2.2, {layer = 0, limit = 1000})) do
        if tauschbar(c, held) and not meine[c.id] then
            local cx, cy = c:position()
            da_stehend[#da_stehend + 1] = {c = c, x = cx, y = cy, typ = c:type()}
        end
    end
    for _, weite in ipairs(next(bekannt) and {8, 80, 300, 1200} or {}) do
        for i, q in pairs(da_stehend) do
            local best, bi
            for j, s in pairs(bekannt) do
                if s[1] == q.typ then
                    local w = abs(s[2] - q.x) + abs(s[3] - q.y)
                    if w < weite and (not best or w < best) then best, bi = w, j end
                end
            end
            if bi then
                merke(q.c, q.typ, bekannt[bi][4], schluessel(q.x, q.y), bekannt[bi][7])
                bekannt[bi], da_stehend[i] = nil, nil
            end
        end
    end
    for _, q in pairs(da_stehend) do
        local k = schluessel(q.x, q.y)
        felder[k] = felder[k] or {}
        table.insert(felder[k], q.c)
    end
    local nx, ny = floor(x / FELD), floor(y / FELD)
    for a = nx - 1, nx + 1 do for b = ny - 1, ny + 1 do da[a .. ',' .. b] = true end end
    if d.an and d.gegner then for k, l in pairs(felder) do mische_feld(k, l, held) end end
end

local SICHT = 330
local function wecken(held)
    for _, v in pairs(meine) do
        if not v.tot and takt >= (v.wach or 0) and v.c:exists() and not v.c:is_dead() then
            local w = v.c:distance(held) or 9999
            if w < SICHT then
                local x, y = v.c:position()
                if w > 190 and abs(x - (v.bx or 0)) + abs(y - (v.by or 0)) < 12 then v.c:order_attack(held); v.wach = takt + 40 end
                v.bx, v.by = x, y
            elseif w > 2000 then v.wach = takt + 10 end
        end
    end
end

local ABLAGE, gefragt = 'ausgeschaltet.json', false
function M.merken()
    if M.d().wort ~= '' then gear.store.save(ABLAGE, {stand = gear.savegame.scope() or '', wann = os.time(), d = M.d()}) end
end
function M.erinnern()
    if gefragt then return end
    gefragt = true
    local a = gear.store.load(ABLAGE, {})
    if type(a.d) ~= 'table' then return end
    if a.stand == (gear.savegame.scope() or '') and os.time() - (a.wann or 0) < 1800 and M.d().wort == '' then
        a.d.weggelegt = {}
        M.datei.data = a.d
        M.datei:changed()
    end
    gear.store.save(ABLAGE, {})
end

function M.erzeugt(e)
    local d = M.d()
    if not d.an and next(d.weggelegt) == nil or not M.aktiv() then return end
    local held, c = W.hero(), e.creature
    if not held or not tauschbar(c, held) then return end
    local k = schluessel(e.x, e.y)
    local n = neue[k] or {liste = {}}
    neue[k] = n
    n.takt = takt
    n.liste[#n.liste + 1] = c
end

function M.tick()
    local held = W.hero()
    if not held or not M.aktiv() then return end
    takt = takt + 1
    local d = M.d()
    if frisch then frisch = false; M.erinnern(); d = M.d(); d.weggelegt = {} end
    if not d.an and next(meine) == nil and next(d.weggelegt) == nil then hx = nil; return end
    local x, y = held:position()
    if not x then return end
    local nx, ny = floor(x / FELD), floor(y / FELD)
    if not hx then hx, hy = nx, ny; erst = takt + 8 end
    if nx ~= hx or ny ~= hy then
        hx, hy = nx, ny
        for k in pairs(da) do
            local a, b = feld_von(k)
            if abs(a - nx) > 1 or abs(b - ny) > 1 then verlassen(k) end
        end
        for a = nx - 1, nx + 1 do for b = ny - 1, ny + 1 do
            local k = a .. ',' .. b
            if not da[k] then da[k] = true; if d.weggelegt[k] then offen[k] = takt + 6 end end
        end end
        local code = code_von(held)
        if code ~= letzter_code then letzter_code = code; reise = reise + 1 end
    end
    for k, n in pairs(neue) do
        if takt - n.takt >= 1 then neue[k] = nil; gefuellt(k, n.liste, held) end
    end
    if erst and takt >= erst then erst = nil; bestandsaufnahme(held, x, y) end
    for k, wann in pairs(offen) do
        if takt >= wann then offen[k] = nil; if d.weggelegt[k] then wiederholen(k, {}, held) end end
    end
    if takt % 3 == 0 then
        for id, v in pairs(meine) do
            if not v.tot then
                if v.c:exists() and v.c:type() == v.art then
                    if v.c:is_dead() then v.tot = true; v.weg = takt
                    elseif takt % 9 == 0 then
                        v.x, v.y = v.c:position()
                        v.feld = schluessel(v.x, v.y)
                    end
                else v.tot = true; v.weg = takt end
            elseif takt - v.weg > 100 then meine[id] = nil end
        end
    end
    if takt % 5 == 0 and not held:is_dead() then wecken(held) end
end

function M.alles_mischen()
    local held = W.hero()
    if not held or not M.aktiv() then return end
    local x, y = held:position()
    if not x then return end
    hx, hy = floor(x / FELD), floor(y / FELD)
    letzter_code = code_von(held)
    local alt = {}
    for _, v in pairs(meine) do if not v.tot and v.c:exists() and not v.c:is_dead() then alt[#alt + 1] = v end end
    meine = {}
    local d = M.d()
    for _, v in ipairs(alt) do
        local art = d.an and d.gegner and X.gegner(d.wort, v.ur, v.code, d.wild) or v.ur
        if art ~= v.art then tausche(v.c, art, v.ur, v.feld, v.nr) else meine[v.c.id] = v end
    end
    if d.an and d.gegner then bestandsaufnahme(held, x, y) end
    M.datei:changed(); M.geaendert = true
end

function M.zurueckgeben(ganz)
    local l = {}
    for _, v in pairs(meine) do if not v.tot and v.c:exists() and not v.c:is_dead() then l[#l + 1] = v end end
    for _, v in ipairs(l) do
        if v.art ~= v.ur then
            local x, y, ebene = v.c:position()
            local c = hinstellen(v.ur, x, y, ebene, v.c, nil, nil, v.nr)
            if c then gear.emit('ancaria.gegner.ersetzt', v.c.id, c); weg(v.c); v.c, v.art = c, v.ur end
        end
    end
    local neu = {}
    for _, v in ipairs(l) do if v.c:exists() then neu[v.c.id] = v end end
    meine = ganz and {} or neu
    M.datei:changed(); M.geaendert = true
end

function M.sichern()
    local l = {}
    for _, v in pairs(meine) do
        if not v.tot and v.c:exists() and not v.c:is_dead() and #l < 400 then
            local x, y = v.c:position()
            l[#l + 1] = {v.art, floor(x), floor(y), v.ur, v.stufe, v.fraktion, v.nr, v.code}
        end
    end
    M.d().bestand = #l > 0 and l or nil
    M.datei:save()
end

local RUESTUNG = {weapon = true, armor = true, shield = true, jewelry = true}
function M.haendler(id)
    local o = W.object(id)
    if not o then return 'unbekannt' end
    local x, y = o:position()
    local tx, ty = x / W.TILE, y / W.TILE
    local best, bi
    for i, m in ipairs(gear.game.map_markers() or {}) do
        local w = abs(m.x - tx) + abs(m.y - ty)
        if w < 60 and (not best or w < best) then best, bi = w, i end
    end
    return bi and ('karte' .. bi) or ('feld' .. floor(tx / 16) .. '-' .. floor(ty / 16))
end

function M.laden(e)
    local d = M.d()
    if not d.an or not d.ware or not M.aktiv() or e.reason == 'restock' then return end
    local info = gear.shop.info()
    local seite, nummer
    for i, p in ipairs(info and info.pages or {}) do if p.container == e.container then seite, nummer = p, i end end
    if not seite then return end
    local arten = {}
    for _, a in ipairs(seite.categories) do if a.category ~= gear.shop.CATEGORY.POTION and a.weight > 0 then arten[#arten + 1] = {a.category, a.weight} end end
    if #arten == 0 then return end
    table.sort(arten, function(a, b) return a[1] < b[1] end)
    local wer = M.haendler(e.merchant)
    local plus = X.haendler(d.wort, wer)
    local guete = {}
    for _, it in ipairs(gear.shop.items(e.container)) do
        if RUESTUNG[it.category] and not it.quest and not it.set and it.rarity < 15 then
            if gear.shop.remove(it.id) then guete[#guete + 1] = it.rarity end
        end
    end
    local n = 0
    for i, g in ipairs(guete) do
        local q = math.max(0, math.min(13, g + plus))
        if gear.shop.add({container = e.container, category = X.ware(d.wort, wer, nummer, i, arten), quality = q}) then n = n + 1 end
    end
    local z = M.letzter_laden
    if not z or z.wer ~= wer or z.seiten[nummer] then z = {wer = wer, plus = plus, vorher = 0, nachher = 0, seiten = {}}; M.letzter_laden = z end
    z.seiten[nummer] = true; z.vorher = z.vorher + #guete; z.nachher = z.nachher + n
end

local fest = 0
function M.wurf(e) fest = e.forced or 0 end
function M.fund(e)
    local d = M.d()
    if not d.an or not d.beute or fest ~= 0 or not M.aktiv() then return end
    e.category = X.beute(d.wort, e.creature, e.category)
end

function M.beispiele(hoechstens)
    local t, da_ = {}, {}
    for _, v in pairs(meine) do
        local k = v.ur .. '>' .. v.art
        if v.art ~= v.ur and not da_[k] then da_[k] = true; t[#t + 1] = {v.ur, v.art} end
    end
    table.sort(t, function(a, b) return a[1] < b[1] or a[1] == b[1] and a[2] < b[2] end)
    while #t > hoechstens do t[#t] = nil end
    return t
end
function M.anzahl() local n = 0; for _, v in pairs(meine) do if not v.tot and v.art ~= v.ur then n = n + 1 end end; return n end
function M.liste() return meine end
function M.schlicht() local a, b = 0, 0; for _, v in pairs(schlicht) do if v then a = a + 1 else b = b + 1 end end; return a, b end
function M.probe(art, x, y, stufe) return hinstellen(art, x, y, 0, nil, stufe, 8, art) end
return M
