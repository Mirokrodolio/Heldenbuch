local M = {}
local bit = bit
local byte, char, sub = string.byte, string.char, string.sub

M.MAX_TEXT = 4000
M.MAX_CODE = 420
M.MAX_NAME = 24
M.MAX_SPRUCH = 80
M.PLAETZE = {0, 1, 2, 3, 4, 5, 12, 13, 14, 15, 16, 17}

local ALPHABET = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'
local WERT = {}
for i = 1, 32 do WERT[byte(ALPHABET, i)] = i - 1 end

function M.zeichen(s)
    local out, i, n = {}, 1, #s
    while i <= n do
        local a = byte(s, i)
        local laenge, w, kleinst
        if a < 0x80 then laenge, w, kleinst = 1, a, 0
        elseif a >= 0xC2 and a <= 0xDF then laenge, w, kleinst = 2, a - 0xC0, 0x80
        elseif a >= 0xE0 and a <= 0xEF then laenge, w, kleinst = 3, a - 0xE0, 0x800
        else return nil end
        if i + laenge - 1 > n then return nil end
        for k = 1, laenge - 1 do
            local b = byte(s, i + k)
            if b < 0x80 or b > 0xBF then return nil end
            w = w * 64 + b - 0x80
        end
        if w < kleinst or w >= 0xD800 and w <= 0xDFFF then return nil end
        out[#out + 1] = {w, sub(s, i, i + laenge - 1)}
        i = i + laenge
    end
    return out
end

local EXTRA = {[0x2013] = true, [0x2014] = true, [0x2018] = true, [0x2019] = true, [0x201A] = true, [0x201C] = true, [0x201D] = true, [0x201E] = true,
    [0x2026] = true, [0x20AC] = true, [0x0152] = true, [0x0153] = true, [0x0160] = true, [0x0161] = true, [0x017D] = true, [0x017E] = true, [0x0178] = true}
local VERBOTEN = {}
for c in ('<>{}[]\\|`$%~^'):gmatch('.') do VERBOTEN[byte(c)] = true end

local function erlaubt(w)
    if w < 0x20 or w == 0x7F or w >= 0x80 and w < 0xA1 or w == 0xAD then return false end
    if w < 0x7F then return not VERBOTEN[w] end
    return w <= 0xFF or EXTRA[w] == true
end

function M.text_ok(s, laengstens, leer_ok)
    local z = type(s) == 'string' and #s <= laengstens * 3 and M.zeichen(s)
    if not z or #z > laengstens then return nil end
    local sichtbar = false
    for _, e in ipairs(z) do
        if not erlaubt(e[1]) then return nil end
        if e[1] ~= 0x20 then sichtbar = true end
    end
    if not sichtbar and not leer_ok then return nil end
    if s:find('^ ') or s:find(' $') or s:find('   ') then return nil end
    return s
end

function M.saeubern(s, laengstens)
    local z = M.zeichen(tostring(s or ''))
    if not z then return '' end
    local out, n, luecke = {}, 0, false
    for _, e in ipairs(z) do
        if e[1] == 0x20 or e[1] == 9 or e[1] == 10 or e[1] == 13 or e[1] == 0xA0 then
            luecke = n > 0
        elseif erlaubt(e[1]) and n + (luecke and 1 or 0) < laengstens then
            if luecke then out[#out + 1] = ' '; n = n + 1; luecke = false end
            out[#out + 1] = e[2]; n = n + 1
        end
    end
    return (table.concat(out):gsub(' +$', ''))
end

local tafel = {}
for i = 0, 255 do
    local c = i
    for _ = 1, 8 do c = bit.band(c, 1) == 1 and bit.bxor(bit.rshift(c, 1), 0xEDB88320) or bit.rshift(c, 1) end
    tafel[i] = c
end
function M.crc(s)
    local c = -1
    for i = 1, #s do c = bit.bxor(tafel[bit.band(bit.bxor(c, byte(s, i)), 255)], bit.rshift(c, 8)) end
    c = bit.bnot(c)
    return char(bit.band(c, 255), bit.band(bit.rshift(c, 8), 255), bit.band(bit.rshift(c, 16), 255), bit.band(bit.rshift(c, 24), 255))
end

function M.b32(s)
    local out, wert, bits = {}, 0, 0
    for i = 1, #s do
        wert = wert * 256 + byte(s, i); bits = bits + 8
        while bits >= 5 do
            bits = bits - 5
            local teiler = 2 ^ bits
            local d = math.floor(wert / teiler)
            wert = wert - d * teiler
            out[#out + 1] = sub(ALPHABET, d + 1, d + 1)
        end
    end
    if bits > 0 then local d = wert * 2 ^ (5 - bits); out[#out + 1] = sub(ALPHABET, d + 1, d + 1) end
    return table.concat(out)
end
function M.b32_zurueck(s)
    local out, wert, bits = {}, 0, 0
    for i = 1, #s do
        local d = WERT[byte(s, i)]
        if not d then return nil end
        wert = wert * 32 + d; bits = bits + 5
        if bits >= 8 then
            bits = bits - 8
            local teiler = 2 ^ bits
            local b = math.floor(wert / teiler)
            wert = wert - b * teiler
            out[#out + 1] = char(b)
        end
    end
    if wert ~= 0 then return nil end
    return table.concat(out)
end

local function u16(n) return char(n % 256, math.floor(n / 256)) end
local function kette(s) return char(#s) .. s end
local function klammer(roh) return '[SCHATTEN1-' .. M.b32(roh .. M.crc(roh)) .. ']' end

function M.packen(d)
    local maske, werte = 0, {}
    for i, platz in ipairs(M.PLAETZE) do
        local typ = d.teile[platz]
        if typ then maske = maske + 2 ^ (i - 1); werte[#werte + 1] = u16(typ) end
    end
    return klammer(char(1, d.klasse, d.stufe, d.stil, d.farbe) .. u16(maske) .. table.concat(werte) .. kette(d.name) .. kette(d.spruch))
end

function M.packen_antwort(a)
    return klammer(char(2, a.sieg and 1 or 2) .. u16(a.sekunden) .. char(a.klasse, a.stufe, a.schatten_klasse, a.schatten_stufe) .. kette(a.name) .. kette(a.schatten))
end

local function leser(s)
    local p = 1
    local r = {}
    function r.b() local v = byte(s, p); p = p + 1; return v or error('kurz', 0) end
    function r.w() local a, b = r.b(), r.b(); return a + b * 256 end
    function r.s() local n = r.b(); if p + n - 1 > #s then error('kurz', 0) end; local t = sub(s, p, p + n - 1); p = p + n; return t end
    function r.ende() return p == #s + 1 end
    return r
end
local function bereich(v, a, b) if v < a or v > b then error('werte', 0) end return v end
local function name_ok(s) return M.text_ok(s, M.MAX_NAME) or error('werte', 0) end

local function lesen(roh)
    local r = leser(roh)
    local art = r.b()
    if art == 1 then
        local d = {art = 'schatten', klasse = bereich(r.b(), 1, 9), stufe = bereich(r.b(), 1, 250), stil = bereich(r.b(), 1, 3), farbe = bereich(r.b(), 1, 6), teile = {}}
        local maske = r.w()
        for _, platz in ipairs(M.PLAETZE) do
            if maske % 2 == 1 then d.teile[platz] = bereich(r.w(), 1, 9000) end
            maske = math.floor(maske / 2)
        end
        if maske ~= 0 then error('werte', 0) end
        d.name = name_ok(r.s())
        d.spruch = M.text_ok(r.s(), M.MAX_SPRUCH, true) or error('werte', 0)
        if not r.ende() then error('werte', 0) end
        return d
    elseif art == 2 then
        local d = {art = 'antwort', sieg = bereich(r.b(), 1, 2) == 1, sekunden = bereich(r.w(), 0, 7200), klasse = bereich(r.b(), 1, 9), stufe = bereich(r.b(), 1, 255),
            schatten_klasse = bereich(r.b(), 1, 9), schatten_stufe = bereich(r.b(), 1, 250)}
        d.name, d.schatten = name_ok(r.s()), name_ok(r.s())
        if not r.ende() then error('werte', 0) end
        return d
    end
    error('neuer', 0)
end

local function auspacken(text, version, ende)
    if version ~= '1' then return nil, 'neuer' end
    local zu = text:find(']', ende, true)
    if not zu or zu - ende > M.MAX_CODE * 2 then return nil, 'kaputt' end
    local code = text:sub(ende + 1, zu - 1):gsub('[%s>\128-\255]', ''):upper()
    if #code < 16 or #code > M.MAX_CODE or code:find('[^A-Z2-7]') then return nil, 'kaputt' end
    local roh = M.b32_zurueck(code)
    if not roh or #roh < 12 or M.crc(roh:sub(1, -5)) ~= roh:sub(-4) then return nil, 'kaputt' end
    local ok, d = pcall(lesen, roh:sub(1, -5))
    if not ok then return nil, (d == 'neuer' or d == 'werte') and d or 'kaputt' end
    return d
end

function M.entpacken(text)
    if type(text) ~= 'string' or not text:find('%S') then return nil, 'leer' end
    if #text > M.MAX_TEXT then return nil, 'lang' end
    local gross, ab, grund = text:upper(), 1, nil
    while true do
        local kopf, ende, version = gross:find('%[%s*SCHATTEN(%d+)%s*%-', ab)
        if not kopf then return nil, grund or 'kein' end
        local d, g = auspacken(text, version, ende)
        if d then return d end
        grund, ab = grund or g, ende + 1
    end
end

return M
