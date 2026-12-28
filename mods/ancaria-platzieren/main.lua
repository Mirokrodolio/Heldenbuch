require 'schnellladen'
local F, K, S, B, TXT = require('figuren'), require('katalog'), require('spielen'), require('bild'), require('texte')
local W, D, ui = gear.world, gear.data, gear.ui

local offen, doc, M = false, nil, nil
local wieder
local hand
local gewaehlt
local ort
local zug
local weg
local tipp_ab, getippt
local wunsch
local benennt = false
local frisch = {}
local zuletzt
local pruefen
local meldung_bis, hilfe_id = 0, nil
local probe
local treffer, zeige_bis = {}, 0
local STUECK = 48
local GOLD = 0xffe060

local deutsch_erkannt
local function deutsch()
    local wahl = gear.settings.get('sprache')
    if wahl == 'de' or wahl == 'en' then return wahl == 'de' end
    if deutsch_erkannt == nil then
        local id = D.object_types:find('ORC_WARRIOR.GRN')
        if not id then return true end
        deutsch_erkannt = D.object_types:display_name(id) == 'Orkkrieger'
    end
    return deutsch_erkannt
end
local function T(k) local p = TXT[k]; return p and (deutsch() and p[1] or p[2]) or k end
local function esc(t) return (gear.kit.esc(t):gsub('{{', '{<span>{</span>'):gsub('}}', '}<span>}</span>')) end
local function name_von(e) return e.name or K.name(e.kreatur) end

local HILFE = {a_figur = 'h_figur', a_gegner = 'h_gegner', a_haendler = 'h_haendler', k_schieben = 'h_schieben', k_weg = 'h_weg', k_links = 'h_drehen', k_rechts = 'h_drehen', k_hin = 'h_hin',
    k_zurueck = 'h_zurueck', k_fertig = 'h_fertig', k_ablegen = 'h_ablegen', k_passt = 'h_passt', zu = 'h_fertig',
    k_letzte = 'h_letzte', k_laufweg = 'h_laufweg', k_probe = 'h_probe', k_bauen = 'h_bauen', k_punktweg = 'h_punktweg', k_wegfort = 'h_wegfort', k_wegfertig = 'h_wegfertig', f_name = 'h_name', f_spruch = 'h_spruch',
    r_kreis = 'h_kreis', r_rueck = 'h_rueck', g_gehen = 'h_gang', g_rennen = 'h_gang', v_wacht = 'h_wacht', v_jagt = 'h_jagt', s_held = 'h_wieheld', s_1 = 'h_stufe', s_2 = 'h_stufe', s_3 = 'h_stufe', s_4 = 'h_stufe',
    m_normal = 'h_staerke', m_schwach = 'h_staerke', m_stark = 'h_staerke', m_riese = 'h_staerke', w_0 = 'h_nie', w_1 = 'h_wieder', w_5 = 'h_wieder', w_15 = 'h_wieder', w_60 = 'h_wieder', p_0 = 'h_pause', p_2 = 'h_pause', p_5 = 'h_pause', p_10 = 'h_pause', k_mod = 'h_mod', k_modja = 'h_mod', k_modnein = 'h_modnein', k_neu = 'h_neu', f_mod = 'h_modname'}
