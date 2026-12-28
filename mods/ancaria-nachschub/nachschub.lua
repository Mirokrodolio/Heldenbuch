local weg = require('weg')
local W = gear.world
local F = W.FLAGS
local FELD = 64 * W.TILE
local floor, abs, max, min = math.floor, math.abs, math.max, math.min

local M = {FELD = FELD, MODI = {'original', 'langsam', 'viel', 'sitzung', 'nie'}, zahl = {neu = 0, weg = 0, frei = 0, fort = 0, siege = 0}}

local tracked, neue, reste, da = {}, {}, {}, {}
local takt = 0
local hx, hy
local erst

function M.modus(region)
    local e = region and region >= 1 and region <= 9 and gear.settings.get('region' .. region) or 'wie'
    return e == 'wie' and gear.settings.get('modus') or e
end
local function leer() return {uhr = 0, felder = {}} end
M.datei = gear.store.game('nachschub.json', leer(), {every = 20, on_change = function(h, art)
    tracked, neue, reste, da, hx, erst = {}, {}, {}, {}, nil, nil
    if type(h.data) ~= 'table' or type(h.data.felder) ~= 'table' then h.data = leer() end
    for k, e in pairs(h.data.felder) do
        if M.modus(e.r) == 'sitzung' then h.data.felder[k] = nil end
    end
end})
local function daten() return M.datei.data end

local function schluessel(x, y) return floor(x / FELD) .. ',' .. floor(y / FELD) end
local function feld_von(k) local a, b = k:match('^(%-?%d+),(%-?%d+)$'); return tonumber(a), tonumber(b) end
M.schluessel = schluessel

local function aktiv() return gear.mp.mode() == 'single' and W.can_change() end
M.aktiv = aktiv

local function gegner(c, held)
    if not c or not c:exists() or c:is_hero() or c:is_dead() then return false end
    if c:is_enemy(held) ~= true then return false end
    return true, W.has_flag(c:flags('object') or 0, F.object.MADE_BY_ENTER)
end

function M.pause(modus)
    return modus == 'langsam' and gear.settings.get('langsam_min') or modus == 'viel' and gear.settings.get('viel_min') or nil
end
function M.geraeumt(e) return e.l <= e.g * 0.25 end

function M.frei(e)
    if e.l >= e.g or not e.t then return true, 0 end
    local m = M.modus(e.r)
    if m == 'original' then return true, 0 end
    if gear.settings.get('nur_leer') and not M.geraeumt(e) then return true, 0 end
    local p = M.pause(m)
    if not p then return false end
    local rest = p - (daten().uhr - e.t)
    return rest <= 0, max(0, rest)
end

local function region_von(c)
    local r = gear.data.regions:of_creature(c)
    return r and r.id or nil
end

local function verfolge(c, k, heim)
    local x, y = c:position()
    tracked[c.id] = {c = c, typ = c:type(), x = x, y = y, feld = k, heim = heim or k}
end

local function zuordnen(kreaturen, liste, weiten, fn)
    for _, weite in ipairs(weiten) do
        for i, c in pairs(kreaturen) do
            local x, y = c:position()
            local typ, best, bj = c:type(), nil, nil
            for j, q in pairs(liste) do
                if q[1] == typ then
                    local w = abs(q[2] - x) + abs(q[3] - y)
                    if w < weite and (not best or w < best) then best, bj = w, j end
                end
            end
            if bj then fn(c, liste[bj]); kreaturen[i], liste[bj] = nil, nil end
        end
    end
end
local function kopie(l) local t = {}; for i, v in ipairs(l or {}) do t[i] = v end; return t end

local function zaehle(k)
    local n = 0
    for _, v in pairs(tracked) do if not v.tot and v.heim == k then n = n + 1 end end
    return n
end

local function besiegt(v)
    v.tot = true
    M.zahl.siege = M.zahl.siege + 1
    local e = daten().felder[v.heim]
    if e then e.t = daten().uhr; e.l = max(0, e.l - 1); M.datei:changed() end
    M.geaendert = true
end

local function nimm_weg(c)
    weg(c)
    M.zahl.weg = M.zahl.weg + 1
end

