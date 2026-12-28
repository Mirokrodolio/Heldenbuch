local D = gear.data
local K = {}
local FIGUR = {[3] = 1, [14] = 1, [12] = 2, [7] = 2, [15] = 2, [4] = 3, [6] = 4}
local GEGNER = {[8] = 1, [5] = 2, [6] = 3, [9] = 4, [2] = 5, [13] = 5, [10] = 6, [11] = 6, [7] = 7}
local VORN = {
    figur = {692, 688, 317, 696, 318, 652, 657, 640, 646, 665, 672, 677, 310, 691, 257, 297, 689, 78, 82, 312, 311, 216, 239, 242, 171, 176, 321, 322, 699, 83},
    gegner = {38, 37, 512, 260, 313, 32, 33, 36, 41, 76, 69, 55, 68, 48, 262, 536, 46, 51, 53, 256, 52, 185},
}
local UML = {['\195\132'] = 'a', ['\195\164'] = 'a', ['\195\150'] = 'o', ['\195\182'] = 'o', ['\195\156'] = 'u', ['\195\188'] = 'u', ['\195\159'] = 'ss', ['\195\169'] = 'e', ['\195\137'] = 'e'}
local function falte(t) return (tostring(t or ''):gsub('\195[\128-\191]', UML):lower():gsub('kombo', 'combo')) end

local alle, nach = nil, {}
local function bild(id) return gear.vfs.exists('bilder/' .. id .. '.jpg') and ('bilder/' .. id .. '.jpg') or nil end
local function lies()
    if alle then return alle end
    local l, t, c = {}, D.object_types, D.creature_types
    for i = 1, c:count() - 1 do
        local r = c:get(i)
        local id, art = r and r:u32(0), r and r:u8(4)
        local name = id and id > 9 and t:kind(id) == 3 and t:display_name(id)
        if name and name:match('%S') and not name:find('^%+%+%+') then
            local e = {id = id, name = name, art = art, falt = falte(name), bild = bild(id)}
            l[#l + 1] = e
            nach[id] = e
        end
    end
    if #l > 0 then alle = l end
    return l
end

function K.einer(id) lies(); return nach[id] end
function K.name(id) local e = K.einer(id); return e and e.name or D.object_types:label(id) end

function K.finde(art, frage)
    local rang, vorn, l, worte = art == 'gegner' and GEGNER or FIGUR, {}, {}, {}
    for i, id in ipairs(VORN[art == 'gegner' and 'gegner' or 'figur']) do vorn[id] = i end
    for w in falte(frage):gmatch('%S+') do worte[#worte + 1] = w end
    for _, e in ipairs(lies()) do
        local passt = true
        for _, w in ipairs(worte) do if not e.falt:find(w, 1, true) then passt = false break end end
        if passt then
            local p = (vorn[e.id] or 1000 * (rang[e.art] or 9)) + (e.bild and 0 or 100000)
            if worte[1] and e.falt:sub(1, #worte[1]) ~= worte[1] then p = p + 50000 end
            l[#l + 1] = {e = e, p = p}
        end
    end
    table.sort(l, function(a, b) if a.p ~= b.p then return a.p < b.p end if a.e.falt ~= b.e.falt then return a.e.falt < b.e.falt end return a.e.id < b.e.id end)
    for i, x in ipairs(l) do l[i] = x.e end
    return l
end
return K
