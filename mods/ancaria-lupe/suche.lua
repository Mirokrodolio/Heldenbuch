local H = require('spiel')
local S = {}
local D = gear.data
local HOECHSTENS = 60
local vorrat = {}

local function baue_kreaturen()
    local l, typen = {}, D.object_types
    for id = 1, typen:count() - 1 do
        if typen:kind(id) == 3 then
            local intern = typen:name(id)
            if intern then l[#l + 1] = {typ = id, name = H.typname(id), intern = intern} end
        end
    end
    return l
end

local function baue_items()
    local l, da, typen = {}, {}, D.object_types
    for _, d in ipairs(gear.lookup.search('item', '', 20000)) do
        l[#l + 1] = {typ = d.id, name = d.name, intern = d.internal}
        da[d.id] = true
    end
    for id = 1, typen:count() - 1 do
        local k = typen:kind(id)
        if not da[id] and k and k ~= 3 and k ~= 0 then
            local intern = typen:name(id)
            if intern and intern ~= '' then l[#l + 1] = {typ = id, name = intern, intern = H.enum('item_kind', k) or ''} end
        end
    end
    return l
end

local function baue_texte()
    local l = {}
    for id = 1, 40000 do
        local t = gear.text.get(id)
        t = t and H.lesbar(t)
        if t and t ~= '' then l[#l + 1] = {id = id, name = t, intern = ''} end
    end
    return l
end

local function baue_orte()
    local l = {}
    for _, o in ipairs(require('orte')) do
        l[#l + 1] = {ort = true, kx = o.x, ky = o.y, x = math.floor((o.x + 0.5) * H.KACHEL), y = math.floor((o.y + 0.5) * H.KACHEL), layer = 0,
            name = H.benannter_text(o.key) or o.key, intern = o.key}
    end
    table.sort(l, function(a, b) return H.falte(a.name) < H.falte(b.name) end)
    return l
end

local bauer = {kreaturen = baue_kreaturen, items = baue_items, texte = baue_texte, orte = baue_orte}

function S.alle(was)
    if not vorrat[was] then
        local l = bauer[was]()
        for _, e in ipairs(l) do e.falt = H.falte(e.name .. ' ' .. (e.intern or '')) end
        if #l == 0 then return l end
        vorrat[was] = l
    end
    return vorrat[was]
end

function S.finde(was, frage)
    frage = (frage or ''):gsub('^%s+', ''):gsub('%s+$', '')
    if frage == '' and was ~= 'orte' then return {}, 0 end
    local worte = {}
    for w in H.falte(frage):gmatch('%S+') do worte[#worte + 1] = w end
    local nummer = tonumber(frage)
    local erste, zweite, dritte, zahl = {}, {}, {}, 0
    for _, e in ipairs(S.alle(was)) do
        local passt = true
        if nummer and (e.typ == nummer or e.id == nummer) then
            erste[#erste + 1] = e
            zahl = zahl + 1
        else
            for _, w in ipairs(worte) do if not e.falt:find(w, 1, true) then passt = false break end end
            if passt then
                zahl = zahl + 1
                local ziel = (worte[1] and e.falt:sub(1, #worte[1]) == worte[1]) and zweite or dritte
                if #ziel < HOECHSTENS then ziel[#ziel + 1] = e end
            end
        end
    end
    if was == 'texte' and zahl == 0 and frage:find('^[%w_]+$') then
        local t = H.lesbar(H.benannter_text(frage))
        if t ~= '' then erste[1] = {schluessel = frage, name = t, intern = frage}; zahl = 1 end
    end
    local aus = {}
    for _, teil in ipairs({erste, zweite, dritte}) do
        for _, e in ipairs(teil) do if #aus < HOECHSTENS then aus[#aus + 1] = e end end
    end
    return aus, zahl
end

return S
