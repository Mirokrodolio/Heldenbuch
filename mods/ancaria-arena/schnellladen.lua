local G, ui = gear.game, gear.ui
local RUF, TASTE = 'ancaria.schnellladen', 'f8'
local gerufen, gedrueckt, bild = -9, nil, nil
gear.on(RUF, function() gerufen, gedrueckt = gear.time(), nil end)

local function laden()
    if gear.time() - gerufen < 1 then return end
    gear.emit(RUF)
    gear.task(function()
        if G.save_pending() then gear.wait_until(function() return not G.save_pending() end, 10) end
        G.load(0)
    end)
end

local function regel() gear.input.remap(gear.mp.mode() == 'single' and {{from = TASTE, block = true, id = 'laden'}} or {}) end
regel(); gear.on('session.start', regel)
gear.input.on(function(id, unten, wiederholt) if id == 'laden' and unten and not wiederholt then laden() end end)

gear.on('frame', function()
    local t = gear.time()
    if gedrueckt and bild and t - bild > 0.2 then laden() elseif gedrueckt and t - gedrueckt > 3 then gedrueckt = nil end
    if ui.key_pressed(TASTE) and not gear.input.context() and gear.mp.mode() == 'single' then gedrueckt = t end
    bild = t
end)