local function hilfe_zeigen()
    if not M or gear.time() < meldung_bis then return end
    M.meldung_art = ''
    local id = hilfe_id
    M.hilfe = id and (HILFE[id] and T(HILFE[id]) or id:find('^t%d') and T('h_kachel') or id:find('^e_') and T('h_zeile')) or (S.probe() and T('probe_ruhig') or weg and T('h_weg_leer') or #F.liste > 0 and not ort and T('h_leer') or T('vorschau'))
end
local function melde(text, schlecht)
    meldung_bis = gear.time() + 5
    if M then M.hilfe, M.meldung_art = text, schlecht and 'schlecht' or 'gut' end
end

local function glatt(t) return (t:gsub('^%s+', ''):gsub('%s+$', '')) end
local function stufe_wort(e) return e.stufe and tostring(e.stufe) or T('wie_held') end
local function felder_zeigen(e)
    M.ist_figur, M.ist_gegner = e.art == 'figur', e.art == 'gegner'
    if not tipp_ab then
        if glatt(M.e_name) ~= (e.name or '') then M.e_name = e.name or '' end
        if glatt(M.e_spruch) ~= (e.spruch or '') then M.e_spruch = e.spruch or '' end
    end
    M.e_ohne = K.name(e.kreatur)
    M.stufe, M.fest, M.staerke, M.jagt, M.wieder = stufe_wort(e), e.stufe ~= nil, e.staerke or 'normal', e.jagt == true, e.wieder or 0
    M.punkte, M.rueck, M.rennen, M.pause = #(e.weg or {}), e.rueck == true, e.rennen == true, e.pause or 0
    M.v_wort = T(e.weg and 'v_streife' or 'v_wacht')
    M.weg_wort = not e.weg and T('k_laufweg') or T('k_wegaendern'):format(#e.weg)
end
local function punktname(n) return n == 1 and T('ihr_platz') or T('punkt'):format(n - 1) end
local function weg_text(e)
    if weg.fehler then return T('weg_zu'):format(punktname(weg.fehler[1]), punktname(weg.fehler[2])) end
    local n = #(e.weg or {})
    return n == 0 and T('weg_leer') or n >= F.PUNKTE and T('weg_voll') or T('weg_laeuft')
end
local function zustand()
    if not M then return end
    M.spielt, M.im_weg, M.benennt, M.gesichert = S.probe(), weg ~= nil, benennt, F.im_mod()
    if M.spielt then
        M.z_name, M.z_text, M.hat_bild, M.in_hand, M.ist_ort, M.wahl, M.anzahl = '', T('z_probe'), false, false, false, false, #F.liste
        return
    end
    local e = hand and (hand.figur or hand) or gewaehlt
    M.hat_bild = false
    if ort then
        M.z_name, M.z_text = ort.name ~= '' and ort.name or T('titel_ort'), T(ort.x and 'z_ort2' or 'z_ort')
    elseif hand then
        M.z_name, M.z_text = name_von(e), T(hand.figur and 'z_schieben' or 'z_hand')
    elseif weg then
        M.z_name, M.z_text = name_von(weg.e), T(weg.e.weg and 'z_weg2' or 'z_weg')
        M.weg_text, M.weg_zu = weg_text(weg.e), weg.fehler ~= nil
    elseif benennt then
        M.z_name, M.z_text = '', T('z_mod')
    elseif gewaehlt then
        M.z_name, M.z_text = name_von(gewaehlt), T('z_wahl')
    elseif F.im_mod() then
        M.z_name, M.z_text = F.sitzung.name, T('z_fertig')
    else
        M.z_name, M.z_text = '', T('z_leer')
    end
    if e and not ort then
        local k = K.einer(e.kreatur)
        if k and k.bild then doc:html('#zbild', '<img src="../' .. k.bild .. '"/>'); M.hat_bild = true end
    end
    M.in_hand, M.ist_ort = hand ~= nil and not ort, ort ~= nil
    M.wahl = gewaehlt ~= nil and not hand and not ort and not weg and not benennt
    M.kann_letzte = hand ~= nil and not hand.figur and not ort and zuletzt ~= nil and F.gibt(zuletzt)
    if gewaehlt and not hand then felder_zeigen(gewaehlt) end
    local held = W.hero()
    M.fern = M.wahl and held ~= nil and (held:distance(gewaehlt.x, gewaehlt.y) or 0) > 1000
    M.kann_zurueck = F.kann_zurueck() and not ort
    M.anzahl = #F.liste
end

local function kacheln()
    if not doc then return end
    local h = {}
    for i = 1, math.min(#treffer, zeige_bis) do
        local e = treffer[i]
        h[i] = ('<button class="kachel%s" id="t%d" data-no-padkey="">%s<span class="kn">%s</span></button>'):format(hand and hand.kreatur == e.id and ' an' or '', e.id, e.bild and '<img src="../' .. e.bild .. '"/>' or '<span class="ohne"></span>', esc(e.name))
    end
    if #treffer > zeige_bis then h[#h + 1] = '<button class="k mehr" id="k_mehr">' .. esc(T('mehr')) .. '</button>' end
    doc:html('#gitter', table.concat(h))
    M.nichts = #treffer == 0
end
local function suche(alles)
    if not M then return end
    treffer = K.finde(M.art == 'gegner' and 'gegner' or 'figur', M.suchtext)
    zeige_bis = alles and zeige_bis or STUECK
    kacheln()
    local g = not alles and doc:query('#gitter')
    if g then g:scroll('start') end
end
local function markiere() if doc then for i = 1, math.min(#treffer, zeige_bis) do doc:class('#t' .. treffer[i].id, 'an', hand ~= nil and hand.kreatur == treffer[i].id) end end end
local function reihe()
    if not doc then return end
    local h = {}
    for i, e in ipairs(F.liste) do
        local k = K.einer(e.kreatur)
        h[i] = ('<button class="reihe%s" id="e_%s" data-no-padkey="">%s<span class="rn">%s</span><span class="ra">%s</span></button>'):format(gewaehlt == e and ' an' or '', e.id,
            k and k.bild and '<img src="../' .. k.bild .. '"/>' or '<span class="ohne"></span>', esc(name_von(e)), esc(T((e.art == 'figur' or e.art == 'gegner') and 'a_' .. e.art or 'b_' .. e.art)))
    end
    doc:html('#reihen', table.concat(h))
end

local function faerbe(c, an) if c and c:exists() then c:set_tint(an and GOLD or nil) end end
local function weg_ende()
    if not weg then return end
    local e = weg.e
    weg = nil
    S.vorlauf_ende()
    if F.gibt(e) then F.setze(e, e.x, e.y, e.ebene, e.richtung) end
end
local function waehle(e)
    if tipp_ab then getippt() end
    if weg and weg.e ~= e then weg_ende() end
    benennt = false
    if gewaehlt and gewaehlt ~= e then faerbe(gewaehlt.c, false) end
    gewaehlt = e
    if e then faerbe(F.stelle(e), true) end
    reihe(); zustand()
end
local function ablegen()
    weg_ende()
    if not hand then return end
    if hand.figur then F.setze(hand.figur, hand.figur.x, hand.figur.y, hand.figur.ebene, hand.figur.richtung) elseif hand.c then F.fort(hand.c) end
    hand = nil
    markiere(); zustand()
end
local function nimm(kreatur)
    local weg = hand and hand.kreatur == kreatur
    ablegen()
    if weg then return end
    waehle(nil)
    hand = {art = M.art == 'haendler' and M.beruf or M.art, kreatur = kreatur, richtung = 0}
    markiere(); zustand()
end

local fenster, fenster_zeit = {}, 0
local function ueber_spielfenster(mx, my)
    if gear.time() - fenster_zeit > 0.2 then
        fenster_zeit, fenster = gear.time(), {}
        for _, f in ipairs(ui.windows()) do
            if f.drawn then
                local b = f.bounds or {x = f.x + (f.frame_x or 0), y = f.y + (f.frame_y or 0), w = f.width, h = f.height}
                if b.w > 0 and b.h > 0 then fenster[#fenster + 1] = b end
            end
        end
    end
    for _, b in ipairs(fenster) do if mx >= b.x and my >= b.y and mx < b.x + b.w and my < b.y + b.h then return true end end
    return false
end
local texte_setzen
local function zeiger(ausser)
    local c = probe or W.cursor(ausser)
    return c and c.x and {x = math.floor(c.x), y = math.floor(c.y), ebene = c.layer or 0, ding = c.object} or nil
end
local function unter(z)
    if z.ding then local e = F.von(z.ding); if e then return e end end
    local beste, wert
    for _, e in ipairs(F.liste) do
        if e.c and e.ebene == z.ebene and math.abs(e.x - z.x) < 500 then
            local quer, hoch = math.abs((e.x - z.x) - (e.y - z.y)), (e.x - z.x) + (e.y - z.y)
            if quer < 60 and hoch > -50 and hoch < 340 then
                local w = quer / 48 + math.abs(hoch - 120) / 220
                if not wert or w < wert then beste, wert = e, w end
            end
        end
    end
    return beste
end

local function gespeichert(ok) if not ok then melde(T('nicht_gespeichert'), true) end return ok end
local function stelle_hin(z)
    if ort then
        ort.x, ort.y, ort.ebene = z.x, z.y, z.ebene
        ort.stand = (ort.stand or 0) + 1
        if hand.c and hand.c:exists() then hand.c:teleport(z.x, z.y, z.ebene); F.blick(hand.c, 0) end
        hand.ruht = {x = z.x, y = z.y}
        gespeichert(gear.save('ort.json', gear.json.encode({format = 1, nr = ort.nr, stand = ort.stand, x = z.x, y = z.y, ebene = z.ebene, ende = 'ganz'})))
        melde(T('ort_im_buch'))
        return zustand()
    end
    if hand.figur then
        local e = hand.figur
        hand = nil
        F.versetze(e, z.x, z.y, z.ebene)
        pruefen = {figur = e, zeit = gear.time() + 0.8, was = 'verschoben'}
        waehle(e)
        return melde(name_von(e) .. T('verschoben'))
    end
    local e, grund = F.neu(hand.art, hand.kreatur, z.x, z.y, z.ebene, hand.richtung, hand.c)
    hand.c = nil
    if not e then return melde(T(grund == 'voll' and 'voll' or 'geht_nicht'), true) end
    hand.ruht = {x = e.x, y = e.y}
    pruefen, zuletzt = {figur = e, zeit = gear.time() + 0.8, was = 'steht'}, e
    faerbe(e.c, false)
    reihe(); zustand()
    melde(name_von(e) .. T('steht'))
end
local function nachsehen()
    local p = pruefen
    pruefen = nil
    local e = p.figur
    local x, y = nil, nil
    if e.c and e.c:exists() then x, y = e.c:position() end
    if not x or math.abs(x - e.x) + math.abs(y - e.y) < 9 then return end
    F.zurueck()
    if gewaehlt == e and p.was == 'steht' then gewaehlt = nil end
    if gewaehlt then faerbe(gewaehlt.c, true) end
    reihe(); zustand()
    melde(T('im_weg'), true)
end

local function mitlaufen(z)
    local was = hand.figur
    if hand.ruht then
        if math.abs(z.x - hand.ruht.x) + math.abs(z.y - hand.ruht.y) < 70 then return end
        hand.ruht = nil
    end
    local c = was and F.stelle(was) or hand.c
    if not c or not c:exists() then
        if was then return end
        local grund
        hand.c, grund = F.vorschau(hand.kreatur, z.x, z.y, z.ebene, hand.richtung, nil, 'hand')
        if not hand.c then
            print('Vorschau ging nicht: ' .. hand.kreatur .. ' ' .. tostring(grund))
            hand = nil; markiere(); zustand()
            return melde(T('geht_nicht'), true)
        end
        faerbe(hand.c, true)
        hand.zuletzt = z
        return
    end
    local l = hand.zuletzt
    if l and math.abs(l.x - z.x) + math.abs(l.y - z.y) < 5 and l.ebene == z.ebene then return end
    hand.zuletzt = z
    c:teleport(z.x, z.y, z.ebene)
    F.blick(c, was and was.richtung or hand.richtung)
end

local function weg_neu()
    weg.fehler = nil
    S.vorlauf(weg.e, function(von, nach) if weg then weg.fehler = {von, nach}; zustand() end end)
    faerbe(weg.e.c, true)
    zustand()
end
local function weg_an()
    if not gewaehlt then return end
    weg = {e = gewaehlt}
    weg_neu()
end
local function held_mit(x, y)
    local h = W.hero()
    local weit = h and h:distance(x, y)
    if not weit or weit < 200 then return end
    local bx, by = B.punkt(x, y)
    local x0, y0 = ui.from_virtual(0, 0)
    local x1, y1 = ui.from_virtual(4096, 4096)
    if bx > math.max(x0, 0) + 440 and bx < x1 - 140 and by > y0 + 110 and by < y1 - 170 then return end
    local hx, hy = h:position()
    h:order_move(x + (hx - x) * 130 / weit, y + (hy - y) * 130 / weit)
end
local function weg_maus(z, r)
    local e = weg.e
    if weg.zug then
        weg.x, weg.y = z.x, z.y
        if r.released or not r.held then
            F.punkt(e, weg.zug, z.x, z.y)
            weg.zug = nil
            weg_neu()
        end
        return
    end
    if not r.pressed then return end
    if z.ebene ~= e.ebene then return melde(T('weg_ebene'), true) end
    for i, p in ipairs(e.weg or {}) do
        if math.abs(p[1] - z.x) + math.abs(p[2] - z.y) < 50 then weg.zug, weg.x, weg.y = i, p[1], p[2] return end
    end
    local n = #(e.weg or {})
    if n >= F.PUNKTE then return melde(T('weg_voll'), true) end
    F.punkt(e, n + 1, z.x, z.y)
    weg_neu()
    held_mit(z.x, z.y)
end
local marke
local function linie(x1, y1, x2, y2, farbe)
    local lang = math.sqrt((x2 - x1) ^ 2 + (y2 - y1) ^ 2)
    if lang < 40 or lang > 6000 then return end
    for s = 22, lang - 20, 13 do
        local x, y = x1 + (x2 - x1) * s / lang, y1 + (y2 - y1) * s / lang
        if x > -400 and x < 1424 and y > -10 and y < 778 then
            ui.rect(x - 2.5, y - 1.5, 6, 4, 0x90000000, {layer = 'world'})
            ui.rect(x - 2, y - 1, 5, 3, farbe, {layer = 'world'})
        end
    end
end
local function weg_malen(e)
    local w, orte = e.weg or {}, {{e.x, e.y}}
    for i, p in ipairs(w) do orte[i + 1] = weg and weg.zug == i and {weg.x, weg.y} or p end
    local bild = {}
    for i, p in ipairs(orte) do local x, y = B.punkt(p[1], p[2]); if not x then return end bild[i] = {x, y} end
    for i = 1, #bild do
        local a, b = bild[i], bild[i + 1] or not e.rueck and i > 2 and bild[1]
        local f = weg and weg.fehler
        local zu = f and (f[1] == i and f[2] == (i % #bild) + 1 or f[2] == i and f[1] == (i % #bild) + 1)
        if a and b then linie(a[1], a[2], b[1], b[2], zu and 0xffff6a50 or 0xffffd780) end
    end
    marke = marke or ui.texture.load('ui/punkt.png')
    for i = 2, #bild do
        local x, y = bild[i][1], bild[i][2]
        if x > -400 and x < 1424 and y > -10 and y < 778 then
            if marke then ui.image(marke.picture, x - 14, y - 14, 28, 28, {layer = 'world'}) end
            ui.text(tostring(i - 1), x - 20, y - 10, {layer = 'world', width = 40, align = 'center', size = 14, bold = true, color = 0xffffe9a8, face = 'Segoe UI'})
        end
    end
end

local function stelle_ein(neu, gruppe) if gewaehlt then F.aendere(gewaehlt, neu, gruppe); reihe(); zustand() end end
local function stufe_um(n)
    local h = W.hero()
    if not gewaehlt or not h then return end
    stelle_ein({stufe = math.max(1, math.min(250, (gewaehlt.stufe or h:level()) + n))}, 'stufe')
end
getippt = function()
    tipp_ab = nil
    local e = gewaehlt
    if not e or not M or not M.wahl then return end
    local n, s = glatt(M.e_name), glatt(M.e_spruch)
    if n ~= (e.name or '') then F.aendere(e, {name = n ~= '' and n or F.NICHTS}, 'name'); M.z_name = name_von(e) end
    if e.art == 'figur' and s ~= (e.spruch or '') then F.aendere(e, {spruch = s ~= '' and s or F.NICHTS}, 'spruch') end
    M.kann_zurueck, M.gesichert = F.kann_zurueck(), F.im_mod()
end

local function haengt(f, von, nach)
    for _, e in ipairs(F.liste) do if e.id == f.id then return melde(name_von(e) .. ': ' .. T('weg_zu'):format(punktname(von), punktname(nach)), true) end end
end
local function probe_an()
    getippt(); ablegen(); waehle(nil)
    if #F.liste == 0 or S.probe() then return end
    pruefen, zug = nil, nil
    S.start{tschuess = T('tschuess'), haengt = haengt}
    meldung_bis, hilfe_id = 0, nil
    zustand(); hilfe_zeigen()
end
local function probe_aus(text, schlecht)
    if not S.probe() then return end
    S.ende()
    F.zeigen()
    hilfe_id = nil
    reihe(); zustand()
    melde(text or T('wieder_bauen'), schlecht)
end

local function wuensche()
    if wunsch or #F.liste == 0 then return end
    benennt = false
    wunsch = {nr = ('%d-%d'):format(os.time(), math.floor(gear.time() * 1000) % 1000000), bis = gear.time() + 4}
    local name = F.sitzung.name ~= '' and F.sitzung.name or glatt(M.m_name) ~= '' and glatt(M.m_name) or T('mod_vor')
    gespeichert(gear.save('wunsch.json', gear.json.encode({format = 1, nr = wunsch.nr, tu = 'mod', nummer = F.sitzung.nummer, stand = F.sitzung.stand, name = name, kennt = gear.mods.get(F.sitzung.projekt) ~= nil, zeit = os.time(), ende = 'ganz'})))
    zustand()
    melde(T('mod_wartet'))
end
local function mod_an()
    getippt(); ablegen(); waehle(nil)
    if F.sitzung.projekt ~= '' then return wuensche() end
    benennt, meldung_bis, hilfe_id = true, 0, nil
    if glatt(M.m_name) == '' then M.m_name = F.sitzung.name ~= '' and F.sitzung.name or T('mod_vor') end
    zustand()
end
local function uebergabe(jetzt)
    if offen and not jetzt or S.probe() or not F.im_mod() or not F.solo() then return end
    local p = F.sitzung.projekt
    local m, neu = gear.mods.get(p), frisch[p]
    if m and m.loaded and (not neu or neu.geladen) then
        if F.steht() or S.gast_da(p) then
            S.gast_weg(p); F.verstecken()
            gear.emit('ancaria.platzieren.sitzung', {projekt = p, an = false})
        end
    elseif neu and not S.gast_da(p) then S.gast(p, T('tschuess')) end
end
local function neu_anfangen()
    getippt(); ablegen(); waehle(nil)
    if not F.im_mod() then return zustand() end
    uebergabe(true)
    F.leeren()
    M.m_name = ''
    M.seite = 'wahl'
    reihe(); zustand()
    texte_setzen()
end

local schliessen
local function seite(s) M.seite = s; if s == 'da' then reihe() end hilfe_id = nil; zustand() end
local function setze_art(a) ablegen(); M.art = a; suche() end
local klicks = {
    zu = function() schliessen() end, k_fertig = function() schliessen() end, k_passt = function() schliessen() end,
    k_ablegen = ablegen,
    k_mehr = function() zeige_bis = zeige_bis + STUECK; kacheln() end,
    k_zurueck = function()
        ablegen()
        local e, gab = F.zurueck()
        if not gab then return melde(T('nichts_zurueck'), true) end
        waehle(e)
        melde(T('zurueckgenommen'))
    end,
    k_schieben = function() if gewaehlt then hand = {figur = gewaehlt}; zustand() end end,
    k_weg = function()
        local e = gewaehlt
        if not e then return end
        gewaehlt = nil
        F.weg(e)
        reihe(); zustand()
        melde(name_von(e) .. T('weg'))
    end,
    k_letzte = function() local e = zuletzt; ablegen(); if e and F.gibt(e) then waehle(e) end end,
    k_mod = mod_an, k_modja = wuensche, k_modnein = function() benennt = false; zustand() end, k_neu = neu_anfangen,
    k_probe = probe_an, k_bauen = function() probe_aus() end,
    k_laufweg = weg_an, k_wegfertig = function() local e = weg and weg.e; weg_ende(); if e then waehle(e) end end,
    k_punktweg = function() if weg and weg.e.weg then F.punkt(weg.e, #weg.e.weg); weg_neu() end end,
    k_wegfort = function() if weg and weg.e.weg then F.aendere(weg.e, {weg = F.NICHTS}); F.setze(weg.e, weg.e.x, weg.e.y, weg.e.ebene, weg.e.richtung); weg_neu() end end,
    s_1 = function() stufe_um(-10) end, s_2 = function() stufe_um(-1) end, s_3 = function() stufe_um(1) end, s_4 = function() stufe_um(10) end, s_held = function() stelle_ein({stufe = F.NICHTS}) end,
    v_wacht = function() stelle_ein({jagt = F.NICHTS}) end, v_jagt = function() stelle_ein({jagt = true}) end,
    k_links = function() if gewaehlt then F.drehe(gewaehlt, 1); faerbe(gewaehlt.c, true); zustand() end end,
    k_rechts = function() if gewaehlt then F.drehe(gewaehlt, -1); faerbe(gewaehlt.c, true); zustand() end end,
    k_hin = function() local h = W.hero(); if gewaehlt and h and F.solo() then h:teleport(gewaehlt.x + 140, gewaehlt.y + 140, gewaehlt.ebene); gear.after(0.3, zustand) end end,
}
for _, a in ipairs({'figur', 'gegner', 'haendler'}) do klicks['a_' .. a] = function() setze_art(a) end end
for _, b in ipairs({'haendler', 'schmied', 'kampfkunst'}) do klicks['b_' .. b] = function() M.beruf = b; if hand and not hand.figur then hand.art = b end end end

for _, m in ipairs({'schwach', 'normal', 'stark', 'riese'}) do klicks['m_' .. m] = function() stelle_ein({staerke = m ~= 'normal' and m or F.NICHTS}) end end
for _, n in ipairs({0, 1, 5, 15, 60}) do klicks['w_' .. n] = function() stelle_ein({wieder = n > 0 and n or F.NICHTS}) end end
local function am_weg(neu) return function() if weg then F.aendere(weg.e, neu); weg_neu() end end end
klicks.r_kreis, klicks.r_rueck, klicks.g_gehen, klicks.g_rennen = am_weg({rueck = F.NICHTS}), am_weg({rueck = true}), am_weg({rennen = F.NICHTS}), am_weg({rennen = true})
for _, n in ipairs({0, 2, 5, 10}) do klicks['p_' .. n] = am_weg({pause = n > 0 and n or F.NICHTS}) end

local function geklickt(e)
    local id = e.current ~= '' and e.current or e.target
    if tipp_ab then getippt() end
    if klicks[id] then return klicks[id]() end
    local kreatur, eintrag = id:match('^t(%d+)$'), id:match('^e_(.+)$')
    if kreatur then return nimm(tonumber(kreatur)) end
    if eintrag then for _, x in ipairs(F.liste) do if x.id == eintrag then ablegen(); return waehle(x) end end end
end

local such_ab, osk
local function lade()
    if doc then return true end
    local t = {}
    for k, v in pairs(TXT) do t[k] = v[1] end
    local fehler
    doc, fehler = ui.rml.load('ui/platzieren.rml', {dp = true, origin = 'screen', on_change = function() if M.benennt then return end if M.wahl then tipp_ab = gear.time() + 0.5 else such_ab = gear.time() + 0.2 end end, model = {t = t, seite = 'wahl', art = 'figur', beruf = 'haendler', suchtext = '', nichts = false, anzahl = 0,
        z_name = '', z_text = '', hat_bild = false, in_hand = false, wahl = false, fern = false, ist_ort = false, kann_zurueck = false, hilfe = '', meldung_art = '',
        spielt = false, im_weg = false, kann_letzte = false, ist_figur = false, ist_gegner = false, e_name = '', e_spruch = '', e_ohne = '', stufe = '', fest = false, staerke = 'normal', jagt = false, wieder = 0, punkte = 0, rueck = false,
        rennen = false, pause = 0, benennt = false, gesichert = false, m_name = '', v_wort = '', weg_wort = '', weg_text = '', weg_zu = false}})
    if not doc then print('Fenster laesst sich nicht laden: ' .. tostring(fehler)) return false end
    M = doc.model
    for _, s in ipairs({'wahl', 'da'}) do doc:on('#tab-' .. s, 'click', function() getippt(); ablegen(); waehle(nil); seite(s) end) end
    doc:on('button', 'click', gear.guard('klick', geklickt))
    for _, was in ipairs({'button', 'input', 'textarea'}) do
        doc:on(was, 'mouseover', function(e) hilfe_id = e.current ~= '' and e.current or e.target; hilfe_zeigen() end)
        doc:on(was, 'mouseout', function() hilfe_id = nil; hilfe_zeigen() end)
    end
    osk = gear.kit.osk({layout = deutsch() and 'qwertz' or 'qwerty'})
    osk:attach(doc, {field = '#suchfeld', button = '#kbd-suche', open = function()
        osk:toggle({title = T('tab_wahl'), text = M.suchtext, max = 40, on_change = function(x) M.suchtext = x; such_ab = gear.time() + 0.2 end, get = function() return M.suchtext end})
    end})
    return true
end
texte_setzen = function()
    local t = {}
    for k in pairs(TXT) do t[k] = T(k) end
    M.t = t
    M.t.titel = ort and T('titel_ort') or F.sitzung.projekt ~= '' and F.sitzung.name ~= '' and F.sitzung.name or T('titel')
end

local function oeffnen()
    if not W.hero() then return end
    if not F.solo() then return gear.toast.show(T('titel'), T('nur_solo')) end
    if not lade() then return end
    offen, benennt = true, false
    if F.sitzung.projekt ~= '' then S.gast_weg(F.sitzung.projekt) end
    texte_setzen()
    F.zeigen()
    if #treffer == 0 then suche() end
    reihe(); zustand(); hilfe_zeigen()
end
schliessen = function()
    if not offen then return end
    getippt(); probe_aus()
    offen, zug = false, nil
    ablegen(); waehle(nil)
    if osk then osk:close() end
    if ort then ort = nil elseif F.im_mod() then gear.toast.show(F.sitzung.name, T('im_spiel')); uebergabe() elseif #F.liste > 0 then gear.toast.show(T('titel'), T('im_buch')) end
end

gear.on('draw', gear.guard('zeichnen', function(state)
    if not offen then return end
    if not F.solo() then if not wieder then schliessen() end return end
    if state.mode ~= 'game' or state.exclusive or state.escape_menu or state.message_box then return end
    local t = gear.time()
    if such_ab and t >= such_ab then such_ab = nil; suche() end
    if tipp_ab and t >= tipp_ab then getippt() end
    if S.gefallen and S.probe() then probe_aus(T('gefallen'), true) end
    if pruefen and t >= pruefen.zeit then nachsehen() end
    if not S.probe() and not ueber_spielfenster(state.mouse_x, state.mouse_y) then
        local z = zeiger(hand and (hand.c or hand.figur and hand.figur.c) or zug and zug.figur.c or weg and weg.e.c)
        if not probe then B.messen(state.mouse_x, z) end
        local ueber = z and not hand and not zug and not weg and unter(z)
        if z and (hand or zug or ueber or weg) then
            local r = ui.region('welt', state.screen_left, state.screen_top, state.screen_right - state.screen_left, state.screen_bottom - state.screen_top, {layer = 'world', nav = false})
            if weg then
                weg_maus(z, r)
            elseif hand then
                if r.pressed then stelle_hin(z) elseif r.hover then mitlaufen(z) end
            elseif zug then
                local e = zug.figur
                if not zug.weit and math.abs(state.mouse_x - zug.mx) + math.abs(state.mouse_y - zug.my) > 7 then zug.weit = true end
                if zug.weit and e.c and e.c:exists() then e.c:teleport(z.x + zug.dx, z.y + zug.dy, z.ebene); F.blick(e.c, e.richtung) end
                if r.released or not r.held then
                    local weit = zug.weit
                    local nx, ny = z.x + zug.dx, z.y + zug.dy
                    zug = nil
                    if weit then
                        F.versetze(e, nx, ny, z.ebene)
                        faerbe(e.c, true)
                        pruefen = {figur = e, zeit = t + 0.8, was = 'verschoben'}
                        zustand()
                        melde(name_von(e) .. T('verschoben'))
                    end
                end
            elseif r.pressed then
                waehle(ueber)
                zug = {figur = ueber, mx = state.mouse_x, my = state.mouse_y, dx = ueber.x - z.x, dy = ueber.y - z.y}
            end
        end
    end
    local mit_weg = weg and weg.e or not hand and not S.probe() and gewaehlt
    if mit_weg and mit_weg.weg then weg_malen(mit_weg) end
    if S.probe() and gear.npc.dialog_state() then return end
    if S.probe() then for _, f in ipairs({'UI_WND_MERCHANT', 'UI_WND_BLACKSMITH', 'UI_WND_MASTER', 'UI_WND_INVENTORY'}) do if ui.window_open(f) then return end end end
    hilfe_zeigen()
    doc:draw({layer = 'hud'})
    if osk then osk:draw() end
end))
gear.on('simulation.tick', gear.guard('leben', function() S.takt(); S.vorlauf_takt() end))
gear.keys.on('fenster', function() if S.probe() then probe_aus() elseif offen then schliessen() else ort = nil; oeffnen() end end)

gear.on('damage', function(hit)
    if hit.victim == 0 then return end
    local antwort = S.treffer(hit)
    if antwort ~= nil then return antwort end
    if S.probe() then return end
    if offen and gear.settings.get('schutz') then local h = W.hero(); if h and h.id == hit.victim then return 0 end end
    for _, e in ipairs(F.liste) do if e.c and e.c.id == hit.victim and e.c:is_temporary() then return 0 end end
    if hand and hand.c and hand.c.id == hit.victim then return 0 end
end)

gear.on('drops.roll', function(e) if S.ohne_beute(e) then return false end end)

local letzter_auftrag, letztes_erledigt
local function lies(datei)
    local text = gear.read(datei)
    if not text then return nil end
    local ok, d = pcall(gear.json.decode, text)
    return ok and type(d) == 'table' and d or nil
end
local function erledigt()
    if S.probe() then return end
    local d = lies('erledigt.json')
    if not d or d.nummer ~= F.sitzung.nummer or type(d.stand) ~= 'number' or d.stand < F.sitzung.stand or #F.liste == 0 and F.sitzung.projekt == '' then return end
    local war = #F.liste
    ablegen(); gewaehlt = nil
    local projekt = F.sitzung.projekt
    S.gast_weg(projekt)
    F.leeren()
    if doc then reihe(); zustand() end
    if projekt ~= '' then gear.emit('ancaria.platzieren.sitzung', {projekt = projekt, an = false}) end
    if war > 0 and offen then melde(T('uebernommen')) end
end
local function auftrag()
    local a = lies('auftrag.json')
    if not a or a.format ~= 1 or type(a.nr) ~= 'string' or a.nr == letzter_auftrag or not W.hero() then return end
    letzter_auftrag = a.nr
    if gear.read('auftrag-gelesen.txt') == a.nr then return end
    gear.save('auftrag-gelesen.txt', a.nr)
    if math.abs(os.time() - (tonumber(a.zeit) or 0)) > 1800 then return end
    if not F.solo() then return gear.toast.show(T('titel'), T('nur_solo')) end
    if offen then schliessen() end
    if a.art == 'ort' then
        ort = {nr = a.nr, name = type(a.name) == 'string' and a.name or '', kreatur = tonumber(a.kreatur) or 640}
        oeffnen()
        if not offen then ort = nil return end
        hand = {art = 'figur', kreatur = K.einer(ort.kreatur) and ort.kreatur or 640, richtung = 0}
        zustand()
    elseif a.art == 'aufstellen' and F.sitzung.auftrag ~= a.nr then
        ort = nil
        local neue = F.pruefe({format = 1, figuren = a.figuren or {}}) or {}
        F.leeren({nr = a.nr, projekt = type(a.projekt) == 'string' and a.projekt or '', name = type(a.name) == 'string' and a.name or ''}, neue)
        oeffnen()
        if offen then seite(#neue > 0 and 'da' or 'wahl') end
    elseif a.art == 'aufstellen' or a.art == 'oeffnen' then
        ort = nil
        oeffnen()
    end
    if type(a.ort) == 'table' and a.ort[1] and a.start and F.solo() then W.hero():teleport(a.ort[1] + 150, a.ort[2] + 150, a.ort[3] or 0) end
    if offen then print('Auftrag vom Buch: ' .. a.art .. ' ' .. a.nr) end
end
local function platz_da()
    if F.sitzung.projekt ~= '' and (F.steht() or S.probe()) then gear.emit('ancaria.platzieren.sitzung', {projekt = F.sitzung.projekt, an = true}) end
    for _, p in ipairs(S.gaeste()) do gear.emit('ancaria.platzieren.sitzung', {projekt = p, an = true}) end
end
local function antwort()
    if not wunsch then return end
    local d = lies('gebaut.json')
    if d and d.nr == wunsch.nr and d.ende == 'ganz' then
        if d.arbeitet then
            if not wunsch.da then wunsch.da, wunsch.bis = true, gear.time() + 45 end
        else
            wunsch = nil
            if d.ok ~= true then return melde(type(d.text) == 'string' and d.text or T('mod_nicht'), true) end
            F.gebaut(d.projekt, d.name, d.stand)
            frisch[d.projekt] = {geladen = false}
            if M then texte_setzen(); zustand() end
            local m, helfer = gear.mods.get(d.projekt), gear.mods.get('ancaria-werkbank')
            print('Mod gespeichert: ' .. d.projekt .. (m and ' (im Spiel bekannt)' or ' (neu)'))
            return melde(T(m and not (helfer and helfer.loaded) and 'mod_f11' or 'mod_da'):format(d.name))
        end
    end
    if gear.time() < wunsch.bis then return end
    local war_da = wunsch.da
    wunsch = nil
    gear.save('wunsch.json', '{}')
    melde(T(war_da and 'mod_nicht' or 'buch_zu'), war_da)
end
gear.every(0.5, gear.guard('buch', function() erledigt(); auftrag(); antwort(); uebergabe(); platz_da() end))
gear.on('ancaria.platzieren.frage', function(p)
    if frisch[p.projekt] and not frisch[p.projekt].geladen then
        frisch[p.projekt].geladen = true
        S.gast_weg(p.projekt)
    end
    platz_da()
end)

local ganz = F.lesen()
local function welt_weg() S.vergiss(); S.vorlauf_ende(); weg, tipp_ab, hand, zug, pruefen, gewaehlt = nil, nil, nil, nil, nil, nil; F.vergiss() end
gear.on('session.stop', function() if offen and not wieder then offen, ort = false, nil end welt_weg() end)
gear.on('savegame.changed', function() welt_weg(); wieder = offen and gear.time() + 1 or nil end)
gear.on('frame', gear.guard('wieder', function()
    if not wieder or gear.time() < wieder or not F.solo() then return end
    wieder = nil
    if offen then F.zeigen(); if ort then hand = {art = 'figur', kreatur = ort.kreatur, richtung = 0} end reihe(); zustand() end
end))
gear.on('unload', function() weg_ende(); S.ende(); for _, p in ipairs(S.gaeste()) do S.gast_weg(p) end if F.sitzung.projekt ~= '' then gear.emit('ancaria.platzieren.sitzung', {projekt = F.sitzung.projekt, an = false}) end if hand and hand.c then F.fort(hand.c) end F.verstecken(); if doc then doc:close(); doc, M = nil, nil end end)
gear.on('settings.changed', function(id) if doc and id == 'sprache' then texte_setzen(); reihe(); zustand() end end)

local function eintragen()
    gear.emit('ancaria.eintrag', {id = 'platzieren', reihenfolge = 72, ereignis = 'ancaria.platzieren.oeffnen',
        de = {titel = 'Figuren aufstellen', text = 'Stell Figuren, Gegner und Händler mit der Maus in die Welt. Im Buch wird daraus dein Mod.'},
        en = {titel = 'Place figures', text = 'Put figures, enemies and merchants into the world with the mouse. The book turns them into your mod.'}})
end
gear.events.declare('ancaria.platzieren.sitzung', {doc = 'Beim Aufstellen: Der Mod mit dieser Kennung nimmt seine eigenen Figuren so lange weg.', args = 'projekt, an'})
gear.events.declare('ancaria.platzieren.frage', {doc = 'Ein Mod mit aufgestellten Figuren stellt sie gleich hin. Wird er gerade umgestellt, antwortet dieser Mod sofort mit ancaria.platzieren.sitzung.', args = 'projekt'})
gear.on('load', function() eintragen(); if not ganz then print('platziert.json war beschaedigt, liegt als platziert-kaputt.txt daneben') end end)
gear.on('ancaria.suche', eintragen)
gear.on('ancaria.platzieren.oeffnen', function() ort = nil; oeffnen() end)
local echter_zeiger = W.cursor
gear.on('ancaria.platzieren.probe', function(p)
    probe = p and p.zeiger or nil
    W.cursor = p and p.ding and function() return {object = p.ding, x = 0, y = 0, layer = 0, pixel_x = 0, pixel_y = 0} end or echter_zeiger
end)
