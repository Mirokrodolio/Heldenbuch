local K, X, H, S, D = require('kern'), require('texte'), require('held'), require('daten'), require('kampf')
local ui, guard, esc = gear.ui, gear.guard, gear.kit.esc
local F = {offen = false}

F.zwischen = {set = gear.clipboard.set, get = gear.clipboard.get}

local doc, edoc
local seite, blatt = 'start', 1
local schmutzig = true
local mein, stil_wahl, stil_held = nil, nil, nil
local meldung = {l = {'', ''}, r = {'', ''}}
local schau, antwort = nil, nil
local ort = 'nah'
local leute = 0
local ergebnis = nil
local hilfe_jetzt = nil
local JE_BLATT = 5

local function zitat(s) return X.L == X.en and '“' .. s .. '”' or '„' .. s .. '“' end
local function klasse_stufe(k, s) return X.L.klasse_stufe:format(X.L.klassen[k], s) end
local function bild(klasse)
    local id = H.portraet(klasse)
    return id and ('<img src="gear:image/%d"/>'):format(id) or ''
end
local function waffenname(d) return X.L.waffen[select(2, H.ausruestung(d)) or 'keine'] end
local function schwere() local s = gear.settings.get('schwere'); return D.SCHWERE[s] and s or 'normal' end
local function melde(wo, text, art) meldung[wo] = {text or '', art or ''}; schmutzig = true end

local function text_schatten(d)
    return table.concat({X.L.n_schatten:format(d.name, X.L.klassen[d.klasse], d.stufe), K.packen(d), X.L.n_anleitung}, '\n')
end
local function text_antwort(a)
    local wer = X.L.klassen[a.klasse]
    local satz = a.sieg and X.L.n_sieg:format(a.schatten, a.name, wer, a.stufe, X.dauer(a.sekunden)) or X.L.n_niederlage:format(a.schatten, a.name, wer, a.stufe, X.dauer(a.sekunden))
    return satz .. '\n' .. K.packen_antwort(a)
end
function F.schatten_text()
    local d = H.lesen()
    if not d then return nil end
    local g = S.datei.data
    d.farbe, d.spruch = g.farbe, K.saeubern(g.spruch, K.MAX_SPRUCH)
    if d.name == '' then d.name = X.L.klassen[d.klasse] end
    if stil_wahl and stil_held == d.name then d.stil = stil_wahl end
    return text_schatten(d), d
end

local function kopiere(text)
    local ok, r = pcall(F.zwischen.set, text)
    return ok and r == true
end

local function beschriften()
    X.neu()
    local L = X.L
    for id, t in pairs{titel = L.titel, ['l-titel'] = L.l_titel, ['l-stil'] = L.l_stil, ['l-farbe'] = L.l_farbe, ['l-spruch'] = L.l_spruch, kopieren = L.l_knopf,
        ['r-titel'] = L.r_titel, ['r-s1'] = L.r_schritt1, ['r-s2'] = L.r_schritt2, ['r-s3'] = L.r_schritt3, ['r-ort'] = L.r_ort, ['ort-nah'] = L.r_nah, ['ort-suche'] = L.r_suche,
        ['r-schwere'] = L.r_schwere, ['schwere-leicht'] = L.schweren.leicht, ['schwere-normal'] = L.schweren.normal, ['schwere-schwer'] = L.schweren.schwer,
        ['s-start'] = L.b_start, schliessen = L.b_schliessen, ['a-titel'] = L.antwort_neu} do doc:text('#' .. id, t) end
    for i = 1, 3 do doc:text('#stil-' .. i, L.stile[i]) end
    doc:attr('#spruch', 'placeholder', L.l_spruch_leer)
end

