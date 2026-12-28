local H = {}
local D, W = gear.data, gear.world
local bit = bit
H.KACHEL = W.TILE

function H.textschluessel(name)
    local h = 0
    for i = 1, #name do
        local c = name:byte(i)
        if c >= 0x61 and c <= 0x7A then c = c - 0x20 end
        local s = (c + h * 113) % 4294967296
        if s >= 2147483648 then s = s - 4294967296 end
        local r = math.abs(s) % 999999991
        h = s < 0 and -r or r
    end
    return h % 2147483648
end

function H.benannter_text(name)
    local t = gear.text.get(H.textschluessel(name) + 2147483648)
    return t and (t:gsub('%s+$', '')) or nil
end

local deutsch_erkannt
function H.ist_deutsch()
    local wahl = gear.settings.get('sprache')
    if wahl == 'de' then return true elseif wahl == 'en' then return false end
    if deutsch_erkannt == nil then
        local id = D.object_types:find('ORC_WARRIOR.GRN')
        if not id then return true end
        deutsch_erkannt = D.object_types:display_name(id) == 'Orkkrieger'
    end
    return deutsch_erkannt
end

function H.region(kreatur)
    local r = kreatur and D.regions:of_creature(kreatur)
    if not r or r.name == '' then return nil end
    return H.benannter_text(r.name) or r.name
end

function H.kachel(x, y) return math.floor(x / H.KACHEL), math.floor(y / H.KACHEL) end

local function echter_name(n)
    if not n or n == '' or n:find('^Preis:') or n:find('^Price:') then return nil end
    return n
end

function H.typname(typ)
    return echter_name((D.object_types:display_name(typ))) or D.object_types:name(typ) or ('Nr. ' .. tostring(typ))
end

local umgekehrt = {}
function H.enum(tabelle, wert)
    local u = umgekehrt[tabelle]
    if not u then
        u = {}
        for k, v in pairs(W.ENUMS[tabelle] or {}) do u[v] = k end
        umgekehrt[tabelle] = u
    end
    return u[wert]
end

local SCHADEN = {ffffa0 = {'Physisch', 'physical'}, ffa0a0 = {'Feuer', 'fire'}, a0a0ff = {'Magie', 'magic'}, a0ffa0 = {'Gift', 'poison'}}
local function farbwort(farbe, zahl)
    local p = SCHADEN[farbe:lower()]
    return p and (' ' .. (H.ist_deutsch() and p[1] or p[2]) .. ' ' .. zahl) or zahl
end
function H.tooltip_zeilen(item_id)
    local text = tostring(gear.ui.item_tooltip_text(item_id) or '')
    local aus, name = {}, nil
    for zeile in (text .. '\n'):gmatch('(.-)\n') do
        zeile = zeile:gsub('\\w%x%x(%x%x%x%x%x%x)(%d+)', farbwort):gsub('\\w%x%x%x%x%x%x%x%x', '')
        local p = gear.fmt.plain(zeile, true)
        p = p and p:gsub('%s+', ' ')
        if name == nil then name = p and p:gsub('%s*%(%d+/%d+%)$', '') or '' end
        if p and p ~= '' then aus[#aus + 1] = p end
    end
    return aus, echter_name(name)
end

function H.lesbar(text)
    text = tostring(text or ''):gsub('\\w%x%x%x%x%x%x%x%x', ''):gsub('<n>', '\n')
    return gear.fmt.plain(text, true) or ''
end

function H.solo() return gear.mp.mode() == 'single' end

local UML = {['\195\132'] = 'a', ['\195\164'] = 'a', ['\195\150'] = 'o', ['\195\182'] = 'o', ['\195\156'] = 'u', ['\195\188'] = 'u', ['\195\159'] = 'ss', ['\195\169'] = 'e', ['\195\137'] = 'e'}
function H.falte(text)
    return (tostring(text or ''):gsub('\195[\128-\191]', UML):lower())
end

return H
