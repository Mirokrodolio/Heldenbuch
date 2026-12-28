local K = {}
local W, S = gear.world, gear.script
local TEXTE = require 'texte'
local OBEN = 0x80000000

K.ERSTE, K.ANZAHL = 7300, 6
K.HELDEN = {'seraphim', 'gladiator', 'magician', 'darkelve', 'elve', 'vampirelady', 'zwerg', 'daemonin'}
K.ORTE = {{3357, 2541}, {3206, 2589}, {3223, 2591}, {3300, 2618}, {3350, 2524}, {3316, 2594}, {3213, 2588}, {3296, 2484}}

local schluessel = {}
for id, t in pairs(TEXTE) do schluessel[t.name] = id end
function K.textnummer(name) return schluessel[name] + OBEN end
function K.text(name) return (TEXTE[schluessel[name]][K.sprache() or 'de']:gsub('<n>', '\n')) end

K.ANKUNFT = {{3354, 2539}, {3216, 2591}, {3225, 2599}, {3306, 2612}, {3352, 2528}, {3328, 2599}, {3216, 2591}, {3292, 2502}}

for _, h in ipairs(K.HELDEN) do gear.save('defpos_' .. h .. '.txt', 'leer') end

local gesetzt, spielsprache
function K.frage_spiel()
    if spielsprache then return end
    local t = gear.data.object_types
    local id = t:find('ORC_WARRIOR.GRN')
    local name = id and t:display_name(id)
    if name then spielsprache = name == 'Orkkrieger' and 'de' or 'en' end
end
function K.sprache()
    local w = gear.settings.get('sprache')
    if w == 'de' or w == 'en' then return w end
    return spielsprache
end
function K.texte()
    local s = K.sprache()
    if not s then return false end
    local en = s == 'en' and 1 or 0
    if S.var('gl_en') and S.var('gl_en') ~= en then S.set_var('gl_en', en) end
    if s == gesetzt then return true end
    for id, t in pairs(TEXTE) do if not t.lang then gear.text.set(id + OBEN, t[s]) end end
    gesetzt = s
    return true
end

function K.kapitel(i)
    local q = S.quest_state(K.ERSTE + i - 1)
    if not q then return 'aus' end
    local b = q.bits
    if b % 4 >= 2 then return 'fertig' end
    if b % 8 >= 4 then return 'laeuft' end
    return b % 2 == 1 and 'bereit' or 'neu'
end
function K.stand()
    local s = {fertig = 0, kapitel = nil, laeuft = false, ziel = S.var('gl_ziel') or 0, gnade = S.var('gl_gnade') or 0, woelfe = S.var('gl_wolf') or 0, lied = S.var('gl_lied') or 0, kantor = (S.var('gl_seite') or 0) >= 4 or (S.var('gl_lied') or 0) > 0, laeuter = S.var('gl_laeuter') or 0}
    for i = 1, K.ANZAHL do
        local z = K.kapitel(i)
        if z == 'aus' then return nil end
        if z == 'fertig' then s.fertig = i elseif not s.kapitel then s.kapitel, s.laeuft = i, z == 'laeuft' end
    end
    if s.ziel == 0 then s.ziel = 1 end
    return s
end

local fremd
function K.verdraengt()
    if fremd == nil then
        fremd = false
        for _, h in ipairs(K.HELDEN) do
            local weg = gear.files.resolve('bin\\TYPE_NPC_' .. h:upper() .. '\\FunkCode.bin')
            if not weg:lower():find('sacredgear-native', 1, true) then fremd = weg:match('[mM][oO][dD][sS][\\/]([^\\/]+)') or '?' break end
        end
    end
    return fremd or nil
end

K.GEDULD = 16
function K.verloren(z, da)
    local h = W.hero()
    local x, y, l = h:position()
    if da or #W.creatures_near(x, y, 1500, {layer = l, limit = 5}) < 3 then z.n = 0 return false end
    z.n = (z.n or 0) + 1
    if z.n < K.GEDULD then return false end
    z.n = 0
    return true
end

local ohne = {}
local function magda_fehlt()
    local h, o = W.hero(), K.ORTE[1]
    return K.verloren(ohne, h:distance((o[1] + 0.5) * W.TILE, (o[2] + 0.5) * W.TILE) > 700 or K.figur('GL_MAGDA', 1500) ~= nil)
end

function K.einrichten()
    if not W.hero() or not W.can_change() then return false end
    if K.kapitel(1) == 'bereit' and magda_fehlt() then print('Magda fehlte und kommt nach'); S.call('QIS_OnSetUp7300') end
    if K.kapitel(1) ~= 'neu' then return true end
    local ok, warum = S.call('gl_einrichten')
    if not ok then print('Einrichten ging nicht: ' .. tostring(warum)) end
    return true
end

function K.reise()
    local h, s = W.hero(), K.stand()
    if not h or not s or not s.kapitel or not W.can_change() then return nil, 'ging' end
    if h:is_dead() then return nil, 'tot' end
    if h:in_combat() then return nil, 'kampf' end
    local o = K.ANKUNFT[s.ziel] or K.ANKUNFT[1]
    local ok = h:teleport((o[1] + 0.5) * W.TILE, (o[2] + 0.5) * W.TILE, 0)
    if not ok then return nil, 'ging' end
    return true
end

function K.figur(name, weite)
    local h = W.hero()
    if not h or not schluessel[name] then return nil end
    local x, y, l = h:position()
    local n = schluessel[name] + OBEN
    for _, c in ipairs(W.creatures_near(x, y, weite or 2500, {layer = l, limit = 250})) do
        if c:name_text() == n and not c:is_dead() then return c end
    end
end

return K
