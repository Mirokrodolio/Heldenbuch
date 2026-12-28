local KACHEL = gear.world.TILE
local S = {}
function S.nach(c, x, y, layer)
    if S.wacht then S.wacht('vor versetzen', c, x, y) end
    local ok, fehler = c:teleport(x, y, layer)
    if S.wacht then S.wacht('versetzt', c, x, y) end
    return ok, fehler
end

local ECKE, BREITE, nr = 6340, 52, 0
function S.weg(c)
    if S.wacht then S.wacht('vor wegnehmen', c) end
    for _ = 1, 4 do
        nr = (nr + 1) % (BREITE * BREITE)
        if c:teleport((ECKE + nr % BREITE + 0.5) * KACHEL, (ECKE + math.floor(nr / BREITE) + 0.5) * KACHEL, 0) then break end
    end
    c:remove()
    if S.wacht then S.wacht('weggenommen', c) end
end
return S
