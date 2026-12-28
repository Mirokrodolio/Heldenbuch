local D, Z = require('daten'), require('wort')
local M = {}

local ARTEN = {}
for t in pairs(D.arten) do ARTEN[#ARTEN + 1] = t end
table.sort(ARTEN)
M.ARTEN = ARTEN

local kandidaten = {}
local function moegliche(typ, code, wild)
    local k = typ .. '|' .. code .. (wild and 'w' or '')
    local t = kandidaten[k]
    if t then return t end
    local a = D.arten[typ]
    local stufe = D.stufe[code] or math.floor((a[1] + a[2]) / 2)
    for weite = 1, 6 do
        t = {}
        for _, n in ipairs(ARTEN) do
            local b = D.arten[n]
            if n ~= typ then
                if wild then
                    if b[3] <= a[3] * 4 then t[#t + 1] = n end
                elseif b[1] - 4 * weite <= stufe and b[2] + 6 * weite >= stufe
                    and b[3] <= a[3] * (1.25 + 0.2 * weite) and b[3] >= a[3] * (0.75 - 0.1 * weite) then t[#t + 1] = n end
            end
        end
        if #t >= 8 then break end
    end
    kandidaten[k] = t
    return t
end

local merk, merk_wort = {}, nil
function M.gegner(wort, typ, code, wild)
    if not D.arten[typ] then return nil end
    code = code or 0
    if merk_wort ~= wort then merk, merk_wort = {}, wort end
    local k = typ .. '|' .. code .. (wild and 'w' or '')
    if not merk[k] then
        local t = moegliche(typ, code, wild)
        merk[k] = t[Z.wahl(('%s|gegner|%d|%d'):format(wort, code, typ), #t)] or typ
    end
    return merk[k]
end
function M.ausruestung(art, nr)
    local l = D.arten[art] and D.arten[art][4]
    return l and l[nr % #l + 1] or nil
end

local BEUTE = {5, 6, 8, 13, 17, 18, 19, 20, 21, 22, 23, 24}
local beute = {}
function M.beute(wort, typ, kategorie)
    local k = wort .. '|' .. typ
    local t = beute[k]
    if not t then
        t = {}
        local neu = Z.mischen(k .. '|beute', BEUTE)
        for i, v in ipairs(BEUTE) do t[v] = neu[i] end
        beute[k] = t
    end
    return t[kategorie] or kategorie
end

M.GUETE = {{-3, 'schlicht'}, {-1, 'einfach'}, {0, 'ueblich'}, {0, 'ueblich'}, {1, 'gut'}, {2, 'gut'}, {3, 'erlesen'}}
function M.haendler(wort, wer)
    local g = M.GUETE[Z.wahl(wort .. '|guete|' .. wer, #M.GUETE)]
    return g[1], g[2]
end
function M.ware(wort, wer, seite, nr, arten)
    local summe, g = 0, {}
    for i, a in ipairs(arten) do
        g[i] = math.max(1, a[2]) * ({0, 0.3, 1, 3, 6})[Z.wahl(('%s|laden|%s|%d|%d'):format(wort, wer, seite, a[1]), 5)]
        summe = summe + g[i]
    end
    if summe == 0 then return arten[Z.wahl(('%s|laden|%s|%d'):format(wort, wer, seite), #arten)][1] end
    local w = Z.zahl(('%s|ware|%s|%d|%d'):format(wort, wer, seite, nr)) / 4294967296 * summe
    for i, a in ipairs(arten) do w = w - g[i]; if w <= 0 and g[i] > 0 then return a[1] end end
    return arten[#arten][1]
end

function M.zeichen(wort, was)
    local t = {wort, was.wild and 'wild' or 'gerecht', was.gegner and 'g' or '', was.ware and 'w' or '', was.beute and 'b' or ''}
    if was.gegner then
        for _, code in ipairs{2, 12, 18, 25, 34, 51, 59} do for _, n in ipairs(ARTEN) do t[#t + 1] = M.gegner(wort, n, code, was.wild) end end
    end
    if was.beute then for _, k in ipairs(BEUTE) do t[#t + 1] = M.beute(wort, 38, k) end end
    return ('%04X'):format(math.floor(Z.zahl(table.concat(t, ',')) / 65536))
end
return M
