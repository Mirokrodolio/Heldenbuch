local K = require('kern')
local W = gear.world
local H = {}

H.NAH, H.FERN, H.ZAUBER = 1, 2, 3
H.FARBEN = {
    {ton = 0x34343e, licht = 0x8070B0, css = '#4a4a58'},
    {ton = 0x7a2824, licht = 0xFF3018, css = '#a0302a'},
    {ton = 0x305088, licht = 0x50B0FF, css = '#3a68b0'},
    {ton = 0x2c6634, licht = 0x50E040, css = '#3a8a44'},
    {ton = 0x5a2f80, licht = 0xB050FF, css = '#7a3eb0'},
    {ton = 0x7c5c22, licht = 0xFFB030, css = '#c08a30'},
}

local ART = {[0] = {[17] = true}, [1] = {[6] = true}, [2] = {[19] = true}, [3] = {[18] = true}, [4] = {[24] = true}, [5] = {[22] = true},
    [12] = {[5] = true, [13] = true}, [13] = {[5] = true, [13] = true}, [14] = {[33] = true}, [15] = {[21] = true}, [16] = {[23] = true}, [17] = {[25] = true}}

local typen = gear.data.object_types
local function typname(typ)
    local ok, n = pcall(typen.name, typen, typ)
    return ok and type(n) == 'string' and n:upper() or ''
end
function H.teil_ok(platz, typ)
    if typ >= 6150 and typ <= 6199 then return false end
    local ok, art = pcall(typen.kind, typen, typ)
    if not ok or not art or not (ART[platz] and ART[platz][art]) then return false end
    local n = typname(typ)
    return n ~= '' and not n:find('ARROW') and not n:find('TORCH') and not n:find('DOLL')
end

local MUSTER = {
    {'gewehr', {'PISTOL', 'MUSKET', 'BFG'}}, {'bogen', {'BOW', 'SCHLEUDER'}}, {'faust', {'GLAD_GLOVES', 'SCHLAGRING'}},
    {'stab', {'STAFF', 'MAGIERSTAB', 'WAND'}},
    {'stange', {'LANZE', 'SPEAR', 'PIKE', 'PARTISANE', 'HELLEBARDE', 'DREIZACK', 'ZWEILILIEN', 'DSCHADRA', 'SCYTHE', 'BORONSICHEL', 'WINDWEAVER'}},
    {'axt', {'AXE', 'AXT', 'SKRAJA'}}, {'hammer', {'HAMMER', 'KOLBEN', 'KEULE', 'FLEGEL', 'MORGENSTERN', 'MACE', 'CLUB', 'OCHSENHERDE', 'OGERSCHELLE', 'GRANIT'}},
    {'dolch', {'DAGGER', 'DOLCH', 'KNIFE', 'MESSER', 'BASILISK'}}, {'schwert', {'SWORD', 'SCHWERT', 'SABLE', 'KAMM', 'KUSLIKER', 'NACHTWIND', 'ORCHIDEE', 'AMAZONEN'}},
}
function H.gattung(typ)
    local ok, art = pcall(typen.kind, typen, typ)
    if not ok or art == 33 then return ok and 'gewehr' or nil end
    if art ~= 5 then return nil end
    local n = typname(typ)
    for _, m in ipairs(MUSTER) do for _, w in ipairs(m[2]) do if n:find(w, 1, true) then return m[1] end end end
    return 'klinge'
end
function H.waffe(teile)
    for _, platz in ipairs({13, 12, 14}) do
        local typ = teile[platz]
        local g = typ and H.gattung(typ)
        if g then return typ, platz, g end
    end
end
function H.ist_fern(g) return g == 'bogen' or g == 'gewehr' end

local NAHWAFFE = {1851, 1722, 1715, 1862, 1851, 1872, 1872, 1846, 3123}
function H.ersatz(klasse, stil)
    if stil == H.FERN then return klasse == 8 and 1849 or 1743 end
    if stil == H.ZAUBER then return 1715 end
    return NAHWAFFE[klasse]
end

function H.stil(klasse, teile)
    local _, _, g = H.waffe(teile)
    if H.ist_fern(g) then return H.FERN end
    if klasse == 3 or g == 'stab' and (klasse == 4 or klasse == 5) then return H.ZAUBER end
    return H.NAH
end

function H.ausruestung(d)
    local teile = {}
    for platz, typ in pairs(d.teile) do if H.teil_ok(platz, typ) then teile[platz] = typ end end
    local _, _, g = H.waffe(teile)
    if d.stil == H.FERN and not H.ist_fern(g) or d.stil == H.ZAUBER and g ~= 'stab' or d.stil == H.NAH and (not g or H.ist_fern(g)) then
        teile[12], teile[13], teile[14] = H.ersatz(d.klasse, d.stil), nil, nil
        g = H.gattung(teile[12])
    end
    if d.stil == H.ZAUBER then
        for platz in pairs(teile) do if platz < 12 or platz > 14 then teile[platz] = nil end end
    end
    return teile, g
end

local HOCH = {[0x80] = '€', [0x82] = '‚', [0x84] = '„', [0x85] = '…', [0x8A] = 'Š', [0x8C] = 'Œ', [0x8E] = 'Ž', [0x91] = '‘', [0x92] = '’', [0x93] = '“',
    [0x94] = '”', [0x96] = '–', [0x97] = '—', [0x9A] = 'š', [0x9C] = 'œ', [0x9E] = 'ž', [0x9F] = 'Ÿ'}
function H.utf8(s)
    s = tostring(s or '')
    if K.zeichen(s) then return s end
    return (s:gsub('[\128-\255]', function(c)
        local b = c:byte()
        if b < 0xA0 then return HOCH[b] or '' end
        return b < 0xC0 and '\194' .. c or '\195' .. string.char(b - 64)
    end))
end

function H.lesen()
    local h = W.hero()
    local typ = h and h:exists() and h:type()
    if not typ or typ < 1 or typ > 9 then return nil end
    if typ == 7 then typ = 6 end
    local d = {art = 'schatten', klasse = typ, stufe = math.max(1, math.min(250, h:level() or 1)), teile = {}, farbe = 1, spruch = ''}
    d.name = K.saeubern(H.utf8(h:name()), K.MAX_NAME)
    for _, e in ipairs(h:equipment() or {}) do
        if ART[e.slot] and H.teil_ok(e.slot, e.item.type) then d.teile[e.slot] = e.item.type end
    end
    d.stil = H.stil(d.klasse, d.teile)
    return d
end

function H.portraet(klasse)
    local ok, id = pcall(gear.party.class_portrait, klasse)
    return ok and type(id) == 'number' and id or nil
end

return H
