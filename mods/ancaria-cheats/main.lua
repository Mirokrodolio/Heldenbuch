local ui, S, W = gear.ui, gear.settings, gear.world
local K = require('kraft')

local erkannt
local function deutsch()
    local s = S.get('sprache')
    if s == 'de' or s == 'en' then return s == 'de' end
    if erkannt == nil then
        local t = gear.data.object_types
        local id = t and t:find('ORC_WARRIOR.GRN')
        if not id then return false end
        erkannt = t:display_name(id) == 'Orkkrieger'
    end
    return erkannt
end
local function L(de, en) return deutsch() and de or en end
K.sprache(L)

local function sicher(s) return (tostring(s):gsub('&', '&amp;'):gsub('<', '&lt;'):gsub('>', '&gt;'):gsub('"', '&quot;')) end

local STIL = [[
body { width: 100%; font-family: "Segoe UI"; font-size: 15dp; color: #ece6d8; }
#fenster { position: absolute; left: 32dp; top: 16dp; width: 960dp; height: 736dp; box-sizing: border-box; }
.grund { position: absolute; left: 23dp; top: 25dp; right: 23dp; bottom: 28dp; background-color: #0b0a0c; z-index: -1; }
.kopf { position: absolute; left: 30dp; right: 30dp; top: 27dp; height: 40dp; text-align: center; font-family: "Sacred Start"; font-size: 32dp; line-height: 38dp; color: #ffd780; }
.tabbar { position: absolute; left: 32dp; right: 32dp; top: 74dp; height: 34dp; margin: 0; }
.mitte { position: absolute; left: 32dp; right: 32dp; top: 120dp; bottom: 92dp; }
.fuss { position: absolute; left: 32dp; right: 32dp; bottom: 34dp; height: 52dp; box-sizing: border-box; display: flex; flex-direction: row; align-items: center; border-top: 1dp #6b5630a0; padding: 6dp 0 0 4dp; }
#satz { flex: 1 1 auto; min-width: 0; color: #a89f8c; line-height: 19dp; max-height: 38dp; padding-right: 14dp; white-space: normal; overflow: hidden; }
#satz.gut { color: #8fe08f; } #satz.schlecht { color: #ff8a7a; }
.fuss button.game-button { flex: none; margin: 0; font-size: 16dp; }
.links { position: absolute; left: 0; top: 0; bottom: 0; width: 540dp; } .rechts { position: absolute; left: 566dp; right: 0; top: 0; bottom: 0; }
.du { margin: 0 0 6dp 0; font-family: "Sacred Game"; font-size: 19dp; line-height: 26dp; color: #f0c860; border-bottom: 1dp #6b563080; }
.dw { margin: 6dp 0 8dp 0; font-size: 14dp; line-height: 19dp; color: #a89f8c; white-space: normal; }
button.zeile { display: block; position: relative; box-sizing: border-box; width: 100%; height: 56dp; min-width: 0; margin: 0 0 5dp 0; padding: 0; text-align: left; border: 1dp #4a4030; background-color: #17130f; decorator: none; color: #ece6d8; transform: none; font-effect: none; cursor: pointer; }
button.zeile:hover, button.zeile:focus { background-color: #2a1f12; border: 1dp #ffd780; transform: none; color: #ffffff; }
button.zeile.an { background-color: #1d2f1d; border: 1dp #7fd37f; }
.zn { position: absolute; left: 16dp; right: 96dp; top: 7dp; height: 22dp; line-height: 22dp; font-size: 17dp; color: #ffe2a0; white-space: nowrap; overflow: hidden; }
.zt { position: absolute; left: 16dp; right: 96dp; top: 30dp; height: 18dp; line-height: 18dp; font-size: 13dp; color: #a89f8c; white-space: nowrap; overflow: hidden; }
.knebel { position: absolute; right: 14dp; top: 16dp; width: 62dp; height: 24dp; line-height: 23dp; border-radius: 12dp; text-align: center; font-size: 14dp; background-color: #3a342a; color: #a89f8c; }
.an .knebel { background-color: #7fd37f; color: #0b140b; }
button.zeile.klein { height: 38dp; margin-bottom: 3dp; } .klein .zn { top: 7dp; } button.zeile.klein.kurz { width: 432dp; }
.reihe { position: relative; height: 41dp; } .reihe .plus { position: absolute; top: 0; height: 38dp; width: 62dp; min-width: 0; box-sizing: border-box; padding: 0; margin: 0; font-size: 16dp; text-align: center; line-height: 34dp; border: 1dp #6b5630; }
.reihe .name { position: absolute; left: 14dp; right: 170dp; top: 8dp; line-height: 22dp; font-size: 16dp; color: #ffe2a0; white-space: nowrap; overflow: hidden; } .reihe .p1 { right: 78dp; } .reihe .p2 { right: 8dp; }
button.gross { display: block; width: 100%; min-width: 0; box-sizing: border-box; height: 40dp; margin: 0 0 8dp 0; padding: 0; text-align: center; font-size: 17dp; border: 1dp #6b5630; } button.gross:hover, button.gross:focus { border: 1dp #ffd780; }
.werte { font-size: 16dp; line-height: 25dp; color: #ffffff; margin-bottom: 12dp; } .werte .w { color: #a89f8c; }
.suchfeld { position: relative; width: 100%; height: 34dp; margin-bottom: 8dp; } .suchfeld input.field { display: block; width: 100%; height: 34dp; box-sizing: border-box; padding: 5dp 10dp; font-size: 16dp; line-height: 22dp; } .suchfeld .leer { position: absolute; left: 12dp; top: 6dp; color: #8c8c8c; font-size: 16dp; line-height: 22dp; pointer-events: none; }
.liste { position: absolute; left: 0; right: 0; bottom: 0; overflow-x: hidden; overflow-y: auto; background-color: #12101480; border: 1dp #4a4030; padding: 5dp; box-sizing: border-box; }
.wahl { display: flex; flex-direction: row; margin-bottom: 14dp; } button.zahl { flex: 1 1 0; min-width: 0; height: 36dp; box-sizing: border-box; margin: 0 5dp 0 0; padding: 0; text-align: center; font-size: 16dp; line-height: 32dp; border: 1dp #4a4030; background-color: #17130f; decorator: none; color: #cfc6b2; font-effect: none; transform: none; }
button.zahl:hover, button.zahl:focus { border: 1dp #ffd780; transform: none; } button.zahl.an { border: 1dp #ffd780; background-color: #3a2a14; color: #ffd780; }
.portale { display: flex; flex-direction: row; flex-wrap: wrap; } button.zeile.portal { width: 436dp; height: 48dp; margin: 0 8dp 7dp 0; } .portal .zn { right: 14dp; top: 4dp; } .portal .zt { right: 14dp; top: 26dp; }
]]

local SEITEN = {'schalter', 'held', 'dinge', 'kuenste', 'faehigkeiten', 'reisen'}
local function seitenname(s)
    return ({schalter = L('Schummeln', 'Cheats'), held = L('Held', 'Hero'), dinge = L('Gegenstände', 'Items'), kuenste = L('Kampfkünste', 'Arts'), faehigkeiten = L('Fertigkeiten', 'Skills'), reisen = L('Reisen', 'Travel')})[s]
end
local F = {offen = false, seite = 'schalter', suche = '', anzahl = 1, stufe = 20}
local doc, taste_halten, kopf
local treffer, eigene, fert = {}, {}, {}

local function satz(t, art)
    if not doc then return end
    doc:class('#satz', 'gut', art == 'gut')
    doc:class('#satz', 'schlecht', art == 'schlecht')
    doc:text('#satz', t)
end
local function tat(fn, ...)
    local h = W.hero()
    if not h then return end
    if not K.allein() then satz(L('Im Mehrspieler sind Cheats aus.', 'Cheats are off in multiplayer.'), 'schlecht') return end
    local ok, a, b = pcall(fn, h, ...)
    if not ok or a == nil then print('Cheat ging nicht: ' .. tostring(ok and b or a)) satz(L('Das hat das Spiel abgelehnt.', 'The game refused that.'), 'schlecht') return end
    satz(type(a) == 'string' and a or L('Erledigt.', 'Done.'), 'gut')
    return true
end
local function punkt(n)
    local s, z = tostring(math.floor(n or 0)), deutsch() and '.' or ','
    while true do local t, k = s:gsub('^(%d+)(%d%d%d)', '%1' .. z .. '%2') s = t if k == 0 then return s end end
end

local B = {}
function B.schalter()
    local t = {'<div class="links">'}
    for i, s in ipairs(K.schalter()) do
        t[#t + 1] = ('<button class="zeile%s" id="s_%s" data-no-padkey=""><div class="zn">%s</div><div class="zt">%s</div><div class="knebel">%s</div></button>'):format(K.an[s[1]] and ' an' or '', s[1], sicher(s[2]), sicher(s[3]), K.an[s[1]] and L('An', 'On') or L('Aus', 'Off'))
    end
    return table.concat(t) .. '</div><div class="rechts"><div class="du">' .. sicher(L('Schnell', 'Quick')) .. '</div><button class="game-button gross" id="t_heilen" data-no-padkey="">' .. sicher(L('Leben auffüllen', 'Fill health'))
        .. '</button><button class="game-button gross" id="t_gold" data-no-padkey="">' .. sicher(L('2 Milliarden Gold', '2 billion gold')) .. '</button><button class="game-button gross" id="t_10" data-no-padkey="">' .. sicher(L('10 Stufen höher', '10 levels up'))
        .. '</button><div class="dw">' .. sicher(L('Die Schalter gelten, bis du das Spiel beendest. Im Mehrspieler tun sie nichts.', 'The switches last until you quit the game. They do nothing in multiplayer.')) .. '</div></div>'
end
function B.held()
    local h = W.hero()
    local function w(n, v) return '<div><span class="w">' .. sicher(n) .. '</span> ' .. sicher(v) .. '</div>' end
    return '<div class="links"><div class="du">' .. sicher(L('So steht dein Held da', 'Your hero right now')) .. '</div><div class="werte">' .. w(L('Stufe', 'Level'), h:level() or '?') .. w(L('Erfahrung', 'Experience'), punkt(h:experience())) .. w('Gold', punkt(h:gold())) .. w(L('Leben', 'Health'), punkt(h:hp()) .. ' / ' .. punkt(h:max_hp()))
        .. '</div><div class="dw">' .. sicher(L('Attribute und Ausrüstung änderst du im Programm Ancaria unter „Spielstand“. Das geht auch, während du spielst.', 'Change attributes and gear in the Ancaria program under "Savegame", even while you play.')) .. '</div></div><div class="rechts"><div class="du">' .. sicher(L('Stufe', 'Level'))
        .. '</div><button class="game-button gross" id="t_1" data-no-padkey="">' .. sicher(L('1 Stufe höher', '1 level up')) .. '</button><button class="game-button gross" id="t_10" data-no-padkey="">' .. sicher(L('10 Stufen höher', '10 levels up')) .. '</button><button class="game-button gross" id="t_max" data-no-padkey="">' .. sicher(L('Auf Stufe 216', 'To level 216'))
        .. '</button><button class="game-button gross" id="t_heilen" data-no-padkey="">' .. sicher(L('Leben auffüllen', 'Fill health')) .. '</button><button class="game-button gross" id="t_gold" data-no-padkey="">' .. sicher(L('2 Milliarden Gold', '2 billion gold')) .. '</button></div>'
end
local function suchfeld(leer) return '<div class="suchfeld"><input type="text" class="field" id="suche" maxlength="40" value="' .. sicher(F.suche) .. '"/><div class="leer" id="suchwort">' .. (F.suche == '' and sicher(leer) or '') .. '</div></div>' end
local function zahlen(name, werte, jetzt)
    local t = {}
    for _, z in ipairs(werte) do t[#t + 1] = ('<button class="zahl%s" id="%s_%d" data-no-padkey="">%d</button>'):format(z == jetzt and ' an' or '', name, z, z) end
    return '<div class="wahl">' .. table.concat(t) .. '</div>'
end
local function zeilen(l, art, text)
    local t = {}
    for i, x in ipairs(l) do t[#t + 1] = ('<button class="zeile klein" id="%s_%d" data-no-padkey=""><div class="zn">%s</div></button>'):format(art, i, sicher(x.name or x.internal or '?')) end
    return #t > 0 and table.concat(t) or '<div class="dw">' .. sicher(text) .. '</div>'
end
function B.dinge()
    return '<div class="links">' .. suchfeld(L('Name eintippen, zum Beispiel „Schwert“', 'Type a name, such as "sword"')) .. '<div class="liste" id="liste" data-nav-scroll="" style="top: 44dp;"></div></div><div class="rechts"><div class="du">' .. sicher(L('Wie viele?', 'How many?')) .. '</div>' .. zahlen('anz', {1, 2, 5, 10}, F.anzahl)
        .. '<div class="dw">' .. sicher(L('Klick links auf einen Gegenstand. Er landet vor den Füßen deines Helden, du musst ihn nur aufheben.', 'Click an item on the left. It lands at your hero\'s feet, just pick it up.')) .. '</div></div>'
end
function B.kuenste()
    return '<div class="links"><div class="du">' .. sicher(L('Deine Künste', 'Your arts')) .. '</div><div class="liste" id="eigene" data-nav-scroll="" style="top: 38dp;"></div></div><div class="rechts"><div class="du">' .. sicher(L('Neue lernen, auf Stufe', 'Learn a new one, at level')) .. '</div>' .. zahlen('stu', {1, 20, 50, 100}, F.stufe)
        .. suchfeld(L('Kunst oder Zauber suchen', 'Search arts and spells')) .. '<div class="liste" id="liste" data-nav-scroll="" style="top: 128dp;"></div></div>'
end
function B.faehigkeiten()
    return '<div class="links"><div class="du">' .. sicher(L('Alle Fertigkeiten', 'All skills')) .. '</div><div class="liste" id="liste" data-nav-scroll="" style="top: 38dp;"></div></div><div class="rechts"><div class="dw">'
        .. sicher(L('Klick eine Fertigkeit an, die deine Klasse sonst nicht lernen kann. Beim nächsten neuen Platz (Stufe 3, 6, 12, 20, 30 oder 50) steht sie mit zur Wahl.', 'Click a skill your class cannot normally learn. At the next free slot (level 3, 6, 12, 20, 30 or 50) it is on the list.'))
        .. '</div><button class="game-button gross" id="t_original" data-no-padkey="">' .. sicher(L('Wieder wie im Original', 'Back to the original')) .. '</button></div>'
end
function B.reisen()
    local t = {'<div class="du">', sicher(L('Wohin?', 'Where to?')), '</div><div class="portale">'}
    for i, p in ipairs(K.PORTALE) do t[#t + 1] = ('<button class="zeile portal" id="p_%d" data-no-padkey=""><div class="zn">%s</div><div class="zt">%s</div></button>'):format(i, sicher(L(p[3], p[4])), sicher(K.kennt(i) and L('Portal bekannt', 'Portal known') or L('Noch nicht entdeckt, geht trotzdem', 'Not found yet, works anyway'))) end
    t[#t + 1] = '<button class="game-button gross" id="t_portale" data-no-padkey="" style="width: 436dp; height: 48dp;">' .. sicher(L('Alle Portale freischalten', 'Unlock all portals')) .. '</button></div>'
    return table.concat(t)
end

local function liste_neu()
    if not doc:query('#liste') then return end
    if F.seite == 'dinge' then treffer = gear.lookup.search('item', F.suche, 60) or {} doc:html('#liste', zeilen(treffer, 'd', L('Nichts gefunden.', 'Nothing found.')))
    elseif F.seite == 'kuenste' then treffer = gear.lookup.search('ability', F.suche, 60) or {} doc:html('#liste', zeilen(treffer, 'k', L('Nichts gefunden.', 'Nothing found.')))
    elseif F.seite == 'faehigkeiten' then
        fert = K.fertigkeiten(W.hero()) or {}
        local t = {}
        for i, f in ipairs(fert) do t[#t + 1] = ('<button class="zeile klein%s" id="f_%d" data-no-padkey=""><div class="zn">%s</div><div class="knebel" style="top: 6dp; width: 74dp;">%s</div></button>'):format(f.art and ' an' or '', i, sicher(f.name), sicher(f.art and L('lernbar', 'learnable') or L('dazu', 'add'))) end
        doc:html('#liste', table.concat(t))
    end
end
local function eigene_neu()
    local k = doc:query('#eigene')
    if not k then return end
    local oben = k:scroll()
    eigene = W.hero():abilities() or {}
    local t = {}
    for i, a in ipairs(eigene) do
        t[#t + 1] = ('<div class="reihe"><div class="name">%s, %s %d</div><button class="game-button plus p1" id="a_%d" data-no-padkey="">+1</button><button class="game-button plus p2" id="b_%d" data-no-padkey="">+10</button></div>'):format(sicher(K.kunstname(a.id)), sicher(L('Stufe', 'level')), a.level or 0, i, i)
    end
    k:html(#t > 0 and table.concat(t) or '<div class="dw">' .. sicher(L('Noch keine gelernt.', 'None learned yet.')) .. '</div>')
    if oben then k:scroll(oben) end
end
function F.neu()
    for _, s in ipairs(SEITEN) do doc:class('#r_' .. s, 'on', s == F.seite) end
    doc:html('.mitte', B[F.seite]())
    liste_neu()
    eigene_neu()
end

local function schliessen()
    if not F.offen then return end
    F.offen, taste_halten = false, true
    if doc then doc:close() doc = nil end
end
local function spielmenue_zu()
    local n = ui.window_open('UI_WND_ESCMENU') and #ui.menu_entries('UI_WND_ESCMENU') or 0
    if n > 0 then ui.menu_click('UI_WND_ESCMENU', n) end
end
local nach_oben
local function oeffnen()
    if F.offen or not W.hero() then return end
    local z = ui.state()
    if z.mode ~= 'game' or z.message_box or (z.exclusive and z.exclusive ~= 'UI_WND_MEGAMAP') then return end
    spielmenue_zu()
    kopf = {aktiv = 'cheats', sprache = deutsch() and 'de' or 'en'}
    gear.emit('ancaria.kopf', kopf)
    local t = {}
    for _, s in ipairs(SEITEN) do t[#t + 1] = '<a class="link tab" id="r_' .. s .. '">' .. sicher(seitenname(s)) .. '</a>' end
    local err
    doc, err = ui.rml and ui.rml.load_string(table.concat{'<rml><head><style>', STIL, kopf.stil or '', '</style></head><body><div id="fenster" class="thick-frame bg-fill-settings"><div class="grund"></div><div class="kopf">', kopf.rml or 'Cheats',
        '</div><div class="tabbar">', table.concat(t), '</div><div class="mitte"></div><div class="fuss"><div id="satz"></div><button class="game-button" id="zu">', sicher(L('Schließen', 'Close')), '</button></div></div></body></rml>'}, {dp = true})
    if not doc then print('Fenster nicht geladen: ' .. tostring(err)) return end
    F.offen, taste_halten = true, false
    nach_oben()
    F.neu()
    satz(K.allein() and L('Such dir oben eine Seite aus.', 'Pick a page above.') or L('Im Mehrspieler sind Cheats aus.', 'Cheats are off in multiplayer.'))
    local function nr(ev) return tonumber((ev.current or ''):match('(%d+)$') or 0) end
    for _, s in ipairs(SEITEN) do doc:on('#r_' .. s, 'click', function() if F.seite ~= s then F.seite, F.suche = s, '' F.neu() end end) end
    doc:on('.kopfreiter', 'click', function(ev) local e = kopf.ziele and kopf.ziele[ev.current or ''] if e then schliessen() gear.emit(e, {}) end end)
    doc:on('.zeile', 'click', function(ev)
        local art, n = (ev.current or ''):match('^(%a)_(.+)$')
        local x = tonumber(n)
        if art == 's' then
            if not K.allein() then satz(L('Im Mehrspieler sind Cheats aus.', 'Cheats are off in multiplayer.'), 'schlecht') return end
            local ok, w = pcall(K.schalte, n)
            if not ok then print(tostring(w)) end
            doc:class('#s_' .. n, 'an', K.an[n] == true)
            doc:query('#s_' .. n .. ' .knebel'):text(K.an[n] and L('An', 'On') or L('Aus', 'Off'))
            for _, s in ipairs(K.schalter()) do if s[1] == n then satz(s[2] .. (K.an[n] and L(' ist an.', ' is on.') or L(' ist aus.', ' is off.')), 'gut') end end
        elseif art == 'd' and treffer[x] then tat(K.gegenstand, treffer[x].id, treffer[x].name or '?', F.anzahl)
        elseif art == 'k' and treffer[x] then if tat(K.lernen, treffer[x].id, treffer[x].name or '?', F.stufe) then eigene_neu() end
        elseif art == 'f' and fert[x] then
            if fert[x].art then satz(L('Das kann deine Klasse schon lernen.', 'Your class can learn this already.')) elseif tat(K.fertigkeit_dazu, fert[x].id, fert[x].name) then liste_neu() end
        elseif art == 'p' and K.PORTALE[x] then if tat(K.reisen, K.PORTALE[x]) then schliessen() end end
    end)
    doc:on('.plus', 'click', function(ev) local a = eigene[nr(ev)] if a and tat(K.steigern, a.id, (ev.current or ''):sub(1, 1) == 'a' and 1 or 10) then eigene_neu() end end)
    doc:on('.zahl', 'click', function(ev)
        local art, z = (ev.current or ''):match('^(%a+)_(%d+)$')
        if art == 'anz' then F.anzahl = tonumber(z) elseif art == 'stu' then F.stufe = tonumber(z) end
        for _, v in ipairs(art == 'anz' and {1, 2, 5, 10} or {1, 20, 50, 100}) do doc:class('#' .. art .. '_' .. v, 'an', v == tonumber(z)) end
    end)
    local TATEN = {t_heilen = {K.heilen}, t_gold = {K.gold}, t_1 = {K.stufe, 1}, t_10 = {K.stufe, 10}, t_max = {K.stufe}, t_portale = {function() return K.portale() end}, t_original = {function() gear.classes.restore_hero_skills() return L('Alles wieder wie im Original.', 'Everything is back to the original.') end}}
    doc:on('.gross', 'click', function(ev) local x = TATEN[ev.current or ''] if x and tat(x[1], x[2]) then gear.after(0.2, function() if F.offen and F.seite ~= 'schalter' then F.neu() end end) end end)
    doc:on('#suche', 'change', function(ev)
        F.suche = (ev.params and ev.params.value or doc:value('#suche') or ''):match('^%s*(.-)%s*$')
        doc:text('#suchwort', (doc:value('#suche') or '') == '' and L('Suchen', 'Search') or '')
        liste_neu()
    end)
    doc:on('#zu', 'click', schliessen)
end

local function zeichne()
    if taste_halten and not ui.key_down('escape') then taste_halten = false end
    if F.offen and not W.hero() then schliessen() end
    if F.offen then local q = {} gear.emit('mods.query', q) if q.open then schliessen() end end
    ui.capture_keys(F.offen or taste_halten or false)
    if not F.offen then return end
    if ui.key_pressed('escape') or ui.back_pressed() then schliessen() return end
    doc:draw({layer = 'top', modal = true})
end
local griff
function nach_oben()
    if griff then gear.off(griff) end
    griff = gear.on('draw', gear.guard('draw', zeichne))
end
nach_oben()

gear.keys.on('fenster', function() if F.offen then schliessen() else oeffnen() end end)
gear.on('ancaria.cheats.oeffnen', oeffnen)
gear.on('session.stop', schliessen)
gear.on('savegame.changed', schliessen)
gear.on('unload', function() ui.capture_keys(false) end)
local function melden()
    gear.emit('ancaria.eintrag', {id = 'cheats', reihenfolge = 97, reiter = 3, ereignis = 'ancaria.cheats.oeffnen', bild = 'schaedel',
        de = {titel = 'Cheats', text = 'Unverwundbar, Gold, Stufen, jeder Gegenstand und Reisen.'}, en = {titel = 'Cheats', text = 'God mode, gold, levels, any item and travel.'}})
end
gear.on('load', melden)
gear.on('ancaria.suche', melden)
