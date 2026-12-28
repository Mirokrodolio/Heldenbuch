local W = gear.world
local FELD = 64 * W.TILE
local ORTE = {{98, 92}, {3, 98}}
local n = 0
return function(c)
    local h = W.hero()
    local x, y
    if h then x, y = h:position() end
    local o = ORTE[1]
    if x and math.abs(x / FELD - o[1]) < 4 and math.abs(y / FELD - o[2]) < 4 then o = ORTE[2] end
    n = (n + 1) % 64
    c:set_hp(1)
    c:teleport((o[1] * 64 + 56.5 + n % 8) * W.TILE, (o[2] * 64 + 56.5 + math.floor(n / 8)) * W.TILE, 0)
    return c:remove()
end
