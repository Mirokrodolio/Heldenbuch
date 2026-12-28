require 'schnellladen'
local S, Z, X, K, T = require('spiel'), require('wort'), require('mischung'), require('karte'), require('texte')
local L, ui, guard, esc = T.L, gear.ui, gear.guard, gear.kit.esc

local offen, doc, frage = false, nil, nil
local seite = 'wahl'
local gewuerfelt = false
local wahl = {wort = '', wild = false, gegner = true, ware = true, beute = true}
local naechste, meldung_bis, fehler_text = 0, 0, ''
local function d() return S.d() end
local function melde(t) if gear.settings.get('meldung') and not offen then gear.toast.show(L.titel, t) end end
local function name_von(typ) return gear.data.object_types:display_name(typ) or gear.data.object_types:name(typ) or tostring(typ) end

local function was_text()
    local t = {}
    if d().gegner then t[#t + 1] = L.w_gegner .. ' (' .. (d().wild and L.wild or L.gerecht):lower() .. ')' end
    if d().ware then t[#t + 1] = L.w_ware end
    if d().beute then t[#t + 1] = L.w_beute end
    return table.concat(t, ', ')
end
local function zeilen()
    local k = K.k()
    local held = {k.held}
    if k.klasse then held[#held + 1] = L.klassen[k.klasse] or k.klasse end
    held[#held + 1] = k.von == k.bis and L.stufe:format(k.bis) or L.stufe_von:format(k.von, k.bis)
    if k.grad then held[#held + 1] = L.grade[k.grad] end
    return {
        {L.z_siege, T.zahl(k.siege), true}, {L.z_zeit, K.zeit(k.zeit) .. ' h'}, {L.z_tode, T.zahl(K.tode())},
        {L.z_fund, k.fund and ('%s (%s)'):format(name_von(k.fund.typ), L.guete[k.fund.art] or k.fund.art) or L.kein_fund},
        {L.z_held, table.concat(held, ', ')}, {L.z_was, was_text()}, {L.z_zeichen, K.zeichen()},
    }
end
local function kopf()
    local k = K.k()
    if not k.woche then return L.karte end
    local j, w = k.woche:match('(%d+)%-(%d+)')
    return L.karte_woche:format(tonumber(w), tonumber(j))
end
local function kartentext()
    local t = {L.titel:upper() .. ' · ' .. kopf(), L.z_wort .. ': ' .. d().wort}
    for _, z in ipairs(zeilen()) do t[#t + 1] = z[1] .. ': ' .. z[2] end
    if K.k().woche then t[#t + 1] = K.k().fertig and L.fertig or L.rest:format(math.ceil(K.WOCHE_MIN - K.k().zeit / 60)) end
    return table.concat(t, '\r\n')
end

local function starten(wort, woche)
    local s = d()
    s.wort, s.an = wort, true
    if woche then s.wild, s.gegner, s.ware, s.beute = false, true, true, true
    else s.wild, s.gegner, s.ware, s.beute = wahl.wild, wahl.gegner, wahl.ware, wahl.beute end
    K.neu(woche)
    S.alles_mischen()
    seite, fehler_text = 'karte', ''
    melde(L.m_an:format(wort))
end
local function starten_fragen(wort, woche)
    fehler_text = ''
    if not S.aktiv() then fehler_text = L.mp; return end
    if wort == '' then fehler_text = L.kein_wort; return end
    if not woche and not (wahl.gegner or wahl.ware or wahl.beute) then fehler_text = L.nichts_gewaehlt; return end
    local k = K.k()
    if k and k.siege > 0 then
        frage = gear.kit.confirm{title = L.k_frage, text = L.frage:format(d().wort, k.siege), yes = L.ja, no = L.nein,
            on_result = guard('frage', function(ja) if ja then starten(wort, woche); naechste = 0 end end)}
    else starten(wort, woche) end
end
local function aus()
    d().an = false
    S.zurueckgeben()
    melde(L.m_aus)
end
local function an()
    d().an = true
    S.alles_mischen()
    melde(L.m_an:format(d().wort))
end

local gezeigt = {}
local function text(sel, t) if gezeigt[sel] ~= t then gezeigt[sel] = t; doc:text(sel, t) end end
local function html(sel, t) if gezeigt[sel] ~= t then gezeigt[sel] = t; doc:html(sel, t) end end

local function male_wahl()
    for _, w in ipairs{'gegner', 'ware', 'beute'} do doc:class('#was-' .. w, 'an', wahl[w]) end
    doc:class('#arten', 'aus', not wahl.gegner)
    doc:class('#art-gerecht', 'an', not wahl.wild); doc:class('#art-wild', 'an', wahl.wild)
    text('#wochenwort', (Z.woche()))
    doc:style('#abbrechen', 'visibility', K.k() and 'visible' or 'hidden')
    text('#fehler', fehler_text)
end
local function male_karte()
    local k = K.k()
    text('#kartenkopf', kopf()); text('#kartenwort', d().wort)
    doc:class('#kartenwort', 'lang', #d().wort > 17)
    local t = {}
    for _, z in ipairs(zeilen()) do t[#t + 1] = ('<div class="zeile%s"><div class="was">%s</div><div class="wert">%s</div></div>'):format(z[3] and ' dick' or '', esc(z[1]), esc(z[2])) end
    html('#zeilen', table.concat(t))
    local s = d().an and '<span class="an">' .. esc(L.laeuft) .. '</span>' or esc(L.aus)
    if k.woche then s = s .. '<br/>' .. esc(k.fertig and L.fertig or L.rest:format(math.ceil(K.WOCHE_MIN - k.zeit / 60))) end
    if not S.aktiv() then s = esc(L.mp) end
    html('#zustand', s)
    text('#schalten', d().an and L.ausschalten or L.einschalten)
    local h = {}
    for _, b in ipairs(S.beispiele(4)) do h[#h + 1] = esc(L.statt:format(name_von(b[2]), name_von(b[1]))) end
    html('#hier', d().an and (#h > 0 and table.concat(h, '<br/>') or esc(L.hier_nichts)) or '')
    doc:style('#k-hier', 'visibility', d().an and 'visible' or 'hidden')
end
local function male()
    if seite == 'karte' and not K.k() then seite = 'wahl' end
    doc:class('#seite-wahl', 'offen', seite == 'wahl'); doc:class('#seite-karte', 'offen', seite == 'karte')
    if seite == 'wahl' then male_wahl() else male_karte() end
end

local function hinweis(satz, gut)
    text('#hinweis', satz or L.hinweis); doc:class('#hinweis', 'gut', gut == true)
end
local HINWEIS = {zu = 'h_zu', wort = 'h_wort', wuerfeln = 'h_wuerfeln', ['was-gegner'] = 'h_gegner', ['was-ware'] = 'h_ware', ['was-beute'] = 'h_beute', ['art-gerecht'] = 'h_gerecht',
    ['art-wild'] = 'h_wild', los = 'h_los', abbrechen = 'h_abbrechen', ['woche-los'] = 'h_woche', kopieren = 'h_kopieren', neues = 'h_neues'}

local function beschriften()
    for id, k in pairs{titel = 'titel', ['k-wort'] = 'k_wort', wuerfeln = 'wuerfeln', ['s-wort'] = 's_wort', ['k-was'] = 'k_was', ['w-gegner'] = 'w_gegner', ['s-gegner'] = 's_gegner', ['art-gerecht'] = 'gerecht',
        ['art-wild'] = 'wild', ['w-ware'] = 'w_ware', ['s-ware'] = 's_ware', ['w-beute'] = 'w_beute', ['s-beute'] = 's_beute', ['k-woche'] = 'k_woche', ['s-woche'] = 's_woche', ['woche-los'] = 'woche_los',
        los = 'los', abbrechen = 'abbrechen', kopieren = 'kopieren', neues = 'neues', ['k-hier'] = 'k_hier'} do text('#' .. id, L[k]) end
    doc:attr('#wort', 'placeholder', L.eingabe)
    hinweis()
end

local function schliessen()
    offen = false
    if frage then frage:cancel(); frage = nil end
    if doc then doc:query('#wort'):focus(false) end
end
local function oeffnen()
    offen, naechste, fehler_text = true, 0, ''
    seite = K.k() and 'karte' or 'wahl'
end

local function lade()
    local fehler
    doc, fehler = ui.rml.load('ui/fenster.rml', {dp = true}); gezeigt = {}
    if not doc then gear.log('Zufalls-Ancaria: ' .. tostring(fehler)); offen = false; return end
    beschriften()
    doc:value('#wort', wahl.wort)
    local function klick(id, fn) doc:on('#' .. id, 'click', guard(id, function()
        local alt = seite; fn(); naechste = 0
        if seite ~= alt then meldung_bis = 0; hinweis() end
    end)) end
    klick('zu', schliessen)
    local function mischen() wahl.wort = Z.sauber(wahl.wort); doc:value('#wort', wahl.wort); starten_fragen(wahl.wort) end
    doc:on('#wort', 'change', guard('wort', function(e)
        wahl.wort = e.params.value or doc:value('#wort') or ''
        if e.params.linebreak == '1' or e.params.linebreak == 'true' then mischen(); naechste = 0
        elseif fehler_text ~= '' and wahl.wort ~= '' then fehler_text = ''; text('#fehler', '') end
    end))
    klick('wuerfeln', function() fehler_text = ''; wahl.wort = Z.wuerfeln(T.deutsch()); doc:value('#wort', wahl.wort); gewuerfelt = true end)
    doc:on('#wort', 'focus', guard('feld', function() if gewuerfelt then gewuerfelt = false; wahl.wort = ''; doc:value('#wort', '') end end))
    for _, w in ipairs{'gegner', 'ware', 'beute'} do klick('was-' .. w, function() wahl[w] = not wahl[w]; fehler_text = '' end) end
    klick('art-gerecht', function() wahl.wild = false end)
    klick('art-wild', function() wahl.wild = true end)
    klick('los', mischen)
    klick('woche-los', function() local w, s = Z.woche(); starten_fragen(w, s) end)
    klick('abbrechen', function() seite = 'karte' end)
    klick('neues', function() seite = 'wahl'; wahl.wort = ''; doc:value('#wort', '') end)
    klick('schalten', function() if d().an then aus() else an() end end)
    klick('kopieren', function()
        local ok = gear.clipboard.set(kartentext())
        hinweis(ok and L.kopiert or L.kopierfehler, ok); meldung_bis = gear.time() + 5
    end)
    local function erklaere(e)
        if meldung_bis > gear.time() then return end
        local k = e.current == 'schalten' and (d().an and 'h_ausschalten' or 'h_einschalten') or HINWEIS[e.current]
        hinweis(k and L[k])
    end
    doc:on('button', 'mouseover', guard('hinweis', erklaere))
    doc:on('input', 'mouseover', guard('hinweis', erklaere))
end

local function eintrag()
    gear.emit('ancaria.eintrag', {id = 'zufall', reihenfolge = 70, ereignis = 'ancaria.zufall.oeffnen',
        de = {titel = T.alle.de.titel, text = T.alle.de.menue}, en = {titel = T.alle.en.titel, text = T.alle.en.menue}})
end
gear.on('load', guard('load', eintrag))
gear.on('ancaria.suche', guard('suche', eintrag))
gear.on('ancaria.zufall.oeffnen', guard('oeffnen', oeffnen))
gear.keys.on('fenster', guard('taste', function() if offen then schliessen() else oeffnen() end end))

gear.on('ancaria.zufall.frage', guard('frage', function(t)
    if type(t) ~= 'table' then return end
    if t.sprache then T.auto = t.sprache == 'de'; if doc then doc:close(); doc = nil end end
    local s = d()
    t.an, t.wort, t.wild, t.karte, t.zahl, t.anzahl, t.zeichen = s.an, s.wort, s.wild, K.k(), S.zahl, S.anzahl(), s.wort ~= '' and K.zeichen() or nil
    t.schlicht, t.verzaubert = S.schlicht()
    t.tode, t.text, t.laden, t.meine = K.tode(), K.k() and kartentext() or nil, S.letzter_laden, S.liste()
end))

gear.on('ancaria.zufall.arten', guard('arten', function(t)
    for i, n in ipairs(X.ARTEN) do t[i] = n end
    t.hinstellen = S.probe
end))

gear.on('creature.created', guard('erzeugt', S.erzeugt))
gear.on('simulation.tick', guard('tick', function(dt)
    S.tick(dt)
    if K.tick(dt) == 'fertig' then melde(L.m_fertig:format(K.k().siege)) end
end))
gear.on('kill.recorded', guard('sieg', K.sieg))
gear.on('drops.roll', guard('wurf', S.wurf))
gear.on('drops.select', guard('beute', S.fund))
gear.on('shop.stock', guard('laden', S.laden))
gear.on('savegame.saving', guard('sichern', S.sichern))
gear.on('savegame.changed', guard('stand', K.neu_geladen))
gear.on('unload', guard('weg', function() if S.aktiv() and d().an then S.zurueckgeben(true) end; S.merken() end))
gear.on('session.stop', guard('stop', schliessen))
gear.on('settings.changed', guard('einstellung', function(id)
    if id == 'sprache' and doc then doc:close(); doc = nil end
    naechste = 0
end))

gear.on('draw', guard('draw', function(z)
    if frage and type(z) == 'table' and z.escape_menu then frage:cancel(); frage = nil end
    if type(z) ~= 'table' or z.mode ~= 'game' or z.exclusive or z.escape_menu or not offen then return end
    if not doc then lade(); if not doc then return end; naechste = 0 end
    local jetzt = gear.time()
    if jetzt >= naechste then
        naechste = jetzt + 1
        if meldung_bis > 0 and jetzt > meldung_bis then meldung_bis = 0; hinweis() end
        male()
    end
    doc:class('#zufall', 'dunkel', frage ~= nil and frage:open())
    doc:draw({layer = 'top'})
    if frage then if frage:open() then frage:draw() else frage = nil end end
end))
