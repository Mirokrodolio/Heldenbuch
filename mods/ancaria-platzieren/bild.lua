local W = gear.world
local B = {a = 0.89443}
function B.messen(mx, z)
    local h = W.hero()
    local ruht = mx == B.mx
    B.mx = mx
    if not h or not z or not ruht then return end
    local x, y = h:position()
    local u = (z.x - x) - (z.y - y)
    if math.abs(u) < 150 or math.abs(mx - 512) < 60 then return end
    local a = (mx - 512) / u
    if a > 0.1 and a < 5 then B.a = math.abs(a - B.a) > 0.08 and a or B.a + (a - B.a) * 0.4 end
end
function B.punkt(x, y)
    local h = W.hero()
    if not h then return end
    local hx, hy = h:position()
    local dx, dy = x - hx, y - hy
    return 512 + B.a * (dx - dy), 384 + B.a * (18 + (dx + dy) / 2)
end
return B
