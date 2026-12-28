local K, H, X, D = require('kern'), require('held'), require('texte'), require('kampf')
local ui = gear.ui
local A = {}

local PFEILE = {'↑', '↗', '→', '↘', '↓', '↙', '←', '↖'}
local function richtung(hx, hy, x, y)
    local dx, dy = x - hx, y - hy
    local bx, by = dx - dy, (dx + dy) / 2
    local w = math.atan2(bx, -by)
    return math.floor(w / (math.pi / 4) + 0.5) % 8 + 1
end
A.richtung = richtung

local function kasten(x, y, w, h)
    ui.rect(x, y, w, h, 0xC80C0A10)
    ui.frame(x, y, w, h, 0xFF8C7440)
end

local function warte(d, l, t, r)
    local h = gear.world.hero()
    local hx, hy = h:position()
    local x, y = d.x, d.y
    if not hx or not x then return end
    local schritte = math.max(1, math.floor((d.abstand or 0) / 40))
    local ri = richtung(hx, hy, x, y)
    local nah = (d.abstand or 0) < 760
    local titel = X.L.schatten_von:format(d.daten.name)
    ui.group('warte', titel .. schritte .. '/' .. ri .. tostring(nah) .. l .. t .. r, function()
        local w, hoch = 380, 58
        local px, py = (l + r) / 2 - w / 2, t + 12
        kasten(px, py, w, hoch)
        ui.text(PFEILE[ri], px + 8, py + 2, {size = 38, bold = true, face = 'Segoe UI Symbol', color = 0xFFFFD780, width = 54, height = hoch - 4, align = 'center', valign = 'middle'})
        ui.text(gear.fmt.fit_width(titel, 300, 16), px + 70, py + 9, {size = 16, bold = true, color = 0xFFF0C860})
        ui.text(nah and X.L.wartet_nah or X.L.wartet:format(schritte, X.L.richtungen[ri]), px + 70, py + 32, {size = 14, color = 0xFFE8E0D0})
    end)
end

local function zerteilen(s, laengstens)
    local out, n = {}, 0
    for _, z in ipairs(K.zeichen(s) or {}) do
        if z[1] == 0x20 then n = 0 elseif n >= laengstens then out[#out + 1] = ' '; n = 1 else n = n + 1 end
        out[#out + 1] = z[2]
    end
    return table.concat(out)
end

local function kampf(d, l, t, r)
    local teil = math.max(0, math.min(1, (d.c:hp() or 0) / math.max(1, d.max)))
    local seit = gear.clock.game() - d.start
    local spruch = d.daten.spruch ~= '' and seit < 7
    local zeit = X.dauer(math.floor(seit))
    ui.group('kampf', math.floor(teil * 400) .. '/' .. zeit .. tostring(spruch) .. l .. t .. r, function()
        local w, hoch = 420, 50
        local px, py = (l + r) / 2 - w / 2, t + 12
        kasten(px, py, w, hoch)
        ui.text(gear.fmt.fit_width(X.L.schatten_von:format(d.daten.name), 330, 16), px + 12, py + 6, {size = 16, bold = true, color = 0xFFF0C860})
        ui.text(zeit, px + 12, py + 6, {size = 15, color = 0xFFE8E0D0, width = w - 24, align = 'right'})
        ui.rect(px + 12, py + 31, w - 24, 10, 0xFF1A1014)
        local f = H.FARBEN[d.daten.farbe] or H.FARBEN[1]
        if teil > 0 then ui.rect(px + 12, py + 31, (w - 24) * teil, 10, 0xFF000000 + (d.daten.farbe == 1 and 0x9080C0 or f.licht)) end
        ui.frame(px + 12, py + 31, w - 24, 10, 0xFF6E5E3A)
        if spruch then
            local zeilen = ui.text_wrap(zerteilen('„' .. d.daten.spruch .. '“', 24), w - 24, {size = 16, italic = true})
            local bh = #zeilen * 22 + 12
            ui.rect(px, py + hoch + 6, w, bh, 0xB00C0A10)
            for i, z in ipairs(zeilen) do ui.text(z, px + 12, py + hoch + 12 + (i - 1) * 22, {size = 16, italic = true, color = 0xFFFFF2D0, width = w - 24, align = 'center'}) end
        end
    end)
end

function A.zeichnen()
    local d = D.laeuft()
    if not d then return end
    local l, t, r = ui.screen()
    if d.phase == 'warte' then warte(d, l, t, r) elseif d.c:exists() then kampf(d, l, t, r) end
end

return A
