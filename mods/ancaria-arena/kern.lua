local T = require 'themen'
local K = {}

local M = 2147483647
local function streu(text)
    local h = 7
    for i = 1, #text do h = (h * 131 + text:byte(i) + 1) % M end
    return h == 0 and 1 or h
end
K.streu = streu

function K.zufall(text)
    local s = streu(text)
    local function weiter() s = s * 48271 % M; return s end
    for _ = 1, 5 do weiter() end
    return function(a, b)
        local x = (weiter() - 1) / (M - 1)
        if not a then return x end
        if not b then a, b = 1, a end
        return a + math.min(b - a, math.floor(x * (b - a + 1)))
    end
end
local function waehle(r, liste) return liste[r(#liste)] end

local ABC = '0123456789ABCDEFGHJKMNPQRSTVWXYZ'
local WERT = {}
for i = 1, 32 do WERT[ABC:sub(i, i)] = i - 1 end
WERT.O, WERT.I, WERT.L = 0, 1, 1

local function xor(a, b)
    local r, p = 0, 1
    for _ = 1, 6 do
        if a % 2 ~= b % 2 then r = r + p end
        a, b, p = math.floor(a / 2), math.floor(b / 2), p * 2
    end
    return r
end
local function doppelt(a) a = a * 2; if a >= 32 then a = xor(a - 32, 5) end; return a end
local function pruefe(werte)
    local s = 11
    for i = 1, #werte do s = xor(doppelt(s), werte[i]) end
    return doppelt(s)
end

function K.code(saat, ort, stufe)
    local w = {}
    for i = 6, 1, -1 do w[i] = saat % 32; saat = math.floor(saat / 32) end
    w[7] = ort * 4 + stufe
    w[8] = pruefe(w)
    local t = {}
    for i = 1, 8 do t[i] = ABC:sub(w[i] + 1, w[i] + 1) end
    return table.concat(t, '', 1, 4) .. '-' .. table.concat(t, '', 5, 8)
end

function K.lies_code(text)
    local z = tostring(text or ''):upper():gsub('[%s%-_%.]', '')
    if z == '' then return nil, 'leer' end
    if #z ~= 8 then return nil, 'laenge' end
    local w = {}
    for i = 1, 8 do
        w[i] = WERT[z:sub(i, i)]
        if not w[i] then return nil, 'zeichen' end
    end
    local p = table.remove(w)
    if pruefe(w) ~= p then return nil, 'tippfehler' end
    local saat = 0
    for i = 1, 6 do saat = saat * 32 + w[i] end
    local ort, stufe = math.floor(w[7] / 4), w[7] % 4
    return {code = K.code(saat, ort, stufe), saat = saat, ort = ort, stufe = stufe}
end

K.STUFEN = {
    [0] = {id = 'leicht', leben = 0.75, schaden = 0.6, punkte = 0.7, gold = 0.75, mehr = 0},
    [1] = {id = 'normal', leben = 1.0, schaden = 1.0, punkte = 1.0, gold = 1.0, mehr = 0},
    [2] = {id = 'schwer', leben = 1.3, schaden = 1.45, punkte = 1.5, gold = 1.3, mehr = 1},
    [3] = {id = 'albtraum', leben = 1.7, schaden = 2.1, punkte = 2.2, gold = 1.7, mehr = 2},
}

function K.werte(stufe, w)
    local s = K.STUFEN[stufe]
    return {
        leben = 0.34 * 1.07 ^ (w - 1) * s.leben,
        schaden = 0.24 * 1.085 ^ (w - 1) * s.schaden,
        druck = 0.024 * 1.07 ^ (w - 1) * s.schaden,
        mindest = 0.0013 * 1.085 ^ (w - 1) * s.schaden,
        zeit = math.min(11, 4 + 0.35 * (w - 1)),
        gleichzeitig = 3 + math.floor((w - 1) / 3) + s.mehr,
    }
end

function K.schonung(held) return 0.7 + 0.3 * math.min(1, (held - 1) / 9) end

function K.gegnerstufe(held, w)
    local s = held + math.floor((w - 5) * (0.1 + held * 0.012) + 0.5)
    return math.max(1, math.min(240, s))
end

K.REGELN = {'nebel', 'schnell', 'schatz', 'zaeh', 'schwarm', 'feuer'}
K.ZUEGE = {'riese', 'flink', 'rufer', 'dornen', 'zaeh'}
K.SEGEN = {'kraft', 'schutz', 'eile', 'kugeln', 'beute'}

local function thema_fuer(saat, w)
    local runde, erste, vorige = 0, 1, nil
    while true do
        local r = K.zufall('themen/' .. saat .. '/' .. runde)
        local topf = {}
        for i = 1, #T.themen do topf[i] = T.themen[i] end
        for i = #topf, 2, -1 do local j = r(i); topf[i], topf[j] = topf[j], topf[i] end
        for platz = 1, #T.themen do
            local nr = 1
            for i, t in ipairs(topf) do
                if (t.ab or 1) <= erste + platz - 1 and t ~= vorige then nr = i; break end
            end
            vorige = table.remove(topf, nr)
            if erste + platz - 1 == w then return vorige end
        end
        erste, runde = erste + #T.themen, runde + 1
    end
end

function K.welle(c, w)
    local r = K.zufall(('welle/%d/%d/%d'):format(c.saat, c.stufe, w))
    local boss = w % 5 == 0
    local th = thema_fuer(c.saat, w)
    local plan = {nummer = w, thema = th, werte = K.werte(c.stufe, w), regeln = {}, gegner = {}}

    if w >= 4 and (not boss or w >= 10) then
        local wieviele = (w >= 12 and r() < 0.6) and 2 or (r() < math.min(0.85, 0.35 + w * 0.04)) and 1 or 0
        local topf = {}
        for i, x in ipairs(K.REGELN) do if not (boss and (x == 'schwarm' or x == 'schatz')) then topf[#topf + 1] = x end end
        for _ = 1, wieviele do plan.regeln[table.remove(topf, r(#topf))] = true end
    end

    local n = 4 + math.floor(w * 0.7) + K.STUFEN[c.stufe].mehr
    if boss then n = math.floor(n * 0.5) end
    if plan.regeln.schwarm then n = math.floor(n * 1.6) end
    n = math.min(n, 26)
    local schwer = math.min(0.6, math.max(0, (w - 3) * 0.05))
    for i = 1, n do plan.gegner[i] = {typ = waehle(r, r() < schwer and th.schwer or th.leicht)} end
    if plan.regeln.schatz then
        plan.gegner[math.max(2, math.floor(n * 0.6))] = {typ = T.schatz[r(#T.schatz)], schatz = true}
    end
    local kugel = r(1, 2)
    while kugel <= n do plan.gegner[kugel].kugel = true; kugel = kugel + r(2, 4) end

    if boss then
        local name = waehle(r, th.namen)
        local bei = waehle(r, th.beinamen)
        local zuege, topf = {}, {}
        for i, x in ipairs(K.ZUEGE) do topf[i] = x end
        for _ = 1, w >= 15 and 2 or 1 do zuege[table.remove(topf, r(#topf))] = true end
        local function ganz(b, name) return (b:find('^%u.* der ') or b:find('^%u.* of the ')) and name .. ', ' .. b or name .. ' ' .. b end
        plan.boss = {typ = waehle(r, th.boss), de = ganz(bei[1], name), en = ganz(bei[2], T.namen_en[name] or name), zuege = zuege,
            leben = 2.6 + w * 0.04, schaden = 1.5, ruf = {waehle(r, th.leicht), waehle(r, th.leicht)}}
    end
    return plan
end

function K.belohnungen(c, w)
    local r = K.zufall(('lohn/%d/%d'):format(c.saat, w))
    local boss = w % 5 == 0
    local arten = {5, 5, 6, 8, 13, 17, 18, 19, 20, 21, 22, 23, 24}
    local function ding() return {art = 'ding', kategorie = table.remove(arten, r(#arten)), guete = boss and math.min(14, 11 + math.floor(w / 5)) or math.min(13, 4 + math.floor(w * 0.6))} end
    local function segen(topf) return {art = 'segen', segen = table.remove(topf, r(#topf))} end
    local topf = {}
    for i, s in ipairs(K.SEGEN) do topf[i] = s end
    if boss then return {ding(), ding(), segen(topf)} end
    if r() < 0.5 then return {ding(), {art = 'gold'}, segen(topf)} end
    return {ding(), segen(topf), segen(topf)}
end

function K.preis(stufe, held, w, art)
    return math.floor((20 + 12 * held) * (1 + 0.25 * (w - 1)) * K.STUFEN[stufe].gold * (art == 'ding' and 2.5 or 1.5) + 0.5)
end
function K.gold(stufe, held, w)
    return math.floor((20 + 12 * held) * (1 + 0.25 * (w - 1)) * K.STUFEN[stufe].gold * (w % 5 == 0 and 2 or 1))
end

function K.punkte_gegner(stufe, w, g)
    local p = 10 * (1 + 0.1 * (w - 1)) * K.STUFEN[stufe].punkte
    if g.boss then p = p * 15 elseif g.schatz then p = p * 8 end
    return math.floor(p + 0.5)
end
function K.punkte_welle(stufe, w, anzahl, sekunden)
    local s = K.STUFEN[stufe].punkte
    local soll = 20 + anzahl * 9 + (w % 5 == 0 and 40 or 0)
    return math.floor(25 * w * s + 0.5), math.floor(math.max(0, soll - sekunden) * (1 + 0.1 * w) * s + 0.5)
end

local function pruefziffer(e)
    local h = streu(('%s|%d|%d|%d|%s'):format(e.code, e.welle, e.punkte, e.stufe or 0, tostring(e.held):gsub('%s+', ' ')))
    local t = {}
    for i = 1, 4 do t[i] = ABC:sub(h % 32 + 1, h % 32 + 1); h = math.floor(h / 32) end
    return table.concat(t)
end
K.pruefziffer = pruefziffer

function K.karte(e, L)
    return table.concat({
        L.k_kopf,
        ('%s: %s (%s %d)'):format(L.k_held, e.held, L.k_stufe, e.stufe),
        ('%s: %d'):format(L.k_wellen, e.welle),
        ('%s: %d'):format(L.k_punkte, e.punkte),
        ('%s: %s'):format(L.k_code, e.code),
        ('%s: %s'):format(L.k_pruef, pruefziffer(e)),
    }, '\r\n')
end

function K.lies_karte(text)
    text = tostring(text or ''):gsub('\r', '\n')
    local e, da = {}, false
    for zeile in text:gmatch('[^\n]+') do
        local k, v = zeile:match('^[%s>%*]*([^:]+):%s*(.-)%s*$')
        if k then
            k = k:lower()
            if k == 'held' or k == 'hero' then
                e.held, e.stufe = v:match('^(.-)%s*%(%D*(%d+)%)$')
                e.stufe = tonumber(e.stufe); da = true
            elseif k:find('^geschaffte') or k:find('^waves') then e.welle = tonumber(v)
            elseif k == 'punkte' or k == 'points' then e.punkte = tonumber((v:gsub('[%.,]', '')))
            elseif k == 'code' then e.roh = v
            elseif k:find('^pr') or k == 'check' then e.ziffer = v:upper():gsub('O', '0'):gsub('[IL]', '1') end
        end
    end
    if not da or not e.roh then return nil end
    local c, warum = K.lies_code(e.roh)
    if not c then return nil, warum end
    e.code, e.saat, e.ort, e.schwierigkeit = c.code, c.saat, c.ort, c.stufe
    e.echt = e.held and e.stufe and e.welle and e.punkte and e.ziffer == pruefziffer(e) or false
    return e
end

function K.lies(text)
    local karte = K.lies_karte(text)
    if karte then return {code = karte.code, saat = karte.saat, ort = karte.ort, stufe = karte.schwierigkeit}, nil, karte end
    local c, warum = K.lies_code(text)
    if c then return c end
    for wort in tostring(text or ''):gmatch('[%w%-]+') do
        if #wort >= 8 and #wort <= 9 then
            local d = K.lies_code(wort)
            if d then return d end
        end
    end
    return nil, warum
end

return K