local function name(sel, text)
    doc:text(sel, text); doc:class(sel, 'lang', #(K.zeichen(text) or '') > 30)
end

local function male_links()
    local L = X.L
    mein = H.lesen()
    doc:style('#l-voll', 'display', mein and 'block' or 'none')
    doc:class('#kopieren', 'weg', not mein)
    if not mein then
        doc:text('#l-meldung', L.fehler.held); doc:class('#l-meldung', 'gut', false); doc:class('#l-meldung', 'schlecht', false)
        return
    end
    if stil_held ~= mein.name then stil_wahl, stil_held = nil, mein.name end
    local stil = stil_wahl or mein.stil
    local eigen = select(3, H.waffe(mein.teile))
    mein.stil = stil
    doc:html('#l-bild', bild(mein.klasse))
    name('#l-name', mein.name)
    doc:text('#l-klasse', klasse_stufe(mein.klasse, mein.stufe))
    doc:text('#l-waffe', L.l_waffe:format(waffenname(mein)))
    for i = 1, 3 do doc:class('#stil-' .. i, 'an', i == stil) end
    for i = 1, 6 do doc:class('#farbe-' .. i, 'an', i == S.datei.data.farbe) end
    doc:text('#farbname', L.farben[S.datei.data.farbe])
    local m = meldung.l
    if m[1] == '' and stil == H.FERN and not H.ist_fern(eigen) then m = {L.l_fern_hinweis, ''} end
    doc:text('#l-meldung', m[1])
    doc:class('#l-meldung', 'gut', m[2] == 'gut'); doc:class('#l-meldung', 'schlecht', m[2] == 'schlecht')
end

local function male_schatten(vor, d)
    doc:html('#' .. vor .. '-bild', bild(d.klasse))
    name('#' .. vor .. '-name', X.L.schatten_von:format(d.name))
    doc:text('#' .. vor .. '-klasse', klasse_stufe(d.klasse, d.stufe) .. ' · ' .. X.L.stile[d.stil])
end

local function male_rechts()
    local L = X.L
    local duell = D.laeuft()
    local zeige = duell and 'duell' or schau and 'schau' or antwort and 'antwort' or 'leer'
    for _, z in ipairs{'leer', 'schau', 'duell', 'antwort'} do doc:class('#r-' .. z, 'offen', z == zeige) end
    local haupt, anderer, hinweis = L.r_einfuegen, nil, nil
    if zeige == 'duell' then
        male_schatten('d', duell.daten)
        doc:text('#d-text', duell.phase == 'warte' and L.r_wartet or L.r_kaempft)
        haupt, anderer = duell.phase == 'warte' and L.r_rufen or L.r_zurueck, L.r_abbrechen
    elseif zeige == 'schau' then
        male_schatten('r', schau)
        doc:text('#r-waffe', L.l_waffe:format(waffenname(schau)))
        doc:text('#r-spruch', schau.spruch ~= '' and zitat(schau.spruch) or '')
        doc:class('#ort-nah', 'an', ort == 'nah'); doc:class('#ort-suche', 'an', ort == 'suche')
        for s in pairs(D.SCHWERE) do doc:class('#schwere-' .. s, 'an', s == schwere()) end
        local stufe = mein and mein.stufe or 1
        local u = schau.stufe - stufe
        doc:text('#r-staerke', (u > 0 and L.r_staerker or u < 0 and L.r_schwaecher or L.r_gleich):format(stufe))
        haupt, anderer = L.r_los, L.r_anderer
        if ort == 'nah' and meldung.r[1] == '' and leute > 2 then hinweis = L.r_leute end
    elseif zeige == 'antwort' then
        doc:text('#a-text', antwort)
    end
    doc:text('#haupt', haupt)
    doc:class('#anderer', 'weg', anderer == nil)
    if anderer then doc:text('#anderer', anderer) end
    doc:text('#r-meldung', hinweis or meldung.r[1])
    doc:class('#r-meldung', 'gut', meldung.r[2] == 'gut'); doc:class('#r-meldung', 'schlecht', meldung.r[2] == 'schlecht')
end

local function satz_antwort(a)
    local L, wer = X.L, X.L.klassen[a.klasse]
    if a.sieg then return L.antwort_sieg:format(a.name, wer, a.stufe, a.schatten, X.dauer(a.sekunden)) end
    return L.antwort_niederlage:format(a.schatten, a.name, wer, a.stufe, X.dauer(a.sekunden))
end

local function male_liste()
    local L, g = X.L, S.datei.data
    local liste = seite == 'wand' and g.trophaeen or g.erlebt
    local blaetter = math.max(1, math.ceil(#liste / JE_BLATT))
    blatt = math.max(1, math.min(blaetter, blatt))
    local out = {}
    for i = (blatt - 1) * JE_BLATT + 1, math.min(#liste, blatt * JE_BLATT) do
        local e = liste[i]
        local d = K.entpacken(e.code)
        if d and seite == 'wand' then
            local besiegt = klasse_stufe(d.klasse, d.stufe) .. ' · ' .. L.stile[d.stil]
            out[#out + 1] = ('<div class="eintrag"><div class="bild">%s</div><div class="mitte"><div class="name">%s</div><div class="satz">%s</div><div class="satz">%s</div></div><button class="nochmal" id="n-%d" data-no-padkey="">%s</button><button class="nachricht" id="k-%d" data-no-padkey="">%s</button></div>')
                :format(bild(d.klasse), esc(d.name), esc(besiegt), esc(L.w_bestzeit:format(X.dauer(e.zeit), X.datum(e.datum)) .. (e.siege > 1 and (' · %d ×'):format(e.siege) or '')),
                    i, esc(L.w_nochmal), i, esc(L.w_kopieren))
        elseif d then
            out[#out + 1] = ('<div class="eintrag %s"><div class="bild">%s</div><div class="mitte"><div class="satz">%s</div></div><div class="zeit">%s</div></div>')
                :format(d.sieg and 'pleite' or 'sieg', bild(d.klasse), esc(satz_antwort(d)), esc(X.datum(e.datum)))
        end
    end
    if #out == 0 then out[1] = '<div class="leer">' .. esc(seite == 'wand' and L.w_leer or L.x_leer) .. '</div>' end
    doc:html('#eintraege', table.concat(out))
    local titel = L.b_wand:format(#liste)
    if seite == 'erlebt' then
        local gut, schlecht = 0, 0
        for _, e in ipairs(liste) do local d = K.entpacken(e.code); if d then if d.sieg then schlecht = schlecht + 1 else gut = gut + 1 end end end
        titel = L.x_bilanz:format(gut, schlecht)
    end
    doc:text('#p-titel', titel)
    doc:class('.blaettern', 'offen', blaetter > 1)
    doc:text('#seitenzahl', L.seite:format(blatt, blaetter))
end

local function male()
    schmutzig = false
    local L, g = X.L, S.datei.data
    doc:text('#s-wand', L.b_wand:format(#g.trophaeen)); doc:text('#s-erlebt', L.b_erlebt:format(#g.erlebt))
    for _, s in ipairs{'start', 'wand', 'erlebt'} do doc:class('#s-' .. s, 'an', s == seite) end
    doc:class('#p-start', 'offen', seite == 'start'); doc:class('#p-liste', 'offen', seite ~= 'start')
    if seite == 'start' then male_links(); male_rechts() else male_liste() end
end

function F.schliessen()
    if not F.offen then return end
    F.offen, F.tippt = false, false
    ui.capture_keys(false)
    if doc then local e = doc:query('#spruch'); if e then e:focus(false) end end
end
function F.oeffnen(auf)
    if F.offen then return end
    F.offen, schmutzig, seite = true, true, auf or 'start'
    gear.toast.clear()
    local h = gear.world.hero()
    leute = 0
    if h and h:exists() then local x, y, e = h:position(); leute = x and D.zuschauer(x, y, e) or 0 end
    meldung = {l = {'', ''}, r = {'', ''}}
    ergebnis = nil
end

local function kopieren()
    local text = F.schatten_text()
    if text and kopiere(text) then melde('l', X.L.l_kopiert, 'gut') else melde('l', X.L.l_kopier_fehler, 'schlecht') end
end

function F.annehmen(text)
    schmutzig = true
    local d, grund = K.entpacken(text)
    if not d then melde('r', X.L.fehler[grund] or X.L.fehler.kaputt, 'schlecht'); return nil, grund end
    melde('r', '')
    if d.art == 'schatten' then schau, antwort = d, nil; return 'schatten' end
    schau, antwort = nil, satz_antwort(d)
    if not S.nachricht(K.packen_antwort(d)) then melde('r', X.L.antwort_doppelt) end
    return 'antwort'
end
local function einfuegen()
    local ok, text = pcall(F.zwischen.get)
    F.annehmen(ok and text or nil)
end

local function herausfordern(d, wo)
    local ok, grund = D.fordern(d, {ort = wo, schwere = schwere()})
    if ok then F.schliessen(); ergebnis = nil; gear.toast.clear(); return true end
    melde('r', X.L.fehler[grund] or X.L.fehler.platz, 'schlecht')
    return nil, grund
end
F.herausfordern = herausfordern

local function haupt()
    local duell = D.laeuft()
    if duell then
        if duell.phase == 'warte' and not D.herrufen() then return melde('r', X.L.fehler.platz, 'schlecht') end
        return F.schliessen()
    end
    if schau then return herausfordern(schau, ort) end
    einfuegen()
end
local function anderer()
    if D.laeuft() then D.abbrechen(); schmutzig = true; return end
    einfuegen()
end

local function hilfetext(id)
    local h = X.L.hilfe
    if not id or id == '' then return h.nichts end
    if id:find('^farbe%-') then return h.farbe end
    if id:find('^schwere%-') then return h.schwere end
    if id:find('^n%-') then return h.w_nochmal end
    if id:find('^k%-') then return h.w_kopieren end
    if id == 'haupt' then return D.laeuft() and (D.laeuft().phase == 'warte' and h.rufen or h.zurueck) or schau and h.los or h.einfuegen end
    if id == 'anderer' then return D.laeuft() and h.abbrechen or h.einfuegen end
    return ({kopieren = h.kopieren, ['stil-1'] = h.stil1, ['stil-2'] = h.stil2, ['stil-3'] = h.stil3, spruch = h.spruch, ['ort-nah'] = h.nah, ['ort-suche'] = h.suche,
        ['s-start'] = h.start, ['s-wand'] = h.wand, ['s-erlebt'] = h.erlebt, schliessen = h.schliessen, zu = h.schliessen, zurueck = h.blaettern, weiter = h.blaettern})[id] or h.nichts
end

local function lade()
    local fehler
    doc, fehler = ui.rml.load('ui/fenster.rml', {dp = true})
    if not doc then gear.log('Schattenhelden: ' .. tostring(fehler)); F.offen = false; return end
    beschriften()
    doc:value('#spruch', S.datei.data.spruch)
    local function klick(sel, fn) doc:on(sel, 'click', guard(sel, fn)) end
    klick('#zu', F.schliessen); klick('#schliessen', F.schliessen)
    klick('#kopieren', kopieren); klick('#haupt', haupt); klick('#anderer', anderer)
    klick('.reiter', function(e) seite, blatt = e.current:sub(3), 1; schmutzig = true end)
    klick('#ort-nah', function() ort = 'nah'; schmutzig = true end)
    klick('#ort-suche', function() ort = 'suche'; schmutzig = true end)
    klick('#zurueck', function() blatt = blatt - 1; schmutzig = true end)
    klick('#weiter', function() blatt = blatt + 1; schmutzig = true end)
    for i = 1, 3 do klick('#stil-' .. i, function() stil_wahl = i; melde('l', '') end) end
    for i = 1, 6 do klick('#farbe-' .. i, function() S.merken(i, S.datei.data.spruch); melde('l', '') end) end
    for s in pairs(D.SCHWERE) do klick('#schwere-' .. s, function() gear.settings.set('schwere', s); schmutzig = true end) end
    klick('.nachricht', function(e)
        local t = S.datei.data.trophaeen[tonumber(e.current:match('%d+'))]
        local d = t and K.entpacken(t.code)
        if not d then return end
        local ok = kopiere(text_antwort{sieg = true, sekunden = t.zeit, klasse = t.klasse, stufe = t.stufe, name = t.held, schatten_klasse = d.klasse, schatten_stufe = d.stufe, schatten = d.name})
        hilfe_jetzt = ok and X.L.l_kopiert or X.L.l_kopier_fehler
    end)
    klick('.nochmal', function(e)
        local t = S.datei.data.trophaeen[tonumber(e.current:match('%d+'))]
        local d = t and K.entpacken(t.code)
        if d then schau, antwort, seite = d, nil, 'start'; melde('r', '') end
    end)
    doc:on('#spruch', 'change', guard('spruch', function(e)
        S.merken(S.datei.data.farbe, K.saeubern(e.params.value or doc:value('#spruch') or '', K.MAX_SPRUCH))
        if meldung.l[1] ~= '' then melde('l', '') end
    end))
    doc:on('#spruch', 'focus', guard('spruch', function() F.tippt = true end))
    doc:on('#spruch', 'blur', guard('spruch', function() F.tippt = false end))
    doc:on('button', 'mouseover', guard('hilfe', function(e) hilfe_jetzt = hilfetext(e.current) end))
    doc:on('#spruch', 'mouseover', guard('hilfe', function() hilfe_jetzt = hilfetext('spruch') end))
    doc:on('button', 'mouseout', guard('hilfe', function() hilfe_jetzt = nil end))
    doc:on('#spruch', 'mouseout', guard('hilfe', function() hilfe_jetzt = nil end))
end

function F.ergebnis(art, d)
    schmutzig = true
    if art == 'abbruch' or art == 'weg' then
        gear.toast.show(X.L.titel, art == 'weg' and X.L.abbruch_weg or X.L.abbruch)
        return
    end
    local h = H.lesen()
    if not h then return end
    if h.name == '' then h.name = X.L.klassen[h.klasse] end
    local s = math.max(1, math.min(7200, math.floor((d.sekunden or 0) + 0.5)))
    local a = {sieg = art == 'sieg', sekunden = s, klasse = h.klasse, stufe = h.stufe, name = h.name, schatten_klasse = d.daten.klasse, schatten_stufe = d.daten.stufe, schatten = d.daten.name}
    if a.sieg then S.trophaee(K.packen(d.daten), s, h) end
    ergebnis = {a = a, daten = d.daten, ort = d.wahl.ort, text = text_antwort(a), meldung = {'', ''}, neu = true, ab = gear.time() + (a.sieg and 1.6 or 0.6)}
    gear.emit('ancaria.schatten.ergebnis', {sieg = a.sieg, sekunden = s, schatten = a.schatten})
end
function F.hat_ergebnis() return ergebnis end

local function lade_ergebnis()
    local fehler
    edoc, fehler = ui.rml.load('ui/ergebnis.rml', {dp = true})
    if not edoc then gear.log('Schattenhelden: ' .. tostring(fehler)); ergebnis = nil; return end
    edoc:on('#e-kopieren', 'click', guard('e-kopieren', function()
        if not ergebnis then return end
        ergebnis.meldung = kopiere(ergebnis.text) and {X.L.l_kopiert, ''} or {X.L.l_kopier_fehler, 'schlecht'}
        ergebnis.neu = true
    end))
    edoc:on('#e-zu', 'click', guard('e-zu', function() ergebnis = nil end))
    edoc:on('#e-nochmal', 'click', guard('e-nochmal', function()
        local e = ergebnis
        if not e then return end
        local ok, grund = D.fordern(e.daten, {ort = e.ort, schwere = schwere()})
        if ok then ergebnis = nil else e.meldung = {X.L.fehler[grund] or X.L.fehler.platz, 'schlecht'}; e.neu = true end
    end))
end
local function zeichne_ergebnis()
    if gear.time() < ergebnis.ab then return end
    if not edoc then lade_ergebnis(); if not edoc then return end end
    if ergebnis.neu then
        ergebnis.neu = false
        local L, a = X.L, ergebnis.a
        edoc:text('#e-titel', L.titel)
        edoc:html('#e-bild', bild(a.schatten_klasse))
        edoc:text('#e-gross', a.sieg and L.sieg or L.niederlage); edoc:class('#e-gross', 'pleite', not a.sieg)
        edoc:text('#e-text', (a.sieg and L.sieg_text or L.niederlage_text):format(a.schatten, X.dauer(a.sekunden)))
        edoc:text('#e-zwei', a.sieg and L.sieg_wand or L.niederlage_trost)
        edoc:text('#e-kopieren', L.e_kopieren); edoc:text('#e-nochmal', L.e_nochmal); edoc:text('#e-zu', L.e_schliessen)
        edoc:text('#e-meldung', ergebnis.meldung[1]); edoc:class('#e-meldung', 'schlecht', ergebnis.meldung[2] == 'schlecht')
    end
    edoc:draw({layer = 'hud'})
end

function F.neue_sprache()
    if doc then doc:close(); doc = nil end
    X.neu(); schmutzig = true
    if ergebnis then ergebnis.neu = true end
end
function F.neuer_stand() stil_wahl, stil_held, ergebnis = nil, nil, nil; F.schliessen() end
function F.auffrischen() schmutzig = true end

function F.zeichnen()
    if ergebnis and not F.offen then zeichne_ergebnis() end
    if not F.offen then return end
    if not doc then lade(); if not doc then return end; schmutzig = true end
    ui.capture_keys(true)
    if ui.key_pressed('escape') or ui.back_pressed() then return F.schliessen() end
    if schmutzig then male() end
    doc:text('#hilfe', hilfe_jetzt or X.L.hilfe.nichts)
    doc:draw({layer = 'top'})
end

return F
