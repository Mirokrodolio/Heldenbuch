local G = gear.game
local info = gear.files and gear.files.overlay and gear.files.overlay()
local um = info and info.saves
local S = {umgelenkt = um and true or false}

local function eintrag(slot)
    for _, s in ipairs(G.saves() or {}) do
        if s.slot == slot then return s end
    end
end

function S.wirklich(slot)
    local s = um and eintrag(slot)
    return s and s.mtime and s.size and s.size > 0 and math.abs(os.time() - s.mtime) <= 10 or false
end

if um then
    local plaetze, an
    local function dran()
        local best, alt
        for _, p in ipairs(plaetze) do
            local s = eintrag(p)
            local t = s and s.mtime or -1
            if not alt or t < alt then best, alt = p, t end
        end
        return best
    end
    local function lesen()
        local a = {}
        gear.emit('autosave.query', a)
        if type(a.slots) ~= 'table' then return false end
        an = a.enabled
        if not plaetze or #a.slots > 1 then
            plaetze = {}
            for i, p in ipairs(a.slots) do plaetze[i] = p end
            pcall(G.reserve_slots, plaetze)
        end
        return #plaetze > 0
    end
    gear.on('game.save_failed', function(slot)
        if not S.wirklich(slot) then return end
        gear.emit('ancaria.gespeichert', slot)
        if not lesen() or not an then return end
        local seins = false
        for _, p in ipairs(plaetze) do seins = seins or p == slot end
        if not seins then return end
        gear.emit('autosave.configure', {enabled = false})
        gear.after(0.5, function() gear.emit('autosave.configure', {enabled = true, slots = {dran()}}) end)
        print('Automatisch gespeichert: Platz ' .. slot)
    end)
    gear.task(function()
        gear.wait(2)
        if lesen() then gear.emit('autosave.configure', {slots = {dran()}, show_confirmation = false}) end
    end)
    print('Spielstaende dieser Welt: ' .. tostring(um))
end
return S
