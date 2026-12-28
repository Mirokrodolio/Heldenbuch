local K, X, B, G = require 'kern', require 'texte', require 'beute', require 'kampf'
local ui, guard = gear.ui, gear.guard
local esc = gear.kit.esc
local F = {offen = false, seite = 'start'}

local doc, L
local schmutzig, kopiert_bis = true, 0
local prefs = gear.store.file('auswahl.json', {ort = 'kolosseum', stufe = 1}, {every = 5})
local wahl = {saat = nil}
local eingabe = {text = '', c = nil, warum = 'leer', karte = nil}
local liste_alle = false
local zeilen = {}

local function wuerfle()
    wahl.saat = K.zufall(('%s/%s/%s'):format(os.time(), gear.time(), math.random()))(0, 2 ^ 30 - 1)
end
local function code()
    if not wahl.saat then wuerfle() end
    local ort = G.ORT_ID[prefs.data.ort] or G.ORTE[1]
    local stufe = math.max(0, math.min(3, tonumber(prefs.data.stufe) or 1))
    return K.lies_code(K.code(wahl.saat, ort.nr, stufe))
end
F.code = code

local function knopf(id, text, klasse) return ('<button id="%s"%s>%s</button>'):format(id, klasse and ' class="' .. klasse .. '"' or '', esc(text)) end
local function dinge(n) return n == 1 and L.dinge1 or L.dinge:format(n) end
local function beute_text(gold, n)
    local t = {}
    if gold > 0 then t[#t + 1] = L.goldmenge:format(X.zahl(gold)) end
    if n > 0 then t[#t + 1] = dinge(n) end
    return #t > 0 and table.concat(t, ', ') or L.p_leer
end

local male = {}

function male.start()
    local function k(id, bild, name, satz, letzte)
        return ('<button class="kachel gross%s" id="%s"><img src="../bilder/%s.jpg"/><span class="name">%s</span><span class="satz">%s</span></button>'):format(letzte and ' letzte' or '', id, bild, esc(name), esc(satz))
    end
    local d = B.d()
    local voll = d.truhe.gold > 0 or #d.truhe.dinge > 0
    doc:html('#s-start', '<div class="reihe">' .. k('k-kampf', 'k_kampf', L.kaempfen, L.kaempfen_t) .. k('k-code', 'k_code', L.code, L.code_t) .. k('k-liste', 'k_liste', L.liste, L.liste_t, true) .. '</div>'
        .. ('<div id="truhe" class="%s"><span>%s</span>%s</div>'):format(voll and 'an' or '', esc(F.truhe_text or L.truhe:format(beute_text(d.truhe.gold, #d.truhe.dinge))), knopf('truhe-holen', L.truhe_holen, 'knopf')))
end

function male.wahl()
    local c = code()
    local t = {'<div class="ueber">', esc(L.wahl_ort), '</div><div class="orte">'}
    for i, o in ipairs(G.ORTE) do
        t[#t + 1] = ('<button class="kachel ort%s%s" id="ort-%s"><img src="../bilder/%s.jpg"/><span class="name">%s</span><span class="satz">%s</span></button>'):format(
            i % 3 == 0 and ' letzte' or '', o.id == prefs.data.ort and ' an' or '', o.id, o.id, esc(L.orte[o.id]), esc(L.orte_t[o.id]))
    end
    t[#t + 1] = '</div><div class="ueber">' .. esc(L.wahl_stufe) .. '</div><div class="stufen">'
    for i = 0, 3 do
        t[#t + 1] = ('<button class="kachel stufe%s%s" id="stufe-%d"><span class="name">%s</span></button>'):format(i == 3 and ' letzte' or '', i == c.stufe and ' an' or '', i, esc(L.stufen[i]))
    end
    local themen = {}
    for w = 1, 4 do themen[w] = L.themen[K.welle(c, w).thema.id] end
    local boss = K.welle(c, 5).boss
    themen = esc(L.erste:format(table.concat(themen, ', '))) .. '  ·  ' .. esc(L.p_boss:format(X.sprache() == 'de' and boss.de or boss.en))
    t[#t + 1] = ('</div><div id="stufe-satz">%s</div><div class="codezeile"><span class="was">%s</span><span class="codetext">%s</span>%s%s</div><div class="themen">%s</div>'):format(
        esc(L.stufen_t[c.stufe]), esc(L.dein_code), c.code, knopf('kopieren', kopiert_bis > 0 and L.kopiert or L.kopieren), knopf('zufall', L.zufall), themen)
    t[#t + 1] = '<div class="leiste">' .. knopf('zurueck', L.zurueck) .. ('<span class="rot" id="grund">%s</span>'):format(esc(F.grund and L[F.grund] or '')) .. '<div class="rechts">' .. knopf('los', L.los, 'wichtig') .. '</div></div>'
    doc:html('#s-wahl', table.concat(t))
end

local function antwort()
    local e = eingabe
    local t
    if not e.c then
        t = ('<span class="%s">%s</span>'):format(e.warum == 'leer' and 'klein' or 'rot', esc(L['f_' .. (e.warum or 'leer')]))
    else
        local ort = G.ORT_NR[e.c.ort] or G.ORTE[1]
        t = ('<span class="gruen">%s</span>  <span class="gold">%s</span><br/>%s'):format(esc(L.code_gut), e.c.code, esc(L.code_was:format(L.orte[ort.id], L.stufen[e.c.stufe])))
        if e.karte then
            if e.karte.echt then t = t .. '<br/>' .. esc(L.karte_gut:format(e.karte.held, e.karte.stufe, e.karte.welle, X.zahl(e.karte.punkte)))
            else t = t .. '<br/><span class="rot">' .. esc(L.karte_schlecht) .. '</span>' end
        end
        if F.grund then t = t .. '<br/><span class="rot">' .. esc(L[F.grund]) .. '</span>' end
    end
    doc:html('#code-antwort', t)
    doc:class('#spielen', 'aus', not e.c)
end
local function lies(text)
    eingabe.text = text or ''
    eingabe.c, eingabe.warum, eingabe.karte = K.lies(eingabe.text)
    F.grund = nil
    antwort()
end
F.lies = lies
function male.code()
    doc:text('#code-frage', L.code_frage); doc:text('#einfuegen', L.einfuegen); doc:text('#code-zurueck', L.zurueck); doc:text('#spielen', L.spielen)
    doc:attr('#feld', 'placeholder', L.code_feld)
    antwort()
end

function male.liste()
    local h = gear.world.hero()
    local ich = h and h:name()
    if not ich then liste_alle = true end
    zeilen = {}
    local alle = G.liste.data.helden or {}
    if liste_alle then
        for _, l in pairs(alle) do for _, e in ipairs(l) do zeilen[#zeilen + 1] = e end end
        table.sort(zeilen, function(a, b) if a.punkte ~= b.punkte then return a.punkte > b.punkte end return (a.zeit or 0) < (b.zeit or 0) end)
        while #zeilen > 30 do table.remove(zeilen) end
    else for _, e in ipairs(alle[ich] or {}) do zeilen[#zeilen + 1] = e end end
    local t = {'<div class="tabs">', ich and knopf('l-held', ich, not liste_alle and 'an' or nil) or '', knopf('l-alle', L.alle_helden, liste_alle and 'an' or nil), '</div>'}
    if #zeilen == 0 then t[#t + 1] = '<div class="leer">' .. esc(L.l_leer) .. '</div>'
    else
        t[#t + 1] = ('<div class="kopfzeile"><span class="s1"></span><span class="s2">%s</span><span class="s3">%s</span><span class="s4">%s</span><span class="s5">%s</span></div><div id="tafel" data-nav-scroll="">'):format(esc(L.l_held), esc(L.l_punkte), esc(L.l_wellen), esc(L.l_ort))
        for i, e in ipairs(zeilen) do
            local c = K.lies_code(e.code)
            local ort = c and G.ORT_NR[c.ort]
            t[#t + 1] = ('<div class="zeile%s"><span class="s1">%d.</span><span class="s2">%s</span><span class="s3 gold">%s</span><span class="s4">%d</span><span class="s5">%s, %s<br/>%s</span><span class="s6">%s%s</span></div>'):format(i == 1 and ' erste' or '', i,
                esc(('%s (%d)'):format(e.held, e.stufe or 0)), X.zahl(e.punkte), e.welle, esc(ort and L.orte[ort.id] or '?'), esc(c and L.stufen[c.stufe] or '?'), esc(e.code), knopf('nochmal-' .. i, L.nochmal), knopf('zkarte-' .. i, F.kopiert_zeile == i and L.kopiert or L.karte_kopieren))
        end
        t[#t + 1] = '</div>'
    end
    t[#t + 1] = '<div class="leiste">' .. knopf('zurueck', L.zurueck) .. '</div>'
    doc:html('#s-liste', table.concat(t))
end

function male.lauf()
    local l = G.lauf
    if not l then return end
    doc:html('#s-lauf', ('<div id="lauf-text">%s<br/><br/><span class="gold">%s</span><br/>%s: %s<br/>%s: %s<br/><br/><span class="klein">%s</span></div>'):format(esc(L.lauf_t), esc(l.welle > 0 and L.a_welle:format(l.welle) or ''), esc(L.p_punkte), X.zahl(l.punkte),
        esc(L.p_beute), esc(beute_text(l.gold, #l.dinge)), esc(L.aufgeben_t)) .. '<div class="leiste">' .. knopf('r-auf', L.aufgeben) .. '<div class="rechts">' .. knopf('r-weiter', L.weiter, 'wichtig') .. '</div></div>')
end

local ZEICHEN = {gold = 'paid', kraft = 'bolt', schutz = 'shield', eile = 'play-arrow', kugeln = 'favorite', beute = 'sell'}
local RANG = {normal = 'efefef', magic = 'a0a0ff', rare = 'f0e040', unique = 'c19a33', set = '50d050'}
function male.pause()
    local l = G.lauf
    if not l or l.phase ~= 'pause' then return end
    local h = l.held
    local t = {('<div class="stand"><span class="f">%s<span class="w">%s</span></span><span class="f">%s<span class="w">+ %s</span></span><span class="f">%s<span class="w">%s</span></span><span class="f">%s<span class="w" id="p-leben">%d / %d</span></span></div>'):format(
        esc(L.p_punkte), X.zahl(l.punkte), esc(L.p_zeit:format(math.floor(l.dauer + 0.5))), X.zahl(l.bonus or 0), esc(L.p_beute), esc(beute_text(l.gold, #l.dinge)), esc(L.leben), h:hp(), h:max_hp())}
    t[#t + 1] = '<div class="ueber">' .. esc(l.gewaehlt and L.p_gewaehlt or L.p_wahl) .. '</div><div class="reihe">'
    for i, k in ipairs(l.lohn) do
        local bild, name, satz
        if k.art == 'ding' then
            bild = ('<img src="gear:item/%d"/>'):format(k.typ)
            local z = {}
            local passt = #F.lohn_name(k) > 30 and 5 or 6
            for n = 2, #k.zeilen do
                local s = k.zeilen[n]
                if #z < passt and not s.text:find('^Preis:') and not s.text:find('^Price:') then z[#z + 1] = ('<span class="z" style="color: #%s;">%s</span>'):format(s.farbe or 'c8c0a8', esc(s.text)) end
            end
            name = ('<span class="name" style="color: #%s;">%s</span>'):format(RANG[k.rang] or 'efefef', esc(F.lohn_name(k)))
            satz = table.concat(z)
        else
            bild = ('<span class="zeichen icon icon-%s"></span>'):format(ZEICHEN[k.segen or 'gold'] or 'star')
            name = '<span class="name">' .. esc(F.lohn_name(k)) .. '</span>'
            satz = '<span class="satz">' .. esc(k.art == 'gold' and L.gold_karte_t:format(X.zahl(k.gold)) or L.segen_t[k.segen]) .. '</span>'
        end
        local preis = l.gewaehlt and not k.genommen and G.preis(k)
        local klasse, unten = '', L.p_nimm
        if k.genommen then klasse, unten = ' an', L.p_hast
        elseif preis and l.gold >= preis then unten = L.p_kauf:format(X.zahl(preis))
        elseif l.gewaehlt then klasse, unten = ' weg', preis and L.p_teuer:format(X.zahl(preis)) or '' end
        t[#t + 1] = ('<button class="kachel lohn%s%s" id="lohn-%d"><span class="bildfeld">%s</span>%s%s<span class="tat">%s</span></button>'):format(i == 3 and ' letzte' or '', klasse, i, bild, name, satz, esc(unten))
    end
    local n = K.welle(l.c, l.welle + 1)
    local regeln = {}
    for _, r in ipairs(K.REGELN) do if n.regeln[r] then regeln[#regeln + 1] = L.regeln[r] .. ' (' .. L.regeln_t[r]:gsub('%.$', '') .. ')' end end
    t[#t + 1] = ('</div><div class="vorschau"><img src="gear:image/%d"/><div><div class="t">%s, %s</div><div class="u">%s</div></div></div>'):format(n.thema.bild, esc(L.p_naechste:format(l.welle + 1)), esc(L.themen[n.thema.id]),
        (n.boss and '<span class="rot">' .. esc(L.p_boss:format(X.sprache() == 'de' and n.boss.de or n.boss.en)) .. '</span>  ·  ' or '') .. esc(#regeln > 0 and L[#regeln > 1 and 'p_regeln2' or 'p_regeln']:format(table.concat(regeln, ', ')) or L.p_keine_regeln))
    local voll = h:hp() >= h:max_hp()
    t[#t + 1] = '<div class="leiste">' .. knopf('raus', L.p_raus) .. '<div class="rechts">' .. knopf('heilen', voll and L.geheilt or L.heilen, voll and 'aus' or nil) .. knopf('weiter', L.p_weiter:format(l.welle + 1), 'wichtig') .. '</div></div>'
    doc:html('#s-pause', table.concat(t))
end
function F.lohn_name(k)
    if k.art == 'gold' then return L.gold_karte end
    if k.art == 'segen' then return L.segen[k.segen] end
    return k.zeilen and k.zeilen[1] and k.zeilen[1].text or '?'
end

local function karte(e) return K.karte({held = e.held, stufe = e.stufe or 0, code = e.code, welle = e.welle, punkte = e.punkte}, L) end
F.karte = karte
function male.ende()
    local e = G.ergebnis
    if not e then return end
    local function feld(name, wert) return ('<div class="feld"><span class="w">%s</span>%s</div>'):format(esc(wert), esc(name)) end
    local platz = e.rekord and L.e_rekord:format(e.held) or e.platz and L.e_platz:format(e.platz, e.held) or ''
    local z = {}
    for zeile in karte(e):gmatch('[^\r\n]+') do z[#z + 1] = esc(zeile) end
    z[1] = '<span class="kopf">' .. z[1] .. '</span>'
    doc:html('#s-ende', ('<div id="e-titel">%s</div><div id="e-satz">%s</div><div id="e-platz">%s</div><div class="werte">%s%s%s%s</div><div class="karte">%s</div><div id="e-hilfe">%s</div>'):format(esc(L['e_' .. (e.grund or 'weg')] or L.e_weg), esc((L['e_' .. (e.grund or '') .. '_t'] or '') .. (e.rest > 0 and ' ' .. L.m_rest or '')), esc(platz),
        feld(L.p_punkte, X.zahl(e.punkte)), feld(L.e_wellen, tostring(e.welle)), feld(L.e_gold, X.zahl(e.gold)), feld(L.e_dinge, tostring(e.gelegt + e.rest)), table.concat(z, '<br/>'), esc(L.e_karte_t))
        .. '<div class="leiste">' .. knopf('karte', kopiert_bis > 0 and L.kopiert or L.karte_kopieren) .. '<div class="rechts">' .. knopf('nochmal', L.e_nochmal) .. knopf('fertig', L.e_fertig, 'wichtig') .. '</div></div>')
end

local function male_alles()
    schmutzig = false
    L = X.L()
    local titel = L.titel
    if F.seite == 'pause' and G.lauf then titel = L.p_titel:format(G.lauf.welle) elseif F.seite == 'liste' then titel = L.liste elseif F.seite == 'code' then titel = L.code elseif F.seite == 'wahl' then titel = L.kaempfen end
    doc:text('#titel', titel)
    for _, s in ipairs{'start', 'wahl', 'code', 'liste', 'lauf', 'pause', 'ende'} do doc:class('#s-' .. s, 'offen', s == F.seite) end
    male[F.seite]()
    doc:text('#hinweis', L.h_leer)
end

local function zeige(seite) F.seite, F.grund, schmutzig = seite, nil, true end
F.zeige = zeige

function F.schliessen()
    if F.seite == 'ende' then G.ergebnis = nil end
    F.offen = false
    F.truhe_text, F.kopiert_zeile, kopiert_bis = nil, nil, 0
    ui.capture_keys(false)
    if doc then doc:query('#feld'):focus(false) end
end
function F.oeffnen()
    if ui.state().mode ~= 'game' then return end
    F.offen = true
    if G.lauf then zeige(G.lauf.phase == 'pause' and 'pause' or 'lauf') elseif G.ergebnis then zeige('ende') else zeige('start') end
end
function F.umschalten() if F.offen then F.schliessen() else F.oeffnen() end end

local function starte(c)
    local ok, grund = G.start(c)
    if ok then F.schliessen() else F.grund = grund; schmutzig = true end
end
local function kopiere(text)
    local ok = gear.clipboard.set(text)
    if ok then kopiert_bis = gear.time() + 2.5; schmutzig = true end
end

local KLICK = {
    zu = function() F.schliessen() end, fertig = function() F.schliessen() end, ['r-weiter'] = function() F.schliessen() end,
    ['k-kampf'] = function() zeige('wahl') end, ['k-code'] = function() zeige('code') end, ['k-liste'] = function() zeige('liste') end,
    zurueck = function() zeige('start') end, ['code-zurueck'] = function() zeige('start') end,
    los = function() starte(code()) end,
    zufall = function() wuerfle(); kopiert_bis = 0; schmutzig = true end,
    kopieren = function() kopiere(code().code) end,
    einfuegen = function() local t = gear.clipboard.get() or ''; lies(t); doc:value('#feld', eingabe.c and eingabe.c.code or (t:gsub('[\r\n]+', ' ')):sub(1, 60)) end,
    spielen = function() if eingabe.c then starte(eingabe.c); if F.grund then antwort() end end end,
    ['l-held'] = function() liste_alle = false; schmutzig = true end, ['l-alle'] = function() liste_alle = true; schmutzig = true end,
    ['r-auf'] = function() G.beende('auf'); F.schliessen() end,
    raus = function() G.beende('raus'); F.schliessen() end,
    heilen = function() G.heilen() end,
    weiter = function() G.weiter(); F.schliessen() end,
    karte = function() if G.ergebnis then kopiere(karte(G.ergebnis)) end end,
    nochmal = function() local e = G.ergebnis; if e then G.ergebnis = nil; starte(K.lies_code(e.code)); if F.offen then G.ergebnis = e end end end,
    ['truhe-holen'] = function()
        local _, rest = B.ausliefern()
        F.truhe_text = rest > 0 and L.truhe_voll or nil
        if rest == 0 then gear.toast.show(L.m_titel, L.truhe_geholt) end
        schmutzig = true
    end,
}
function F.klick(id)
    if KLICK[id] then return KLICK[id]() end
    local art, wert = id:match('^(%a+)%-(.+)$')
    if art == 'ort' then prefs.data.ort = wert; prefs:changed(); kopiert_bis = 0; schmutzig = true
    elseif art == 'stufe' then prefs.data.stufe = tonumber(wert); prefs:changed(); kopiert_bis = 0; schmutzig = true
    elseif art == 'lohn' then G.waehle(tonumber(wert)); schmutzig = true
    elseif art == 'nochmal' then local e = zeilen[tonumber(wert)]; local c = e and K.lies_code(e.code); if c then starte(c); if F.grund then gear.toast.show(L.m_titel, L[F.grund]) end end
    elseif art == 'zkarte' then local e = zeilen[tonumber(wert)]; if e then F.kopiert_zeile = tonumber(wert); kopiere(karte(e)) end end
end
local function hinweis(id)
    local art, wert = id:match('^(%a+)%-(.+)$')
    local t = L.h[id == 'code-zurueck' and 'zurueck' or id == 'truhe-holen' and 'truhe' or id]
    if not t then
        if art == 'ort' then t = L.h_ort:format(L.orte[wert] or '') .. '. ' .. (L.orte_t[wert] or '')
        elseif art == 'stufe' then t = L.h_stufe:format(L.stufen[tonumber(wert)] or '') .. '. ' .. (L.stufen_t[tonumber(wert)] or '')
        elseif art == 'lohn' then t = L.h_lohn elseif art == 'nochmal' then t = L.h_l_nochmal elseif art == 'zkarte' then t = L.h_l_karte end
    end
    doc:text('#hinweis', t or L.h_leer)
end

local function lade()
    local fehler
    doc, fehler = ui.rml.load('ui/arena.rml', {dp = true})
    if not doc then gear.log('Arena: ' .. tostring(fehler)); F.offen = false; return end
    doc:on('button', 'click', guard('arena.klick', function(e) F.klick(e.current) end))
    for _, wer in ipairs{'button', 'input'} do doc:on(wer, 'mouseover', guard('arena.hinweis', function(e) hinweis(e.current) end)) end
    doc:on('#feld', 'change', guard('arena.feld', function(e) lies(e.params.value or doc:value('#feld') or '') end))
    schmutzig = true
end
function F.neu_laden() if doc then doc:close(); doc = nil end; schmutzig = true end

local hp_alt, voll_alt
function F.zeichne()
    L = X.L()
    local l = G.lauf
    if l and l.phase == 'pause' and l.pause_gezeigt ~= l.welle then l.pause_gezeigt = l.welle; F.oeffnen() end
    if G.ergebnis and not l and not G.ergebnis.gezeigt then G.ergebnis.gezeigt = true; F.oeffnen() end
    if not F.offen then return end
    if F.seite == 'pause' and not (l and l.phase == 'pause') or F.seite == 'lauf' and (not l or l.phase == 'heim') then return F.schliessen() end
    if not doc then lade(); if not doc then return end end
    if kopiert_bis > 0 and gear.time() > kopiert_bis then kopiert_bis, F.kopiert_zeile, schmutzig = 0, nil, true end
    ui.capture_keys(true)
    if ui.key_pressed('escape') or ui.back_pressed() then
        if F.seite == 'wahl' or F.seite == 'code' or F.seite == 'liste' then zeige('start') else return F.schliessen() end
    end
    if schmutzig then male_alles(); hp_alt, voll_alt = nil, nil end
    if F.seite == 'pause' and l.held:hp() ~= hp_alt then
        hp_alt = l.held:hp()
        local voll = hp_alt >= l.held:max_hp()
        doc:text('#p-leben', ('%d / %d'):format(hp_alt, l.held:max_hp()))
        if voll ~= voll_alt then voll_alt = voll; doc:text('#heilen', voll and L.geheilt or L.heilen); doc:class('#heilen', 'aus', voll) end
    end
    doc:draw({layer = 'top'})
end
F.doc = function() return doc end

return F
