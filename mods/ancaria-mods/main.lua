local ui, S = gear.ui, gear.settings
local D, F = require('daten'), require('fenster')
local T = D.T

local taste_halten = false
local fremd
local leben
local griff, zeichne

local function im_kampf()
    local h = gear.world.hero()
    return S.get('kampf') and h ~= nil and h:in_combat()
end

local warteschlange = {}
gear.toast.options{seconds = 9, max = 3, width = 380}
local function hinweis(titel, zeile_, farbe) warteschlange[#warteschlange + 1] = {title = titel, lines = {zeile_}, color = farbe} end
local GUT, ROT = 0xFF7FD37F, 0xFFFF6A5A

local function neuigkeiten()
    local a, s = D.angebot_lesen(), D.stand()
    if a and a.ergebnis and not D.gemeldet('ergebnis', a.ergebnis.zeit) then
        hinweis(T(a.ergebnis.gut and 'h_gut' or 'h_schlecht'), D.kurz(a.ergebnis.text[D.sprache()], 260), a.ergebnis.gut and GUT or ROT)
    elseif #s.frisch > 0 then
        hinweis(#s.frisch == 1 and T('h_neu1', D.name(s.frisch[1])) or T('h_neu', #s.frisch), T('h_neu_text'), GUT)
    end
    s.frisch = {}
    local n, namen = 0, {}
    for _, m in ipairs(D.entdecken()) do if m.update then n = n + 1 namen[#namen + 1] = m.id .. m.update end end
    if n > 0 and not D.gemeldet('updates', table.concat(namen, ' ')) then
        hinweis(n == 1 and T('h_update1', D.name(D.entdecken()[1].id)) or T('h_update', n), T('h_update_text'))
    end
end

local ausgefallen
local function nachsehen()
    local jetzt = {}
    for _, m in ipairs(gear.mods.list()) do
        if m.state == 'error' and not D.versteckt(m.id) then
            jetzt[m.id] = true
            if not (ausgefallen and ausgefallen[m.id]) then hinweis(T('h_fehler', D.name(m.id)), T('h_fehler_text'), ROT) end
        end
    end
    ausgefallen = jetzt
end

local function spielmenue_zu()
    local n = ui.window_open('UI_WND_ESCMENU') and #ui.menu_entries('UI_WND_ESCMENU') or 0
    if n > 0 then ui.menu_click('UI_WND_ESCMENU', n) end
end

local nach_aussen
local function oeffnen(ziel)
    if F.offen or fremd then return end
    local h = gear.world.hero()
    if not h then return end
    local z = ui.state()
    if z.mode ~= 'game' or z.message_box or (z.exclusive and z.exclusive ~= 'UI_WND_MEGAMAP') then return end
    if im_kampf() then gear.toast.clear() gear.toast.show{title = T('kampf'), lines = {T('kampf_text')}} return end
    spielmenue_zu()
    if type(ziel) == 'table' then
        if ziel.reiter == 'meine' or ziel.reiter == 'weisen' or ziel.reiter == 'entdecken' then F.reiter = ziel.reiter end
        if type(ziel.mod) == 'string' then F.reiter, F.filter, F.suche, F.wahl.meine = 'meine', 'alle', '', ziel.mod end
    end
    leben = h:hp()
    if F.oeffnen(nach_aussen) then
        gear.toast.clear()
        taste_halten = false
        if griff then gear.off(griff) end
        griff = gear.on('draw', gear.guard('draw', zeichne))
    end
end
F.zu = function() taste_halten = true end

local pfeil, pfeil_text
local function pfeil_weg() if pfeil then pfeil:close() pfeil, pfeil_text = nil, nil end end
function nach_aussen(art, id)
    local m = gear.mods.get(id)
    if not m then return end
    F.schliessen()
    taste_halten = false
    ui.capture_keys(false)
    fremd = {art = art, id = id, an = m.enabled, seit = gear.time()}
    gear.emit('mods.open', art == 'liste' and {} or {mod = id, tab = art})
end

local function zeige_schalter(q)
    local stelle = q.index and q.index.mods and q.index.mods[fremd.id]
    if not stelle or q.view ~= 'list' then pfeil_weg() return end
    if not fremd.gerollt and q.reveal and q.reveal('#' .. stelle.en) then fremd.gerollt = true return end
    local r = q.rect and q.rect('#' .. stelle.en)
    if not r or r.w <= 0 or r.y < 110 or r.y > 640 then pfeil_weg() return end
    local m = gear.mods.get(fremd.id)
    local text = T(m and m.enabled ~= fremd.an and 'hier_fertig' or 'hier_klicken')
    if text ~= pfeil_text then
        pfeil_weg()
        pfeil = ui.rml.load_string([[<rml><head><style>
            body { width: 100%; font-family: "Segoe UI"; font-size: 15px; }
            #p { position: absolute; left: 4px; top: 0px; width: 116px; box-sizing: border-box; padding: 5px 8px 6px 8px; background-color: #2a1f12f8; border: 2px #ffd780; color: #ffe2a0; text-align: center; white-space: normal; line-height: 19px; }
            #s { position: absolute; left: 120px; top: 0px; width: 14px; height: 2px; background-color: #ffd780; }
        </style></head><body><div id="p">]] .. text .. [[</div><div id="s"></div></body></rml>]])
        pfeil_text = text
    end
    if pfeil then
        local b = pfeil:query('#p'):rect()
        pfeil:style('#p', 'top', ('%.0fpx'):format(r.y + r.h / 2 - (b and b.h or 32) / 2))
        pfeil:style('#s', 'top', ('%.0fpx'):format(r.y + r.h / 2 - 1))
        pfeil:draw({layer = 'top'})
    end
end

function zeichne()
    if taste_halten and not ui.key_down('escape') then taste_halten = false end
    if not fremd then ui.capture_keys(F.offen or taste_halten) end
    if fremd then
        local q = {}
        gear.emit('mods.query', q)
        if not gear.world.hero() then fremd = nil pfeil_weg() return end
        if q.open then
            if fremd.art == 'liste' then zeige_schalter(q) end
        elseif gear.time() - fremd.seit > 0.3 and not ui.key_down('escape') then
            local id = fremd.id
            fremd = nil
            pfeil_weg()
            oeffnen({mod = id})
        end
        return
    end
    if not F.offen then return end
    local h = gear.world.hero()
    if not h then F.schliessen() return end
    local q = {}
    gear.emit('mods.query', q)
    if q.open then F.schliessen() return end
    if ui.key_pressed('escape') or ui.back_pressed() then F.schliessen() return end
    local l = h:hp()
    if S.get('kampf') and l and leben and l < leben then
        F.schliessen()
        gear.toast.clear()
        gear.toast.show{title = T('angriff'), lines = {T(D.wunsch_leer() and 'angriff_text' or 'angriff_text_vor')}, color = ROT}
        return
    end
    leben = l
    F.zeichnen()
end
griff = gear.on('draw', gear.guard('draw', zeichne))

gear.keys.on('fenster', function() if F.offen then F.schliessen() else oeffnen() end end)
gear.on('ancaria.mods.oeffnen', oeffnen)
gear.on('session.stop', F.schliessen)
gear.on('savegame.changed', F.schliessen)
gear.on('settings.changed', function(id) if id == 'sprache' and F.offen then F.schliessen() oeffnen() end end)
gear.on('unload', function() ui.capture_keys(false) end)

local TEXTE = require('texte')
local function melden()
    D.angebot_lesen()
    local p, u = D.zaehlen()
    local function stand(t) return p > 0 and t.s_probleme:format(p) or u > 0 and t.s_updates:format(u) or nil end
    gear.emit('ancaria.eintrag', {id = 'mods', reihenfolge = 95, reiter = 2, ereignis = 'ancaria.mods.oeffnen', bild = 'burg',
        de = {titel = 'Mods', text = TEXTE.de.menue, stand = stand(TEXTE.de)}, en = {titel = 'Mods', text = TEXTE.en.menue, stand = stand(TEXTE.en)}})
end
gear.on('load', melden)
gear.on('ancaria.suche', melden)

local begonnen
gear.on('load', function() D.stand() end)
gear.on('session.start', function() if not begonnen then begonnen = true gear.after(6, neuigkeiten) end end)
gear.every(5, nachsehen)
gear.every(1, function()
    if not S.get('hinweise') then warteschlange = {} return end
    local h = gear.world.hero()
    if #warteschlange == 0 or F.offen or fremd or not h or h:in_combat() or gear.toast.count() > 0 then return end
    gear.toast.show(table.remove(warteschlange, 1))
end)
