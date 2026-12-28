local ui = gear.ui
local TEXTE, BILDER = require('texte'), require('bilder')
local S = gear.settings

local eintraege = {}
local offen, doc = false, nil
local nach_oben
local taste_halten = false
local esc_doc, esc_ort

local erkannt
local function sprache()
    local s = S.get('sprache')
    if s == 'de' or s == 'en' then return s end
    if not erkannt then
        local t = gear.data.object_types
        local id = t and t:find('ORC_WARRIOR.GRN')
        if not id then return 'en' end
        erkannt = t:display_name(id) == 'Orkkrieger' and 'de' or 'en'
    end
    return erkannt
end
local function T(k) return TEXTE[sprache()][k] end

local function text(v) return type(v) == 'string' and v:match('%S') and v or nil end
local function aufnehmen(e)
    if type(e) ~= 'table' or not text(e.id) or not text(e.ereignis) then return end
    local de, en = type(e.de) == 'table' and e.de or {}, type(e.en) == 'table' and e.en or {}
    if not (text(de.titel) or text(en.titel)) then return end
    local nr = tonumber(e.reihenfolge)
    if nr ~= nr then nr = nil end
    eintraege[e.id] = {
        id = e.id, ereignis = e.ereignis, reihenfolge = nr or 100, bild = text(e.bild), reiter = tonumber(e.reiter),
        de = {titel = text(de.titel) or en.titel, text = text(de.text) or text(en.text) or '', stand = text(de.stand)},
        en = {titel = text(en.titel) or de.titel, text = text(en.text) or text(de.text) or '', stand = text(en.stand)},
    }
end
gear.on('ancaria.eintrag', aufnehmen)
gear.events.declare('ancaria.suche', {doc = 'Das Ancaria-Menü fragt, welche Ancaria-Mods da sind. Antwort: gear.emit("ancaria.eintrag", {...}).'})