local function gefuellt(k, liste)
    local d = daten()
    local e = d.felder[k]
    local l = {}
    for _, c in ipairs(liste) do if c:exists() and not c:is_dead() then l[#l + 1] = c end end
    if #l == 0 then return end
    M.zahl.neu = M.zahl.neu + #l
    local b = da[k]
    local frei_ = not e or M.frei(e)
    if frei_ and b and e and (b.voll or takt - b.seit > 50) then
        for _, c in ipairs(l) do verfolge(c, k) end
        e.g, e.l = e.g + #l, e.l + #l
        return
    end
    da[k] = {seit = b and b.seit or takt, voll = true}
    if not frei_ then
        local frei, behalten = {}, {}
        local erlaubt = max(0, e.l - zaehle(k))
        for i, c in ipairs(l) do local x, y = c:position(); frei[i] = {c = c, typ = c:type(), x = x, y = y} end
        for _, s in ipairs(reste[k] or e.s or {}) do
            local best, bi
            for i, f in pairs(frei) do
                if #behalten < erlaubt and f.typ == s[1] then
                    local w = abs(f.x - s[2]) + abs(f.y - s[3])
                    if not best or w < best then best, bi = w, i end
                end
            end
            if bi then behalten[#behalten + 1] = frei[bi].c; frei[bi] = nil end
        end
        for i = 1, #l do
            if frei[i] then
                if #behalten < erlaubt then behalten[#behalten + 1] = frei[i].c
                else nimm_weg(frei[i].c) end
            end
        end
        for _, c in ipairs(behalten) do verfolge(c, k) end
    else
        if e then M.zahl.frei = M.zahl.frei + 1 end
        for _, v in pairs(tracked) do if v.heim == k and v.feld ~= k then v.heim = '' end end
        for kk, r in pairs(reste) do if kk ~= k then for _, q in ipairs(r) do if q[4] == k then q[4] = '' end end end end
        d.felder[k] = {g = #l, l = #l, r = region_von(l[1])}
        for _, c in ipairs(l) do verfolge(c, k) end
    end
    reste[k] = nil
    M.geaendert = true
    M.datei:changed()
end

local function verlassen(k)
    da[k] = nil
    local e = daten().felder[k]
    local r = {}
    for id, v in pairs(tracked) do
        if v.feld == k then
            if not v.tot and v.c:exists() and v.c:type() == v.typ and v.c:is_dead() then besiegt(v) end
            if not v.tot then r[#r + 1] = {v.typ, floor(v.x), floor(v.y), v.heim} end
            tracked[id] = nil
        end
    end
    reste[k] = #r > 0 and r or nil
    if e then e.s = e.l < e.g and #r > 0 and kopie(r) or nil; M.datei:changed() end
end

local RAND = 350
local function hinaus(v)
    local a, b = floor(v.x / FELD), floor(v.y / FELD)
    if abs(a - hx) > 1 or abs(b - hy) > 1 then return a .. ',' .. b end
    local rx, ry = v.x - a * FELD, v.y - b * FELD
    local best, bk
    for i = -1, 1 do for j = -1, 1 do
        if (i ~= 0 or j ~= 0) and (abs(a + i - hx) > 1 or abs(b + j - hy) > 1) then
            local w = max(i < 0 and rx or i > 0 and FELD - rx or 0, j < 0 and ry or j > 0 and FELD - ry or 0)
            if w < RAND and (not best or w < best) then best, bk = w, (a + i) .. ',' .. (b + j) end
        end
    end end
    return bk
end

local function wiedererkennen(k, held)
    local r = reste[k] or (daten().felder[k] or {}).s
    if not r then return end
    local a, b = feld_von(k)
    local l = {}
    for _, c in ipairs(W.creatures_near((a + 0.5) * FELD, (b + 0.5) * FELD, FELD * 0.8, {layer = 0, limit = 400})) do
        if not tracked[c.id] and gegner(c, held) then l[#l + 1] = c end
    end
    zuordnen(l, kopie(r), {400, 1500}, function(c, q) verfolge(c, k, q[4]) end)
end

local function erste_zaehlung(held, x, y)
    local d = daten()
    local l, felder = {}, {}
    local spiel = d.bestand and 0 or 3
    for _, c in ipairs(W.creatures_near(x, y, FELD * 2.2, {layer = 0, limit = 1000})) do
        if not tracked[c.id] and gegner(c, held) then l[#l + 1] = c end
    end
    zuordnen(l, d.bestand or {}, {8, 80, 300, 1200}, function(c, q)
        local cx, cy = c:position(); verfolge(c, schluessel(cx, cy), q[4])
    end)
    for _, c in pairs(l) do
        if select(2, gegner(c, held)) then
            local cx, cy = c:position(); local k = schluessel(cx, cy)
            verfolge(c, k); felder[k] = c
        end
    end
    for _, v in pairs(tracked) do if not felder[v.feld] then felder[v.feld] = v.c end end
    for k, c in pairs(felder) do
        da[k] = {seit = da[k] and da[k].seit or takt, voll = true}
        local e, n = d.felder[k], zaehle(k)
        if not e then d.felder[k] = {g = n, l = n, r = region_von(c)}; erst.neu[k] = true
        elseif n > e.l + (erst.neu[k] and 0 or spiel) then e.g = max(e.g, n); e.l = n end
    end
    M.datei:changed()
end

function M.sichern()
    local l = {}
    for _, v in pairs(tracked) do
        if not v.tot and v.c:exists() and not v.c:is_dead() and #l < 400 then
            local x, y = v.c:position(); l[#l + 1] = {v.typ, floor(x), floor(y), v.heim}
        end
    end
    daten().bestand = #l > 0 and l or nil
    M.datei:save()
end

function M.erzeugt(e)
    if not aktiv() then return end
    local held = W.hero()
    local c = e.creature
    if not held or not c then return end
    local ja, frisch = gegner(c, held)
    if not ja or not frisch then return end
    local k = schluessel(e.x, e.y)
    local n = neue[k]
    if not n then n = {liste = {}}; neue[k] = n end
    n.takt = takt
    n.liste[#n.liste + 1] = c
end

local function aus_liste(id, ersatz)
    for _, n in pairs(neue) do
        for i, c in ipairs(n.liste) do
            if c.id == id then
                if ersatz then n.liste[i] = ersatz else table.remove(n.liste, i) end
                return true
            end
        end
    end
end
function M.ersetzt(id, c)
    if not aktiv() or aus_liste(id, c) then return end
    local v = tracked[id]
    if v then tracked[id] = nil; verfolge(c, v.feld, v.heim) end
end
function M.zurueck(c)
    if not aktiv() then return end
    local x, y = c:position()
    local k = schluessel(x, y)
    da[k] = da[k] or {seit = takt}
    verfolge(c, k)
    zuordnen({c}, kopie(reste[k]), {400}, function(_, q) tracked[c.id].heim = q[4] or k end)
end
function M.entfernt(id)
    if not aus_liste(id) then tracked[id] = nil end
end

local pruefung = {}
function M.tick(dt)
    local held = W.hero()
    if not held or not aktiv() then return end
    takt = takt + 1
    local x, y = held:position()
    if not x then return end
    local d = daten()
    d.uhr = d.uhr + (tonumber(dt) or 0.1) / 60
    local nx, ny = floor(x / FELD), floor(y / FELD)
    if not hx then
        hx, hy = nx, ny
        erst = {bis = takt + 10, neu = {}}
    end
    if nx ~= hx or ny ~= hy then
        hx, hy = nx, ny
        for k in pairs(da) do
            local a, b = feld_von(k)
            if abs(a - nx) > 1 or abs(b - ny) > 1 then verlassen(k) end
        end
        for a = nx - 1, nx + 1 do for b = ny - 1, ny + 1 do
            local k = a .. ',' .. b
            if not da[k] and d.felder[k] then pruefung[k] = takt + 4 end
        end end
        M.geaendert = true
    end
    for k, n in pairs(neue) do
        if takt - n.takt >= 1 then neue[k] = nil; pruefung[k] = nil; gefuellt(k, n.liste) end
    end
    for k, wann in pairs(pruefung) do
        if takt >= wann then
            pruefung[k] = nil
            if not da[k] then da[k] = {seit = takt}; wiedererkennen(k, held) end
        end
    end
    if erst and next(neue) == nil then
        erste_zaehlung(held, x, y)
        if takt >= erst.bis then erst, d.bestand = nil, nil end
    end
    if takt % 2 == 0 then
        for id, v in pairs(tracked) do
            if not v.tot then
                if v.c:exists() and v.c:type() == v.typ then
                    if v.c:is_dead() then besiegt(v)
                    else
                        v.weg = nil
                        v.x, v.y = v.c:position()
                        local k = schluessel(v.x, v.y)
                        if k ~= v.feld then v.feld = k; M.geaendert = true end
                    end
                else
                    if not v.weg then v.weg, v.nach = takt, hinaus(v) end
                    if takt - v.weg > 10 then
                        if v.nach then
                            tracked[id] = nil; M.zahl.fort = M.zahl.fort + 1
                            reste[v.nach] = reste[v.nach] or {}
                            table.insert(reste[v.nach], {v.typ, floor(v.x), floor(v.y), v.heim})
                        else besiegt(v) end
                    end
                end
            elseif not v.c:exists() then tracked[id] = nil
            end
        end
    end
    if takt % 100 == 0 then M.datei:changed() end
end

function M.vergessen()
    local d = daten()
    d.felder, reste = {}, {}
    for k in pairs(da) do
        local n, eins = 0, nil
        for _, v in pairs(tracked) do if v.feld == k and not v.tot then n = n + 1; eins = v.c; v.heim = k end end
        if n > 0 then d.felder[k] = {g = n, l = n, r = region_von(eins)} end
    end
    M.datei:changed(); M.geaendert = true
end

function M.hier()
    local held = W.hero()
    if not held then return nil end
    local x, y, ebene = held:position()
    if not x then return nil end
    local r = gear.data.regions:of_creature(held)
    local e = daten().felder[schluessel(x, y)]
    local t = {region = r and r.id, name = r and r.name, uebrig = r and r.kills_left, noetig = r and r.kills_needed, feld = schluessel(x, y), ebene = ebene}
    if e then
        t.g, t.l, t.t = e.g, e.l, e.t
        t.frei, t.minuten = M.frei(e)
    end
    return t
end

function M.je_region()
    local t = {}
    for _, e in pairs(daten().felder) do
        if e.r then
            local z = t[e.r] or {orte = 0, leer = 0}
            t[e.r] = z
            z.orte = z.orte + 1
            if M.geraeumt(e) then z.leer = z.leer + 1 end
        end
    end
    return t
end

return M
