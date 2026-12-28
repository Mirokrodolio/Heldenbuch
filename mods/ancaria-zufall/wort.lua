local band, bxor, rshift, tobit = bit.band, bit.bxor, bit.rshift, bit.tobit
local M = {}

local function mal(a, b)
    local ah, al = band(rshift(a, 16), 0xffff), band(a, 0xffff)
    local bh, bl = band(rshift(b, 16), 0xffff), band(b, 0xffff)
    return tobit(al * bl + band(ah * bl + al * bh, 0xffff) * 65536)
end
function M.zahl(text)
    local h = tobit(0x811c9dc5)
    for i = 1, #text do h = mal(bxor(h, text:byte(i)), 0x01000193) end
    h = bxor(h, rshift(h, 16)); h = mal(h, 0x85ebca6b)
    h = bxor(h, rshift(h, 13)); h = mal(h, 0xc2b2ae35)
    h = bxor(h, rshift(h, 16))
    return h % 4294967296
end
function M.wahl(text, n) return math.floor(M.zahl(text) / 4294967296 * n) + 1 end
function M.mischen(text, liste)
    local t = {}
    for i, v in ipairs(liste) do t[i] = v end
    for i = #t, 2, -1 do local j = M.wahl(text .. '#' .. i, i); t[i], t[j] = t[j], t[i] end
    return t
end

local UML = {['ä'] = 'AE', ['ö'] = 'OE', ['ü'] = 'UE', ['Ä'] = 'AE', ['Ö'] = 'OE', ['Ü'] = 'UE', ['ß'] = 'SS'}
function M.sauber(s)
    s = tostring(s or ''):gsub('[\195][\132\150\156\159\164\182\188]', UML):upper()
    s = s:gsub('[%s_%.,;/]+', '-'):gsub('[^A-Z0-9%-]', ''):gsub('%-+', '-'):gsub('^%-', ''):gsub('%-$', '')
    s = s:gsub('^([A-Z]+)(%d+)$', '%1-%2')
    return (s:sub(1, 24):gsub('%-$', ''))
end

local ANFANG = {'WOLFS', 'NEBEL', 'DRACHEN', 'RABEN', 'FEUER', 'SILBER', 'STURM', 'SCHATTEN', 'EIS', 'GOLD', 'KNOCHEN', 'STERNEN', 'DORNEN', 'EISEN', 'HEXEN', 'RUNEN', 'ASCHEN', 'KRISTALL', 'DONNER', 'WINTER', 'KOENIGS', 'GEISTER', 'GREIFEN', 'SALZ'}
local ENDE = {'MOND', 'KRONE', 'TOR', 'KLINGE', 'HERZ', 'TURM', 'PFAD', 'WACHT', 'STEIN', 'LIED', 'AUGE', 'GRAB', 'SCHILD', 'FLUG', 'WALD', 'BRUNNEN', 'HAMMER', 'BERG', 'FURT', 'KRALLE'}
local ANFANG_EN = {'WOLF', 'MIST', 'DRAGON', 'RAVEN', 'FIRE', 'SILVER', 'STORM', 'SHADOW', 'ICE', 'GOLD', 'BONE', 'STAR', 'THORN', 'IRON', 'WITCH', 'RUNE', 'ASH', 'CRYSTAL', 'THUNDER', 'WINTER', 'KING', 'GHOST', 'GRIFFIN', 'SALT'}
local ENDE_EN = {'MOON', 'CROWN', 'GATE', 'BLADE', 'HEART', 'TOWER', 'PATH', 'WATCH', 'STONE', 'SONG', 'EYE', 'GRAVE', 'SHIELD', 'FLIGHT', 'WOOD', 'WELL', 'HAMMER', 'PEAK', 'FORD', 'CLAW'}
local wurf = 0
function M.wuerfeln(deutsch)
    wurf = wurf + 1
    local q = ('%d|%.6f|%.6f|%d'):format(os.time(), os.clock(), gear.time(), wurf)
    local a, e = deutsch and ANFANG or ANFANG_EN, deutsch and ENDE or ENDE_EN
    return a[M.wahl('a' .. q, #a)] .. e[M.wahl('e' .. q, #e)] .. '-' .. (M.wahl('z' .. q, 90) + 9)
end

function M.kalenderwoche(zeit)
    local t = os.date('*t', zeit)
    local wt = (t.wday + 5) % 7
    local do_ = os.date('*t', os.time({year = t.year, month = t.month, day = t.day - wt + 3, hour = 12}))
    return do_.year, math.floor((do_.yday - 1) / 7) + 1
end
function M.woche(zeit)
    local j, w = M.kalenderwoche(zeit or os.time())
    local s = ('%04d-%02d'):format(j, w)
    return ANFANG[M.wahl('woche-a ' .. s, #ANFANG)] .. ENDE[M.wahl('woche-e ' .. s, #ENDE)] .. ('-%02d'):format(w), s, w, j
end
return M