local function liste()
    eintraege = {}
    gear.emit('ancaria.suche')
    local t, r = {}, {}
    for _, e in pairs(eintraege) do if e.reiter then r[#r + 1] = e else t[#t + 1] = e end end
    table.sort(t, function(a, b) if a.reihenfolge ~= b.reihenfolge then return a.reihenfolge < b.reihenfolge end return a.id < b.id end)
    table.sort(r, function(a, b) if a.reiter ~= b.reiter then return a.reiter < b.reiter end return a.id < b.id end)
    BILDER.verteile(t)
    return t, r
end

local function sicher(s) return (tostring(s):gsub('&', '&amp;'):gsub('<', '&lt;'):gsub('>', '&gt;'):gsub('"', '&quot;')) end

local function kurz(s, zeichen)
    local ende, n = #s + 1, 0
    for i = 1, #s do
        local b = s:byte(i)
        if b < 0x80 or b >= 0xC0 then n = n + 1 if n > zeichen then ende = i break end end
    end
    if ende > #s then return s end
    local t = s:sub(1, ende - 1)
    return (t:match('^(.+)%s%S*$') or t):gsub('[%s,;:%.%-]+$', '') .. ' …'
end

local function raster(n)
    if n <= 3 then return 3, 280, 330, 1 end
    if n == 4 then return 2, 400, 256, 2 end
    if n <= 6 then return 3, 280, 256, 2 end
    if n <= 8 then return 4, 206, 256, 2 end
    return 4, 206, 166, 3
end

local KOPFSTIL = [[
.kopf { text-align: center; white-space: nowrap; }
button.kopfreiter { display: inline-block; height: 40dp; min-width: 0; margin: 0 14dp; padding: 0 10dp; border: 0; border-bottom: 3dp #00000000; background-color: transparent; decorator: none; font-family: "Sacred Start"; font-size: 28dp; line-height: 36dp; color: #a08a58; font-effect: none; transform: none; cursor: pointer; }
button.kopfreiter:hover, button.kopfreiter:focus { color: #ffe9b0; border: 0; border-bottom: 3dp #8c7440; background-color: transparent; transform: none; }
button.kopfreiter.on { color: #ffd780; border-bottom: 3dp #ffd780; }
]]
local function kopf(aktiv, L, reiter)
    if not reiter then local _ _, reiter = liste() end
    local t, ziele = {}, {}
    local function dazu(id, name, ereignis)
        t[#t + 1] = ('<button class="kopfreiter%s" id="kr_%s" data-no-padkey="">%s</button>'):format(id == aktiv and ' on' or '', id, (name:gsub('&', '&amp;'):gsub('<', '&lt;')))
        if id ~= aktiv then ziele['kr_' .. id] = ereignis end
    end
    dazu('menue', TEXTE[L].uebersicht, 'ancaria.menue.oeffnen')
    for _, e in ipairs(reiter) do dazu(e.id, e[L].titel, e.ereignis) end
    return table.concat(t), ziele
end
gear.events.declare('ancaria.kopf', {doc = 'Ein Fenster des Ancaria-Menüs fragt nach den gemeinsamen Reitern: gear.emit("ancaria.kopf", {aktiv = id, sprache = "de"}). Antwort in derselben Tafel: rml, stil, ziele.'})
gear.on('ancaria.kopf', function(k)
    if type(k) ~= 'table' then return end
    k.rml, k.ziele = kopf(k.aktiv, k.sprache == 'en' and 'en' or 'de')
    k.stil = KOPFSTIL
end)

local STIL = [[
body { font-family: "Segoe UI"; font-size: 15dp; color: #ece6d8; }
#fenster { position: absolute; left: 32dp; top: 16dp; width: 960dp; height: 736dp; box-sizing: border-box; }
.grund { position: absolute; left: 23dp; top: 25dp; right: 23dp; bottom: 28dp; background-color: #0b0a0c; z-index: -1; }
.kopf { position: absolute; left: 30dp; right: 30dp; top: 27dp; height: 40dp; }
.kacheln { position: absolute; left: 32dp; right: 32dp; top: 84dp; bottom: 92dp; display: flex; flex-direction: row; flex-wrap: wrap; justify-content: center; align-content: flex-start; }
.kacheln.rollt { overflow-y: auto; }
button.kachel { display: block; position: relative; box-sizing: border-box; overflow: hidden; margin: 6dp; padding: 0; height: auto; min-width: 0; flex: none;
    border: 2dp #6b5630; background-color: #17120d; decorator: none; cursor: pointer; text-align: left; transform: none; font-effect: none; }
button.kachel:hover, button.kachel:focus { border: 2dp #ffd780; background-color: #2a1f12; transform: none; }
button.kachel:active { border: 2dp #fff2a0; }
.bild { position: absolute; left: 0; top: 0; right: 0; bottom: 0; opacity: 0.85; }
button.kachel:hover .bild, button.kachel:focus .bild { opacity: 1; }
.schrift { position: absolute; left: 0; right: 0; bottom: 0; background-color: #0b0a0ce0; border-top: 1dp #6b5630; padding: 4dp 10dp 6dp 10dp; white-space: normal; }
button.kachel:hover .schrift, button.kachel:focus .schrift { border-top: 1dp #ffd780; }
.name { font-family: "Sacred Game"; color: #ffe2a0; font-size: 20dp; line-height: 26dp; text-align: center; white-space: normal; word-break: break-word; }
button.kachel:hover .name, button.kachel:focus .name { color: #ffffff; }
.schmal .name { font-size: 17dp; line-height: 22dp; }
.satz { font-size: 14dp; line-height: 18dp; color: #cfc6b2; text-align: center; white-space: normal; }
.stand { font-size: 13dp; line-height: 17dp; color: #ffd780; text-align: center; white-space: normal; }
.fuss { position: absolute; left: 32dp; right: 32dp; bottom: 34dp; height: 52dp; box-sizing: border-box; display: flex; flex-direction: row; align-items: center; padding: 6dp 0 0 4dp; border-top: 1dp #6b5630a0; }
.erklaerung { flex: 1 1 auto; min-width: 0; color: #efe4c8; font-size: 15dp; line-height: 19dp; padding-right: 14dp; white-space: normal; max-height: 48dp; overflow: hidden; }
.erklaerung.eng { font-size: 13dp; line-height: 16dp; }
.erklaerung.ruhig { color: #a89f8c; }
.fuss button.game-button { flex: none; margin: 0 0 0 4dp; font-size: 16dp; }
.leer { width: 560dp; padding: 36dp 20dp 40dp 20dp; text-align: center; white-space: normal; }
.leer .name { font-size: 24dp; line-height: 34dp; margin-bottom: 10dp; }
.leer .satz { font-size: 16dp; line-height: 22dp; }
]]

local function baue(liste_, reiter, weitere)
    local n = #liste_
    local spalten, kb, kh, reihen = raster(n)
    local rollt = math.ceil(n / spalten) > reihen
    local gross, mittel = kh >= 300, kh >= 190
    local L = sprache()
    local stand = false
    for _, e in ipairs(liste_) do stand = stand or e[L].stand ~= nil end
    local m = {}
    local function add(...) for _, s in ipairs{...} do m[#m + 1] = s end end
    add('<rml><head><style>', STIL, KOPFSTIL, '</style></head><body><div id="fenster" class="thick-frame bg-fill-settings"><div class="grund"></div>')
    add('<div class="kopf">', (kopf('menue', L, reiter)), '</div>')
    if n == 0 then
        add('<div class="kacheln"><div class="leer"><div class="name">', sicher(T('leer_titel')), '</div><div class="satz">', sicher(T('leer')), '</div></div></div>')
    else
        add(('<div id="kacheln" class="kacheln%s%s"%s>'):format(rollt and ' rollt' or '', kb < 230 and ' schmal' or '', rollt and ' data-nav-scroll' or ''))
        for i, e in ipairs(liste_) do
            local t, p = e[L], e.pic
            add(('<button class="kachel" id="k%d" data-no-padkey="" style="width: %ddp; height: %ddp;">'):format(i, kb, kh))
            add(('<div class="bild" id="b%d" style="bottom: %ddp; decorator: %simage(&quot;%s&quot; cover center %s);"></div>'):format(
                i, gross and 96 or 0, p.drauf and ('image(gear:texture/%s contain center center), '):format(p.drauf) or '', sicher(p.src or ('gear:texture/' .. p.t)), p.hoch))
            if p.src then add('<img class="probe" id="p', i, '" src="', sicher(p.src), '" style="position: absolute; left: 0; top: 0; visibility: hidden;"/>') end
            add(('<div class="schrift" style="min-height: %ddp;"><div class="name">'):format(gross and 80 or stand and mittel and 44 or 0), sicher(kurz(t.titel, 60)), '</div>')
            if mittel and t.stand then add('<div class="stand">', sicher(kurz(t.stand, 60)), '</div>') end
            if gross and t.text ~= '' then add('<div class="satz">', sicher(kurz(t.text, 110)), '</div>') end
            add('</div></button>')
        end
        add('</div>')
    end
    add('<div class="fuss"><div id="erklaerung" class="erklaerung ruhig">', sicher(n == 0 and '' or T('hilfe')), '</div>')
    for i, w in ipairs(weitere) do if i <= 3 then add(('<button class="game-button weiter" id="w%d">'):format(i), sicher(kurz(w.label, 22)), '</button>') end end
    add('<button class="game-button" id="zu">', sicher(T('schliessen')), '</button></div>')
    add('</div></body></rml>')
    return table.concat(m)
end

local bilder_pruefen
local function fehlende_bilder()
    for i, e in ipairs(bilder_pruefen) do
        local p = e.pic.src and doc:query('#p' .. i)
        local r = p and p:rect()
        if r and r.w < 1 then
            local b = e.ersatz
            doc:style('#b' .. i, 'decorator', ('image("gear:texture/%s" cover center %s)'):format(b.t, b.hoch))
        end
    end
    bilder_pruefen = nil
end

local function schliessen()
    if not offen then return end
    offen, taste_halten = false, true
    if doc then doc:close() doc = nil end
end

local function spielmenue_zu()
    local n = ui.window_open('UI_WND_ESCMENU') and #ui.menu_entries('UI_WND_ESCMENU') or 0
    if n > 0 then ui.menu_click('UI_WND_ESCMENU', n) end
end

local function oeffnen()
    if offen then return end
    if not gear.world.hero() then return end
    local z = ui.state()
    if z.mode ~= 'game' or z.message_box or (z.exclusive and z.exclusive ~= 'UI_WND_MEGAMAP') then return end
    spielmenue_zu()
    local l, r = liste()
    local weitere = {}
    for _, w in ipairs(gear.menu.items('esc')) do if w.mod ~= 'ancaria-menue' and w.mod ~= 'gear-mods' and w.enabled then weitere[#weitere + 1] = w end end
    local err
    doc, err = ui.rml and ui.rml.load_string(baue(l, r, weitere), {dp = true})
    if not doc then print('Fenster nicht geladen: ' .. tostring(err)) return end
    offen, taste_halten, bilder_pruefen = true, false, l
    nach_oben()
    local L = sprache()
    local function zeige(s, ruhig)
        if not doc then return end
        local r = doc:query('#erklaerung'):rect()
        local w = r and r.w > 0 and r.w - 14 or 280
        local _, n = s:gsub('[^\128-\191]', '')
        local eng = n > math.floor(w / 7.4) * 2
        doc:class('#erklaerung', 'eng', eng)
        doc:class('#erklaerung', 'ruhig', ruhig == true)
        doc:text('#erklaerung', eng and kurz(s, math.floor(w / 6.6) * 3) or s)
    end
    local grund = #l == 0 and '' or T('hilfe')
    local function wahl(ev) return l[tonumber((ev.current or ''):match('^k(%d+)$') or 0)] end
    for _, art in ipairs{'mouseover', 'focus'} do
        doc:on('.kachel', art, function(ev) local e = wahl(ev) if e then zeige(e[L].text ~= '' and e[L].text or e[L].titel) end end)
        doc:on('#zu', art, function() zeige(T('schliessen_hilfe')) end)
    end
    for _, s in ipairs{'.kachel', '#zu'} do doc:on(s, 'mouseout', function() zeige(grund, true) end) end
    doc:on('.kachel', 'click', function(ev)
        local e = wahl(ev)
        if e then schliessen() gear.emit(e.ereignis) end
    end)
    doc:on('#zu', 'click', schliessen)
    doc:on('.weiter', 'click', function(ev) local w = weitere[tonumber((ev.current or ''):match('^w(%d+)$') or 0)] if w then schliessen() w.click() end end)
    local _, ziele = kopf('menue', L, r)
    doc:on('.kopfreiter', 'click', function(ev) local e = ziele[ev.current or ''] if e then schliessen() gear.emit(e, {}) end end)
end

local gastgeber = false
local function gast()
    local will = S.get('esc_knopf') and true or false
    if will and not gastgeber and not gear.menu.available('esc') then gastgeber = gear.menu.host('esc', true) and true or false
    elseif not will and gastgeber then gear.menu.host('esc', false) gastgeber = false end
end
gear.on('load', function() gear.after(0.5, gast) end)
gear.on('unload', function() if gastgeber then gear.menu.host('esc', false) end end)
local function esc_knopf()
    if not esc_doc then
        if not ui.rml then return end
        esc_doc = ui.rml.load_string('<rml><head><style>body.pad button .padkey { display: none; } body.pad button:focus .padkey { display: inline-block; }</style></head><body>'
            .. '<button id="b" class="game-button" style="position: absolute; left: -2000px; top: 0px; margin: 0; width: 104px;">' .. sicher(T('knopf')) .. '</button></body></rml>')
        if not esc_doc then return end
        esc_doc:on('#b', 'click', oeffnen)
        esc_ort = nil
    end
    local f = ui.window('UI_WND_ESCMENU')
    local r = esc_doc:query('#b'):rect()
    if r and r.w > 0 then
        local l, _, re = ui.screen()
        local mitte = f and f.x + f.width / 2 or (l + re) / 2
        local y = f and f.height > 0 and f.y + f.height + 7 or 507
        local ort = ('%.1f %.1f'):format(mitte - r.w / 2, y)
        if ort ~= esc_ort then esc_ort = ort esc_doc:style('#b', 'left', ('%.1fpx'):format(mitte - r.w / 2)) esc_doc:style('#b', 'top', ('%.1fpx'):format(y)) end
    end
    esc_doc:draw({layer = 'top'})
end

local function zeichne(z)
    if taste_halten and not ui.key_down('escape') then taste_halten = false end
    if offen and not gear.world.hero() then schliessen() end
    if offen then
        local m = {}
        gear.emit('mods.query', m)
        if m.open then schliessen() end
    end
    ui.capture_keys(offen or taste_halten)
    if offen then
        if ui.key_pressed('escape') or ui.back_pressed() then schliessen() return end
        doc:draw({layer = 'top', modal = true})
        if bilder_pruefen then fehlende_bilder() end
    elseif gastgeber and z.mode ~= 'menus' and z.escape_menu and not z.message_box then
        local m = {}
        gear.emit('mods.query', m)
        if not m.open then esc_knopf() end
    end
end

local griff
function nach_oben()
    if griff then gear.off(griff) end
    griff = gear.on('draw', zeichne)
end
nach_oben()

gear.keys.on('menue', function() if offen then schliessen() else oeffnen() end end)
gear.on('ancaria.menue.oeffnen', oeffnen)
gear.on('session.stop', schliessen)
gear.on('savegame.changed', schliessen)
gear.on('settings.changed', function(id)
    if id == 'sprache' and esc_doc then esc_doc:close() esc_doc = nil end
    if id == 'esc_knopf' then gast() end
end)
gear.on('unload', function() ui.capture_keys(false) end)

gear.menu.add_item('esc', {id = 'ancaria', label = function() return T('knopf') end, order = 890, tooltip = T('knopf_hilfe'), on_click = oeffnen})
