local G, X = require 'kampf', require 'texte'
local ui = gear.ui
local A = {}

local GOLD, HELL, GRAU, ROT = 0xFFFFD780, 0xFFF0E8D0, 0xFFB0A890, 0xFFFF9070
local nebel
local schwarz, zuletzt = 0, 0

local function text(t, x, y, w, groesse, farbe, richtung, fett)
    ui.text(t, x, y, {size = groesse, color = farbe, width = w, align = richtung or 'left', outline = true, bold = fett})
end

local function kasten(l, L)
    local p = ui.panel('kampf', L.titel, 14, 14, 232, 104, {bare = true, closable = false, draggable = false})
    local x, y, w = p.x or 14, p.y or 14, p.w or 232
    local kaempft = l.phase == 'kampf' or l.phase == 'countdown'
    local regeln = {}
    for _, r in ipairs{'nebel', 'schnell', 'schatz', 'zaeh', 'schwarm', 'feuer'} do if kaempft and l.plan.regeln[r] then regeln[#regeln + 1] = L.regeln[r] end end
    local zeile = table.concat(regeln, ', ')
    local rest = kaempft and math.max(0, l.anzahl - l.erledigt) or 0
    local h = (zeile ~= '' and 122 or 102)
    ui.group('kasten', table.concat({x, y, l.welle, rest, l.anzahl, l.punkte, zeile, X.sprache()}, '/'), function()
        ui.native.frame(x, y, w, h, {fill = 0xB8080A10})
        text(L.a_welle:format(l.welle) .. '  ·  ' .. L.themen[l.plan.thema.id], x + 14, y + 10, w - 28, 17, GOLD, 'left', true)
        text(L.a_gegner, x + 14, y + 35, 90, 13, GRAU)
        text(('%d / %d'):format(rest, l.anzahl), x + 14, y + 33, w - 28, 15, HELL, 'right', true)
        text(L.a_punkte, x + 14, y + 53, 90, 13, GRAU)
        text(X.zahl(l.punkte), x + 14, y + 51, w - 28, 15, HELL, 'right', true)
        text(L.a_code, x + 14, y + 71, 90, 13, GRAU)
        text(l.c.code, x + 14, y + 70, w - 28, 14, HELL, 'right')
        if zeile ~= '' then text(zeile, x + 14, y + 93, w - 28, 13, ROT) end
    end)
end

local function bossleben(l, L)
    local g = l.boss
    if not g or not g.c:exists() then return end
    local hp, max = g.c:hp(), math.max(1, g.max)
    local anteil = math.max(0, math.min(1, hp / max))
    local x, y, w, h = 302, 46, 420, 18
    local name = X.sprache() == 'de' and g.boss.de or g.boss.en
    local zuege = {}
    for _, z in ipairs{'riese', 'flink', 'rufer', 'dornen', 'zaeh'} do if g.boss.zuege[z] then zuege[#zuege + 1] = L.zuege[z] end end
    ui.group('boss', table.concat({name, math.floor(anteil * w), X.sprache()}, '/'), function()
        text(name, x - 60, y - 32, w + 120, 20, GOLD, 'center', true)
        ui.rect(x - 2, y - 2, w + 4, h + 4, 0xFF1A120C)
        ui.rect(x, y, w, h, 0xC0201010)
        ui.rect(x, y, w * anteil, h, 0xFFA01C18)
        ui.rect(x, y, w * anteil, h * 0.45, 0x38FFFFFF)
        ui.frame(x - 2, y - 2, w + 4, h + 4, 0xFFB08A48, 1)
        text(('%d %%'):format(math.ceil(anteil * 100)), x, y + 1, w, 13, HELL, 'center', true)
        text(table.concat(zuege, ', '), x, y + h + 5, w, 13, ROT, 'center')
    end)
end

function A.zeichne(fenster_offen, oeffnen)
    local l, L = G.lauf, X.L()
    local uhr = gear.time()
    local schritt = math.min(0.1, uhr - zuletzt); zuletzt = uhr
    local links, oben, rechts, unten = ui.screen()
    local da = l and l.plan and l.phase ~= 'heim' and l.phase ~= 'anreise'

    if da and l.phase == 'kampf' and l.plan.regeln.nebel and gear.settings.get('nebel') then
        nebel = nebel or ui.texture.load('bilder/nebel.png')
        A.nebel = math.min(1, (A.nebel or 0) + schritt)
    else A.nebel = math.max(0, (A.nebel or 0) - schritt * 1.5) end
    if nebel and nebel.picture and A.nebel > 0 then
        ui.image(nebel.picture, links, oben - 50, rechts - links, unten - oben + 60, {layer = 'world', color = math.floor(A.nebel * 255) * 0x1000000 + 0xFFFFFF})
    end

    if da then
        if gear.settings.get('anzeige') and l.phase ~= 'pause' then kasten(l, L) end
        bossleben(l, L)
        if l.phase == 'countdown' then
            local n = math.max(1, 3 - math.floor(G.zeit() - l.seit))
            local boss = l.plan.boss and (X.sprache() == 'de' and l.plan.boss.de or l.plan.boss.en)
            text(L.a_welle:format(l.welle) .. '  ·  ' .. L.themen[l.plan.thema.id], 112, 150, 800, 30, GOLD, 'center', true)
            if boss then text(L.p_boss:format(boss), 112, 190, 800, 22, ROT, 'center', true) end
            local y = boss and 222 or 190
            for r in pairs(l.plan.regeln) do text(L.regeln[r] .. ': ' .. L.regeln_t[r], 112, y, 800, 16, HELL, 'center'); y = y + 22 end
            text(tostring(n), 112, y + 6, 800, 54, HELL, 'center', true)
        elseif l.phase == 'pause' and not fenster_offen then
            text(L.a_pause, 112, 120, 800, 28, GOLD, 'center', true)
            if ui.button('pause', 412, 160, 200, 34, L.a_pause_t:format(X.taste())) then oeffnen() end
        elseif l.ansage and G.zeit() < l.ansage.bis then
            text(l.ansage.text, 112, 160, 800, 28, l.ansage.farbe or HELL, 'center', true)
        end
    end

    local ziel = 0
    if l and (l.phase == 'heim' or l.phase == 'anreise' and (not l.da or G.zeit() - l.seit < 1.2)) then ziel = 1 end
    if schwarz < ziel then schwarz = math.min(ziel, schwarz + schritt / 0.4) else schwarz = math.max(ziel, schwarz - schritt / 0.7) end
    if schwarz > 0 then ui.rect(links, oben, rechts - links, unten - oben, math.floor(schwarz * 255) * 0x1000000, {layer = 'top'}) end
end
function A.dunkel() return schwarz end

return A
