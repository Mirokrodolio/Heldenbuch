require 'schnellladen'
local M, E, X, A = require('mitschrift'), require('erzaehler'), require('texte'), require('ausgabe')
local L, ui, guard, esc = X.L, gear.ui, gear.guard, gear.kit.esc

local offen, doc = false, nil
local reiter = 'buch'
local schmutzig = true
local meldung_bis = 0
local war_leer = false

local buch, kapitel, doppelseite, seiten = nil, 1, 1, {}
local messen = 0
local springe = 'anfang'
local verzeichnis = false
local zeige_kapitel = 0
local HOEHE = 392

local function mit_initiale(s)
    local a = s:match('^[A-Z]') or s:match('^\195[\132\150\156]')
    if not a then return esc(s) end
    return '<span class="initiale">' .. a .. '</span>' .. esc(s:sub(#a + 1))
end

local function absaetze(k)
    local t = {}
    for i, a in ipairs(k.absaetze) do t[i] = i == 1 and mit_initiale(a) or esc(a) end
    if k == buch.kapitel[#buch.kapitel] then t[#t + 1] = '<span class="schluss">' .. esc(buch.schluss) .. '</span>' end
    return t
end

local function setze_kapitel(nr, wohin)
    kapitel, springe, messen = math.max(1, math.min(nr, #buch.kapitel)), wohin or 'anfang', 2
    local k = buch.kapitel[kapitel]
    local t = {('<div id="m-0"><div class="knr">%s</div><div class="kname">%s</div><div class="kunter">%s</div></div>'):format(esc(E.kapitelzeile(k.nr)), esc(k.name), esc(k.unter))}
    for i, a in ipairs(absaetze(k)) do t[#t + 1] = ('<div class="absatz" id="m-%d">%s</div>'):format(i, a) end
    doc:html('#mass', table.concat(t))
end

local function verteile()
    local k = buch.kapitel[kapitel]
    local a = absaetze(k)
    local function hoehe(i) local r = doc:query('#m-' .. i); r = r and r:rect(); return r and r.h or 60 end
    seiten = {}
    local seite, voll = {('<div class="knr">%s</div><div class="kname">%s</div><div class="kunter">%s</div>'):format(esc(E.kapitelzeile(k.nr)), esc(k.name), esc(k.unter))}, hoehe(0) + 10
    for i, s in ipairs(a) do
        local h = hoehe(i) + 9
        if voll + h > HOEHE and #seite > 0 then seiten[#seiten + 1] = table.concat(seite); seite, voll = {}, 0 end
        seite[#seite + 1] = '<div class="absatz">' .. s .. '</div>'
        voll = voll + h
    end
    seiten[#seiten + 1] = table.concat(seite)
    doppelseite = springe == 'ende' and math.ceil(#seiten / 2) or 1
end

local function male_seiten()
    local i = doppelseite * 2 - 1
    doc:html('#links-text', seiten[i] or '')
    doc:html('#rechts-text', seiten[i + 1] or '')
    local n = math.ceil(#seiten / 2)
    doc:text('#blattzahl', E.kapitelzeile(kapitel) .. (n > 1 and '  ·  ' .. L.blatt:format(doppelseite, n) or ''))
    doc:style('#zurueck', 'visibility', (kapitel > 1 or doppelseite > 1) and 'visible' or 'hidden')
    doc:style('#weiter', 'visibility', (kapitel < #buch.kapitel or doppelseite < n) and 'visible' or 'hidden')
end

local function male_verzeichnis()
    local t, u = {('<div class="kname">%s</div>'):format(esc(L.inhalt))}, {}
    for i, k in ipairs(buch.kapitel) do
        local s = i <= 7 and t or u
        s[#s + 1] = ('<button class="kapitel%s" id="kap-%d" data-no-padkey=""><span class="knummer">%d</span><span class="ktitel">%s</span><span class="kzeile">%s</span></button>'):format(
            i == kapitel and ' an' or '', i, k.nr, esc(gear.fmt.fit(k.name, 34)), esc(k.unter))
    end
    doc:html('#verzeichnis', table.concat(t))
    doc:html('#verzeichnis2', table.concat(u))
end

local function male_buch(frisch)
    if frisch or not buch then
        local letztes = buch and kapitel
        buch = E.buch()
        if buch and #buch.kapitel == 0 then buch = nil end
        if buch then setze_kapitel(letztes or #buch.kapitel, 'anfang') end
    end
    doc:class('#seite-buch', 'leer', not buch)
    doc:class('#seite-buch', 'inhalt', buch ~= nil and verzeichnis)
    doc:text('#nichts', buch and '' or L.leer)
    for _, k in ipairs{'#inhalt', '#kopieren', '#webseite'} do doc:style(k, 'visibility', buch and 'visible' or 'hidden') end
    if not buch then
        doc:style('#zurueck', 'visibility', 'hidden'); doc:style('#weiter', 'visibility', 'hidden')
        return
    end
    if verzeichnis then male_verzeichnis(); zeige_kapitel = 2 end
    if messen == 0 then male_seiten() end
end

local function kapitel_in_sicht()
    local z, kasten = doc:query('#kap-' .. kapitel), doc:query('#verzeichnis2')
    if kapitel <= 7 or not z or not kasten then return end
    local a, k, oben = z:rect(), kasten:rect(), kasten:scroll()
    if a and k and oben and a.y + a.h > k.y + k.h then kasten:scroll(oben + a.y + a.h - k.y - k.h + 4) end
end

local function blaettern(um)
    if not buch or messen > 0 then return end
    local n = math.ceil(#seiten / 2)
    verzeichnis = false
    if um > 0 and doppelseite < n or um < 0 and doppelseite > 1 then doppelseite = doppelseite + um; doc:class('#seite-buch', 'inhalt', false); male_seiten()
    elseif um > 0 and kapitel < #buch.kapitel then setze_kapitel(kapitel + 1, 'anfang')
    elseif um < 0 and kapitel > 1 then setze_kapitel(kapitel - 1, 'ende') end
end

local function balken(liste, n)
    local t, groesste = {}, liste[1] and liste[1][2] or 1
    for i = 1, math.min(n, #liste) do
        t[#t + 1] = ('<div class="bz"><span class="bname">%s</span><span class="bwert">%s</span><div class="bbalken"><div style="width: %d%%;"></div></div></div>'):format(
            esc(gear.fmt.fit(liste[i][1], 36)), E.zahl(liste[i][2]), math.max(1, math.floor(liste[i][2] / groesste * 100)))
    end
    return table.concat(t)
end

local function male_zahlen()
    local d = M.daten()
    if not d.name then doc:html('#zahlen-links', '<div class="absatz">' .. esc(L.leer) .. '</div>'); doc:html('#zahlen-rechts', ''); return end
    local z = E.zahlen()
    local t = {('<div class="kname">%s</div><div class="kunter">%s</div>'):format(esc(d.name), esc(X.klasse(d.klasse)))}
    for _, p in ipairs(A.paare(z)) do t[#t + 1] = ('<div class="paar"><span class="pwert">%s</span>%s</div>'):format(esc(p[2]), esc(p[1])) end
    doc:html('#zahlen-links', table.concat(t))
    t = {('<div class="zwischen">%s</div>'):format(esc(L.z_siege))}
    t[#t + 1] = #z.arten > 0 and balken(z.arten, #z.tode > 0 and 7 or 8) or ('<div class="absatz">%s</div>'):format(esc(L.z_keine_siege))
    if #z.familien > 1 then
        local f = {}
        for i, x in ipairs(z.familien) do f[i] = {X.gruppe(x[1]), x[2]} end
        t[#t + 1] = ('<div class="zwischen">%s</div>'):format(esc(L.z_familien)) .. balken(f, #z.tode > 0 and 3 or 5)
    end
    if #z.tode > 0 then t[#t + 1] = ('<div class="zwischen">%s</div>'):format(esc(L.z_tode)) .. balken(z.tode, 2) end
    doc:html('#zahlen-rechts', table.concat(t))
end

local KB, KH = 620, 500
local karte = {x = 1024, y = 1408, m = 0.2, fertig = false}
local function auf_karte(tx, ty) return 0.357408 * (tx - ty) + 1018.75, 0.357936 * (tx + ty) - 186.947 end

local function karte_ganz() karte.x, karte.y, karte.m = 1024, 1408, KH / 2816 end
local function karte_weg()
    local d = M.daten()
    local x0, y0, x1, y1
    for _, s in ipairs(d.weg) do
        for i = 1, #s, 2 do
            local x, y = auf_karte(s[i], s[i + 1])
            x0, y0, x1, y1 = math.min(x0 or x, x), math.min(y0 or y, y), math.max(x1 or x, x), math.max(y1 or y, y)
        end
    end
    if not x0 then return karte_ganz() end
    karte.x, karte.y = (x0 + x1) / 2, (y0 + y1) / 2
    karte.m = math.max(KH / 2816, math.min(2, KB / (x1 - x0 + 200), KH / (y1 - y0 + 160)))
end

local function male_karte()
    local m = karte.m
    local hb, hh = KB / 2 / m, KH / 2 / m
    karte.x = hb * 2 >= 2048 and 1024 or math.max(hb, math.min(2048 - hb, karte.x))
    karte.y = hh * 2 >= 2816 and 1408 or math.max(hh, math.min(2816 - hh, karte.y))
    local ox, oy = KB / 2 - karte.x * m, KH / 2 - karte.y * m
    local t = {}
    for r = 0, 10 do
        for c = 0, 7 do
            local x0, y0 = math.floor(ox + c * 256 * m + 0.5), math.floor(oy + r * 256 * m + 0.5)
            local x1, y1 = math.floor(ox + (c + 1) * 256 * m + 0.5), math.floor(oy + (r + 1) * 256 * m + 0.5)
            if x1 > 0 and x0 < KB and y1 > 0 and y0 < KH then
                t[#t + 1] = ('<img src="gear:texture/UI_WORLDMAP%s%d%d.TGA" style="left: %ddp; top: %ddp; width: %ddp; height: %ddp;"/>'):format(
                    r < 3 and 'UW' or 'X', r < 3 and r or r - 3, c, x0, y0, x1 - x0, y1 - y0)
            end
        end
    end
    doc:html('#kacheln', table.concat(t))
    local d = M.daten()
    local function platz(tx, ty) local x, y = auf_karte(tx, ty); return ox + x * m, oy + y * m end
    t = {}
    local zahl, rest = 0, 0
    for _, s in ipairs(d.weg) do
        local lx, ly
        for i = 1, #s, 2 do
            local x, y = platz(s[i], s[i + 1])
            if not lx then rest = 0 end
            local wx, wy = x - (lx or x), y - (ly or y)
            local w = math.sqrt(wx * wx + wy * wy)
            local p = lx and rest or 0
            while p <= w do
                local q = w > 0 and p / w or 0
                local px, py = (lx or x) + wx * q, (ly or y) + wy * q
                if px > 2 and py > 2 and px < KB - 4 and py < KH - 4 and zahl < 900 then
                    zahl = zahl + 1
                    t[#t + 1] = ('<div class="punkt" style="left: %.1fdp; top: %.1fdp;"></div>'):format(px - 2, py - 2)
                end
                p = p + 8
            end
            rest = p - w
            lx, ly = x, y
        end
    end
    local belegt = {}
    for _, o in ipairs(E.stationen()) do local x, y = platz(o[3], o[4]); belegt[#belegt + 1] = {x - 8, x + 8, y} end
    local w = d.weg[#d.weg]
    if w then local x, y = platz(w[#w - 1], w[#w]); belegt[#belegt + 1] = {x - 8, x + 8, y} end
    for i, o in ipairs(E.stationen()) do
        local x, y = platz(o[3], o[4])
        if x > 8 and y > 8 and x < KB - 8 and y < KH - 8 then
            t[#t + 1] = ('<div class="ort" style="left: %ddp; top: %ddp;">%d</div>'):format(x - 9, y - 9, i)
            local name = gear.fmt.fit(o[2], 24)
            for _, rechts in ipairs{x < KB - 150, x >= KB - 150} do
                local n0 = rechts and x + 11 or x - 11 - #name * 8
                local n1, frei = n0 + #name * 8, n0 >= 0 and n0 + #name * 8 <= KB
                for _, b in ipairs(belegt) do if n0 < b[2] and n1 > b[1] and math.abs(y - b[3]) < 18 then frei = false end end
                if frei then
                    belegt[#belegt + 1] = {n0, n1, y}
                    t[#t + 1] = ('<div class="ortsname" style="%s: %ddp; top: %ddp;">%s</div>'):format(rechts and 'left' or 'right', rechts and x + 11 or KB - x + 11, y - 9, esc(name))
                    break
                end
            end
        end
    end
    if w then
        local x, y = platz(w[#w - 1], w[#w])
        if x > 8 and y > 8 and x < KB - 8 and y < KH - 8 then t[#t + 1] = ('<div class="hier" style="left: %ddp; top: %ddp;"></div>'):format(x - 7, y - 7) end
    end
    doc:html('#weg', table.concat(t))
    M.punkte = zahl

    t = {('<div class="kname">%s</div>'):format(esc(L.stationen))}
    local st = E.stationen()
    for i, o in ipairs(st) do
        t[#t + 1] = ('<div class="station"><span class="snr">%d</span><div class="sname">%s</div><div class="szeit">%s</div></div>'):format(i, esc(gear.fmt.fit(o[2], 30)),
            esc(o[5] < 5 and L.sofort or L.nach:format(X.dauer(o[5]))))
    end
    if #st == 0 then t[#t + 1] = '<div class="absatz">' .. esc(L.keine_stationen) .. '</div>' end
    doc:html('#stationen', table.concat(t))
end

local function male(frisch)
    schmutzig, war_leer = false, M.daten().name == nil
    for _, r in ipairs{'buch', 'zahlen', 'reise'} do
        doc:class('#tab-' .. r, 'on', reiter == r)
        doc:class('#seite-' .. r, 'offen', reiter == r)
        doc:class('#leiste-' .. r, 'offen', reiter == r)
    end
    if reiter == 'buch' then male_buch(frisch)
    elseif reiter == 'zahlen' then male_zahlen()
    else
        if not karte.fertig then karte.fertig = true; karte_weg() end
        male_karte()
    end
    doc:style('#blattzahl', 'visibility', reiter == 'buch' and buch ~= nil and 'visible' or 'hidden')
end

local function beschriften()
    for id, k in pairs{titel = 'titel', ['tab-buch'] = 'buch', ['tab-zahlen'] = 'zahlen', ['tab-reise'] = 'reise', zurueck = 'zurueck', weiter = 'weiter', inhalt = 'inhalt',
        kopieren = 'kopieren', webseite = 'webseite', ['k-weg'] = 'k_weg', ['k-ganz'] = 'k_ganz', ['k-naeher'] = 'k_naeher', ['k-weiter'] = 'k_weiter', hinweis = 'hinweis_leer'} do
        doc:text('#' .. id, L[k])
    end
end

local HINWEIS = {zu = 'h_zu', ['tab-buch'] = 'h_buch', ['tab-zahlen'] = 'h_zahlen', ['tab-reise'] = 'h_reise', zurueck = 'h_zurueck', weiter = 'h_weiter', inhalt = 'h_inhalt',
    kopieren = 'h_kopieren', webseite = 'h_webseite', ['k-weg'] = 'h_weg', ['k-ganz'] = 'h_ganz', ['k-naeher'] = 'h_naeher', ['k-weiter'] = 'h_kweiter', karte = 'h_karte'}
local function hinweis(id)
    if meldung_bis > 0 then return end
    local k = HINWEIS[id] or id:match('^kap%-') and 'h_kapitel'
    doc:text('#hinweis', k and L[k] or L.hinweis_leer)
end
local function melde(text)
    doc:text('#hinweis', text)
    doc:class('#hinweis', 'wichtig', true)
    meldung_bis = gear.time() + 7
end

local function schliessen()
    offen = false
    ui.capture_keys(false)
end

M.bei_tod = function() if offen then schliessen() end end

local function lade()
    local fehler
    doc, fehler = ui.rml.load('ui/chronik.rml', {dp = true})
    if not doc then gear.log('Chronik: ' .. tostring(fehler)); offen = false; return end
    beschriften()
    local function klick(id, was) doc:on(id, 'click', guard(id, was)) end
    klick('#zu', schliessen)
    for _, r in ipairs{'buch', 'zahlen', 'reise'} do klick('#tab-' .. r, function() reiter = r; schmutzig = true end) end
    klick('#zurueck', function() blaettern(-1) end)
    klick('#weiter', function() blaettern(1) end)
    klick('#inhalt', function() verzeichnis = not verzeichnis; schmutzig = true end)
    klick('#kopieren', function() melde(gear.clipboard.set(E.text()) and L.kopiert or L.kopier_fehler) end)
    klick('#webseite', function() melde(A.schreibe() and L.gesichert or L.sicher_fehler) end)
    klick('#k-weg', function() karte_weg(); male_karte() end)
    klick('#k-ganz', function() karte_ganz(); male_karte() end)
    klick('#k-naeher', function() karte.m = math.min(4, karte.m * 1.5); male_karte() end)
    klick('#k-weiter', function() karte.m = math.max(KH / 2816, karte.m / 1.5); male_karte() end)
    klick('#karte', function()
        local r = doc:query('#karte'):rect()
        local mx, my = ui.mouse()
        if not r or r.w <= 0 then return end
        karte.x = karte.x + ((mx - r.x) / r.w * KB - KB / 2) / karte.m
        karte.y = karte.y + ((my - r.y) / r.h * KH - KH / 2) / karte.m
        male_karte()
    end)
    doc:on('.kapitel', 'click', guard('kapitel', function(e) verzeichnis = false; setze_kapitel(tonumber(e.current:match('%d+')), 'anfang'); schmutzig = true end))
    for _, wahl in ipairs{'button', 'a', '#karte'} do doc:on(wahl, 'mouseover', guard('hinweis', function(e) hinweis(e.current) end)) end
end

local function aufschlagen()
    gear.emit('ancaria.fenster', 'chronik')
    offen, schmutzig, verzeichnis = true, true, false
    buch, karte.fertig = nil, false
end

local function eintrag()
    gear.emit('ancaria.eintrag', {id = 'chronik', reihenfolge = 51, ereignis = 'ancaria.chronik.oeffnen',
        de = {titel = 'Heldenchronik', text = 'Was dein Held erlebt hat: als Buch, in Zahlen und auf der Karte.'},
        en = {titel = 'Hero\'s Chronicle', text = 'What your hero has lived through: as a book, in numbers and on the map.'}})
end
gear.on('load', guard('load', eintrag))
gear.on('ancaria.suche', guard('suche', eintrag))
gear.on('ancaria.chronik.oeffnen', guard('oeffnen', aufschlagen))
gear.on('ancaria.chronik.text', guard('text', function(antwort) if type(antwort) == 'table' then antwort.text, antwort.daten, antwort.mitschrift, antwort.ausgabe, antwort.offen = E.text(), M.daten(), M, A, offen end end))
gear.keys.on('fenster', guard('taste', function() if offen then schliessen() elseif gear.world.hero() then aufschlagen() end end))
gear.on('ancaria.fenster', guard('platz', function(wer) if wer ~= 'chronik' and offen then schliessen() end end))
gear.on('session.stop', guard('stop', schliessen))
gear.on('unload', function() ui.capture_keys(false) end)
gear.on('savegame.changed', guard('stand', function() if offen then schliessen() end end))
gear.on('settings.changed', guard('einstellung', function(id)
    if id == 'sprache' then
        if doc then doc:close(); doc = nil end
        buch = nil
    end
    schmutzig = true
end))
local function auffrischen() if gear.settings.get('webseite') and M.daten().name then A.schreibe() end end
gear.on('game.saved', guard('webseite', auffrischen)); gear.on('ancaria.gespeichert', guard('webseite', auffrischen))
gear.on('game.saved_other', guard('webseite2', auffrischen))

gear.on('draw', guard('draw', function(z)
    if type(z) ~= 'table' or z.mode ~= 'game' or z.exclusive or z.escape_menu or not offen then return end
    if not doc then lade(); if not doc then return end; schmutzig = true end
    ui.capture_keys(true)
    if ui.key_pressed('escape') or ui.back_pressed() then return schliessen() end
    if meldung_bis > 0 and gear.time() > meldung_bis then meldung_bis = 0; doc:class('#hinweis', 'wichtig', false); doc:text('#hinweis', L.hinweis_leer) end
    if schmutzig or war_leer and M.daten().name then male() end
    if reiter == 'buch' and messen > 0 then
        messen = messen - 1
        if messen == 0 then verteile(); male_seiten() end
    end
    doc:draw({layer = 'top'})
    if zeige_kapitel > 0 then zeige_kapitel = zeige_kapitel - 1; if zeige_kapitel == 0 and verzeichnis then kapitel_in_sicht() end end
end))
