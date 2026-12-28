local function held(n) return {t = 'GUI_QBP_' .. n .. '.TGA', hoch = '12%'} end
local function land(t, hoch, drauf) return {t = t .. '.TGA', hoch = hoch or '50%', drauf = drauf} end
local B = {
    gladiator = held('GLAD'), seraphim = held('SERA'), magier = held('MAGE'), dunkelelf = held('DELF'), waldelfin = held('WELF'),
    vampirin = held('VAMP'), zwerg = held('DWA'), daemonin = held('DAE'),
    mond = land('GUI_HERO_VAMP2'), baum = land('GUI_HERO_WELF2', '40%'), feuer = land('GUI_HERO_MAGE1', '70%'), blitz = land('GUI_HERO_MAGE2'),
    hoehle = land('GUI_CHAR_03', '40%'), axt = land('GUI_HERO_DWA2'), schaedel = land('UI_SL_QUICKSAVE1', '100%'),
    lupe = land('UI_WORLDMAPX71', '0%', 'GUI_BOOK_CIRCLE.TGA'),
    karte = land('UI_WORLDMAPX31', '100%'), inseln = land('UI_WORLDMAPX72', '0%'), schnee = land('UI_WORLDMAPX02', '30%'), burg = land('UI_WORLDMAPX23', '0%'),
}
local BEKANNT = {
    {'arena', 'gladiator'}, {'lupe', 'lupe'}, {'schatten', 'dunkelelf'}, {'album', 'seraphim'}, {'quest', 'waldelfin'}, {'nachschub', 'daemonin'},
    {'bugfix', 'zwerg'}, {'fehler', 'zwerg'}, {'einlad', 'vampirin'}, {'deutsch', 'magier'}, {'sprache', 'magier'}, {'karte', 'karte'},
    {'chronik', 'waldelfin'}, {'glocke', 'mond'}, {'spielstand', 'schaedel'}, {'sicher', 'schaedel'},
}
local RESERVE = {'mond', 'inseln', 'baum', 'magier', 'blitz', 'schnee', 'vampirin', 'axt', 'karte', 'hoehle', 'zwerg', 'feuer', 'burg', 'waldelfin', 'daemonin'}

local M = {namen = B}
local gemeldet = {}

function M.verteile(eintraege)
    local weg, n = {}, 0
    for _, e in ipairs(eintraege) do
        local name = B[e.bild or ''] and e.bild
        if e.bild and not name and not e.bild:find('[@:/]') then
            if not gemeldet[e.id] then print(('%s: Das Bild "%s" gibt es nicht, ich nehme ein anderes. Namen stehen in ancaria-menue/bilder.lua.'):format(e.id, e.bild)) end
            gemeldet[e.id], e.bild = true, nil
        end
        if not name and not e.bild then
            for _, b in ipairs(BEKANNT) do if e.id:lower():find(b[1], 1, true) and not weg[b[2]] then name = b[2] break end end
        end
        if name then e.pic, weg[name] = B[name], true
        elseif e.bild then e.pic = {src = e.bild, hoch = '50%'} end
    end
    for _, e in ipairs(eintraege) do
        if not e.pic or e.pic.src then
            for i = 1, #RESERVE do
                n = n % #RESERVE + 1
                if not weg[RESERVE[n]] or i == #RESERVE then e.ersatz, weg[RESERVE[n]] = B[RESERVE[n]], true break end
            end
            e.pic = e.pic or e.ersatz
        end
    end
end

return M
