local H, S = require('spiel'), require('suche')
local TXT = require('texte')
local W, D, ui = gear.world, gear.data, gear.ui

local offen, doc, M = false, nil, nil
local fest, jetzt = nil, nil
local probe, probe_zwischenablage = nil, false
local zurueck
local meldung_bis, hilfe_id = 0, nil
local merk = gear.store.file('merkliste.json', {liste = {}}, {every = 5, check = function(d)
    local l = {}
    for _, e in ipairs(type(d) == 'table' and type(d.liste) == 'table' and d.liste or {}) do
        if type(e) == 'table' and type(e.x) == 'number' and type(e.y) == 'number' then
            l[#l + 1] = {name = type(e.name) == 'string' and e.name ~= '' and e.name or '?', x = math.floor(e.x), y = math.floor(e.y), ebene = tonumber(e.ebene) or 0,
                typ = tonumber(e.typ), intern = type(e.intern) == 'string' and e.intern or nil}
        end
    end
    return {liste = l}
end})
local MERK_MAX = 200

local function T(k)
    local p = TXT[k]
    if not p then return k end
    return H.ist_deutsch() and p[1] or p[2]
end
local function P(paar) return paar and (H.ist_deutsch() and paar[1] or paar[2]) or nil end

local HILFE = {z_name = 'h_zeile', halten = 'h_halten', loslassen = 'h_loslassen', klickmodus = 'h_klickmodus', k_spawn = 'h_spawn', k_pos = 'h_pos', k_typ = 'h_typ', k_alles = 'h_alles',
    k_merken = 'h_merken', m_hier = 'h_hier', m_springen = 'h_springen', d_springen = 'h_springen', zurueck1 = 'h_zurueck', zurueck2 = 'h_zurueck', m_loeschen = 'h_loeschen',
    m_pos = 'h_pos', m_lua = 'h_lua', m_json = 'h_json', m_datei = 'h_datei', d_erscheinen = 'h_erscheinen', merkname = 'h_name', suchfeld = 'h_suche'}

local function hilfe_zeigen()
    if not M or gear.time() < meldung_bis then return end
    M.meldung_art = ''
    local id = hilfe_id
    if id and id:find('^z%d') then M.hilfe = T('h_zeile') elseif id and HILFE[id] then M.hilfe = T(HILFE[id]) else M.hilfe = T('h_leer') end
end

local function melde(text, schlecht)
    meldung_bis = gear.time() + 4
    if M then M.hilfe, M.meldung_art = gear.fmt.fit(text, 150), schlecht and 'schlecht' or 'gut' end
end

local function kopiere(text)
    if not text or text == '' then return end
    local ok = probe_zwischenablage or gear.clipboard.set(text)
    if not ok then return melde(T('kopiert_nicht'), true) end
    local _, umbrueche = text:gsub('\n', '')
    melde(T('kopiert') .. (umbrueche > 1 and ('%d %s'):format(umbrueche + (text:sub(-1) == '\n' and 0 or 1), T('zeilen')) or (text:gsub('\n', '  '))))
    gear.emit('ancaria.lupe.kopiert', {text = text})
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
    for _, b in ipairs(fenster) do
        if mx >= b.x and my >= b.y and mx < b.x + b.w and my < b.y + b.h then return true end
    end
    return false
end

local function naechstes(x, y, layer)
    local beste, wert
    for _, k in ipairs(W.creatures_near(x + 75, y + 75, 260, {layer = layer, limit = 24})) do
        local kx, ky = k:position()
        if kx then
            local quer, hoch = math.abs((kx - x) - (ky - y)), (kx - x) + (ky - y)
            if quer < 48 and hoch > -45 and hoch < 330 then
                local w = quer / 48 + math.abs(hoch - 120) / 220
                if not wert or w < wert then beste, wert = {kreatur = k}, w end
            end
        end
    end
    if beste then return beste end
    for _, it in ipairs(W.items_near(x + 15, y + 15, 60, {layer = layer, limit = 6})) do
        local w = math.sqrt((it.x - x) ^ 2 + (it.y - y) ^ 2)
        if not wert or w < wert then beste, wert = {item = it}, w end
    end
    return beste
end

local function unter_der_maus(maus_frei)
    local it = not probe and ui.hovered_item()
    if it then return {item = it, im_fenster = true} end
    if not maus_frei then return nil end
    local c = probe or W.cursor()
    if not c then return nil end
    local ziel = {x = c.x, y = c.y, layer = c.layer or 0}
    local o = c.object
    if o and o:exists() then
        if o:is_creature() then ziel.kreatur = o else ziel.item = W.item(o.id) end
    end
    if not ziel.kreatur and not ziel.item then
        local n = naechstes(c.x, c.y, ziel.layer)
        if n then ziel.kreatur, ziel.item = n.kreatur, n.item end
    end
    return ziel
end

local function verhalten(k)
    local aus, da = {}, {}
    for _, v in ipairs(TXT.verhalten_namen) do
        local maske = (W.FLAGS[v[1]] or {})[v[2]]
        if maske and W.has_flag(k:flags(v[1]), maske) then
            local n = H.ist_deutsch() and v[3] or v[4]
            if not da[n] then da[n] = true; aus[#aus + 1] = n end
        end
    end
    if #aus == 0 then aus[1] = P(TXT.ruhig) end
    return table.concat(aus, ', ')
end

local function beschreibe(ziel)
    local b = {zeilen = {}, werte = {}}
    local function zeile(name, wert, kopie, halb)
        if wert == nil or wert == '' then return end
        b.zeilen[#b.zeilen + 1] = {links = T(name), rechts = tostring(wert), kopie = tostring(kopie or wert), halb = halb}
    end
    local held = W.hero()
    local x, y, layer = ziel.x, ziel.y, ziel.layer
    if ziel.kreatur then
        local k = ziel.kreatur
        local i = k:info()
        if not i then return nil end
        x, y, layer = i.x, i.y, i.layer
        b.art, b.typ, b.objekt = 'kreatur', i.type, i.id
        b.intern = k:type_name() or ''
        b.name = (k:is_hero() and k:name()) or k:display_name() or b.intern
        b.leben, b.leben_max = i.hp or 0, i.max_hp or 0
        zeile('nummer', b.typ, nil, true)
        zeile('stufe', i.level or 0, nil, true)
        zeile('intern', b.intern)
        zeile('leben', b.leben <= 0 and T('tot') or (gear.fmt.number(b.leben, H.ist_deutsch() and '.' or ',') .. ' / ' .. gear.fmt.number(b.leben_max, H.ist_deutsch() and '.' or ',')), ('%d'):format(b.leben_max))
        local f = k:allegiance()
        zeile('fraktion', f and ('%s (%d)'):format(P(TXT.fraktionen[f]) or '?', f), f)
        if b.leben > 0 then zeile('verhalten', verhalten(k)) end
        if held and k == held then zeile('gesinnung', T('held')) elseif held and b.leben > 0 then zeile('gesinnung', T(held:is_enemy(k) and 'feind' or 'kein_feind')) end
    elseif ziel.item then
        local it = ziel.item
        x, y, layer = it.x, it.y, it.layer
        b.art, b.typ, b.objekt = 'gegenstand', it.type, it.id
        b.intern = it.type_name or ''
        local eigen
        b.werte, eigen = H.tooltip_zeilen(it.id)
        b.typname = H.typname(it.type)
        b.name = eigen or b.typname
        local v = gear.inv.values(it.id)
        zeile('nummer', b.typ, nil, true)
        zeile('stufe', v and v.level or 0, nil, true)
        zeile('intern', b.intern)
        if b.typname ~= b.name and b.typname ~= b.intern then zeile('grundname', b.typname) end
        local art = H.enum('item_kind', it.kind)
        zeile('art', (P(TXT.arten[art]) or art or '?') .. ' (' .. tostring(it.kind) .. ')', it.kind)
        zeile('guete', P(TXT.gueten[it.quality]) or it.quality)
        if ziel.im_fenster or not it.on_ground then x = nil; b.im_fenster = true end
    else
        b.art, b.name, b.intern = 'boden', T('boden'), ''
    end
    if x then
        local kx, ky = H.kachel(x, y)
        b.x, b.y, b.layer, b.kx, b.ky = x, y, layer or 0, kx, ky
        zeile('position', ('%d, %d'):format(x, y))
        zeile('kachel', ('%d, %d'):format(kx, ky), nil, true)
        zeile('ebene', b.layer, nil, true)
        zeile('sektor', ('%03d %03d'):format(math.floor(kx / 64), math.floor(ky / 64)), ('%03d%03d'):format(math.floor(kx / 64), math.floor(ky / 64)), true)
        if b.art == 'boden' then
            zeile('region', H.region(held))
            if held then zeile('abstand', ('%d %s'):format(math.floor((held:distance(x, y) or 0) / H.KACHEL + 0.5), T('kacheln'))) end
            local _, h, m = W.clock()
            if h then zeile('zeit', ('%02d:%02d'):format(h, m)) end
        end
    end
    if b.objekt then zeile('objekt', b.objekt, nil, true) end
    return b
end

local function pos_zeile(b) return ('local x, y, ebene = %d, %d, %d'):format(b.x, b.y, b.layer or 0) end
local function spawn_zeile(typ, x, y, layer, name)
    local kreatur = D.object_types:kind(typ) == 3
    return ('gear.world.spawn(%d, %d, %d, {layer = %d%s})  -- %s'):format(typ, x, y, layer or 0, kreatur and ', temporary = true' or '', (tostring(name or ''):gsub('[\r\n]+', ' ')))
end

local letzter_stand, letzter_aufbau
local function esc(t) return (gear.kit.esc(t):gsub('{{', '{<span>{</span>'):gsub('}}', '}<span>}</span>')) end
local function zeige(b, fenster_text)
    if not M then return end
    local z = b and b.zeilen or {}
    local teile = {b and b.name or '', fest and 1 or 0, H.ist_deutsch() and 1 or 0, fenster_text and 1 or 0, gear.settings.get('klick') and 1 or 0, b and b.leben or 0}
    for _, e in ipairs(z) do teile[#teile + 1] = e.rechts end
    for _, w in ipairs(b and b.werte or {}) do teile[#teile + 1] = w end
    local stand = table.concat(teile, '\1')
    if stand == letzter_stand then return end
    letzter_stand = stand
    M.fest = fest ~= nil
    if fest then
        M.zustand1, M.zustand2 = T('st_fest'), gear.settings.get('klick') and T('st_fest2') or ''
    else
        M.zustand1, M.zustand2 = fenster_text and T('st_fenster') or T('st_zeigen'), gear.settings.get('klick') and not (b and b.im_fenster) and T('st_klick') or T('st_maus3')
    end
    if b then
        M.kopf = b.name
        M.unter = T(b.art == 'boden' and 'boden_leer' or b.art) .. (b.typ and (' ' .. b.typ) or '') .. (b.intern ~= '' and ('  ·  ' .. b.intern) or '') .. (b.im_fenster and ('  ·  ' .. T('im_inventar')) or '')
    else
        M.kopf, M.unter = T('nichts'), ''
    end
    M.mit_leben = b and b.art == 'kreatur' or false
    M.leben_breite = ('%d%%'):format(b and b.leben_max and b.leben_max > 0 and math.max(0, math.min(100, math.floor(b.leben / b.leben_max * 100 + 0.5))) or 0)
    local aufbau, erste = {}, true
    for i, e in ipairs(z) do aufbau[i] = e.links .. (e.halb and 'h' or '') end
    aufbau = table.concat(aufbau, '|')
    if aufbau ~= letzter_aufbau then
        letzter_aufbau = aufbau
        local h = {}
        for i, e in ipairs(z) do
            h[i] = ('<button class="zeile%s" id="z%d"><span class="links">%s</span><span class="rechts">%s</span><span class="zeichen icon icon-content-copy"></span></button>')
                :format(e.halb and (erste and ' halb erste' or ' halb') or '', i, esc(e.links), esc(e.rechts))
            erste = not (e.halb and erste)
        end
        doc:html('#zeilen', table.concat(h))
    else
        for i, e in ipairs(z) do doc:html('#z' .. i .. ' .rechts', esc(e.rechts)) end
    end
    local w = {}
    for i, t in ipairs(b and b.werte or {}) do w[i] = '<div>' .. esc(t) .. '</div>' end
    doc:html('#werte', table.concat(w))
    M.mit_werten = b ~= nil and #b.werte > 0
    M.mit_typ, M.mit_platz, M.mit_ziel = b ~= nil and b.typ ~= nil, b ~= nil and b.x ~= nil, b ~= nil
end

local merk_nr, loeschen_sicher, ans_ende = 0, false, 0
local function eintrag_html(id, links, rechts, gewaehlt)
    return ('<button class="eintrag%s" id="%s"><span class="links">%s</span><span class="rechts">%s</span></button>'):format(gewaehlt and ' gewaehlt' or '', id, esc(links), esc(rechts))
end
local function merkliste_zeigen()
    if not M then return end
    local l = {}
    if merk_nr > #merk.data.liste then merk_nr = 0 end
    for i, e in ipairs(merk.data.liste) do
        local kx, ky = H.kachel(e.x, e.y)
        l[i] = eintrag_html('e' .. i, e.name, ('%d, %d%s'):format(kx, ky, (e.ebene or 0) ~= 0 and (' / ' .. e.ebene) or ''), i == merk_nr)
    end
    doc:html('#merkliste', table.concat(l))
    M.merk_leer, M.merk_nr = #l == 0, merk_nr
    M.merk_name = merk_nr > 0 and merk.data.liste[merk_nr].name or ''
    M.loeschknopf = T(loeschen_sicher and 'k_ja' or 'k_loeschen')
end

local function merke(b)
    local l = merk.data.liste
    if #l >= MERK_MAX then return melde(T('voll'), true) end
    if not b or not b.x then return end
    local name, n, da = b.name, 1, {}
    for _, e in ipairs(l) do da[e.name] = true end
    while da[name] do n = n + 1; name = b.name .. ' ' .. n end
    l[#l + 1] = {name = name, x = b.x, y = b.y, ebene = b.layer or 0, typ = b.typ, intern = b.intern ~= '' and b.intern or nil}
    merk:changed()
    merk:save()
    merk_nr, loeschen_sicher = #l, false
    merkliste_zeigen()
    ans_ende = 2
    melde(T('gemerkt') .. name)
end

local function lua_text(s) return "'" .. tostring(s):gsub('\\', '\\\\'):gsub("'", "\\'"):gsub('[\r\n]+', ' ') .. "'" end
local function export_lua()
    local z = {'-- Merkliste der Modder-Lupe: Name, Position in Welteinheiten, Ebene, Kachel, Typnummer', 'return {'}
    for _, e in ipairs(merk.data.liste) do
        local kx, ky = H.kachel(e.x, e.y)
        z[#z + 1] = ('    {name = %s, x = %d, y = %d, ebene = %d, kachel = {%d, %d}%s},'):format(lua_text(e.name), e.x, e.y, e.ebene or 0, kx, ky, e.typ and (', typ = ' .. e.typ) or '')
    end
    z[#z + 1] = '}'
    return table.concat(z, '\n') .. '\n'
end

local function springe(x, y, layer)
    if not H.solo() then return melde(T('nur_solo'), true) end
    local held = W.hero()
    if not held then return end
    local hx, hy, hl = held:position()
    local ok = held:teleport(x, y, layer or 0)
    if not ok then return melde(T('sprung_nicht'), true) end
    zurueck = {x = hx, y = hy, layer = hl}
    if M then M.kann_zurueck = true end
    melde(T('gesprungen'))
end

local treffer, gewaehlt, such_ab = {}, 0, nil
local function finde_nahe(typ)
    local held = W.hero()
    local n, beste, weite = 0, nil, nil
    if not held then return 0 end
    local x, y, l = held:position()
    for _, k in ipairs(W.creatures_near(x, y, 30000, {layer = l, limit = 1000})) do
        if k:type() == typ and k ~= held then
            n = n + 1
            local d = k:distance(held)
            if d and (not weite or d < weite) then beste, weite = k, d end
        end
    end
    return n, beste, weite
end

local function detail_zeigen()
    local e = treffer[gewaehlt]
    for i = 1, #treffer do doc:class('#t' .. i, 'gewaehlt', i == gewaehlt) end
    M.gewaehlt = e and gewaehlt or 0
    if not e then return end
    M.d_erscheinen, M.d_springen, M.d_knopf2 = false, false, ''
    M.d_name = gear.fmt.fit(e.name, 90)
    if e.typ then
        local text = ('%s %d  ·  %s'):format(T('nummer'), e.typ, e.intern or '')
        M.d_knopf1, M.d_knopf2 = T('k_typ'), T('k_spawn')
        if M.was == 'kreaturen' then
            local n, _, weite = finde_nahe(e.typ)
            text = text .. '\n' .. (n > 0 and (T('in_der_naehe') .. n .. T('naechster') .. math.floor(weite / H.KACHEL + 0.5) .. ' ' .. T('kacheln')) or T('keine_nah'))
            M.d_erscheinen, M.d_springen = true, n > 0
        end
        M.d_text = text
    elseif e.ort then
        M.d_text = ('%s %d, %d  ·  %s'):format(T('kachel'), e.kx, e.ky, e.intern)
        M.d_knopf1, M.d_springen = T('k_pos'), true
    else
        M.d_name = e.schluessel or ('Text ' .. tostring(e.id))
        M.d_text = e.name
        M.d_knopf1 = T('k_text')
    end
end

local function suche()
    local was, frage = M.was, M.suchtext or ''
    local gesamt
    treffer, gesamt = S.finde(was, frage)
    local l = {}
    for i, e in ipairs(treffer) do
        l[i] = eintrag_html('t' .. i, gear.fmt.fit((e.name:gsub('%s+', ' ')), was == 'texte' and 62 or 44),
            e.typ and tostring(e.typ) or e.ort and (e.kx .. ', ' .. e.ky) or e.schluessel and '' or tostring(e.id))
    end
    doc:html('#trefferliste', table.concat(l))
    M.treffer_leer = #l == 0
    M.treffer_hinweis = frage == '' and T('s_leer') or T('s_nichts')
    M.treffer_text = #l == 0 and '' or (gesamt .. ' ' .. T(gesamt == 1 and 'treffer1' or 'treffer') .. (gesamt > #l and (' (' .. T('mehr') .. #l .. ')') or ''))
    gewaehlt = #l == 1 and 1 or 0
    detail_zeigen()
end

local function texte_setzen()
    local t = {}
    for k, v in pairs(TXT) do if type(v) == 'table' and type(v[1]) == 'string' and type(v[2]) == 'string' and #v == 2 then t[k] = P(v) end end
    M.t = t
    M.t.titel = T('titel') .. (gear.keys.label('lupe') ~= '' and ('  (' .. gear.keys.label('lupe') .. ')') or '')
    letzter_stand, letzter_aufbau = nil, nil
    merkliste_zeigen()
    suche()
    hilfe_zeigen()
end

local osk
local function anfangsmodell()
    local t = {}
    for k, v in pairs(TXT) do if type(v) == 'table' and type(v[1]) == 'string' and type(v[2]) == 'string' and #v == 2 then t[k] = v[1] end end
    return {t = t, seite = 'zeigen', fest = false, zustand1 = '', zustand2 = '', kopf = '', unter = '', mit_leben = false, leben_breite = '0%', mit_werten = false, mit_typ = false, mit_platz = false, mit_ziel = false, klick = gear.settings.get('klick') == true, solo = true, kann_zurueck = false,
        was = 'kreaturen', suchtext = '', treffer_leer = true, treffer_hinweis = '', treffer_text = '', gewaehlt = 0,
        d_name = '', d_text = '', d_knopf1 = '', d_knopf2 = '', d_erscheinen = false, d_springen = false,
        merk_leer = true, merk_nr = 0, merk_name = '', loeschknopf = '', hilfe = '', meldung_art = ''}
end

local schliessen
local function loslassen() fest, letzter_stand = nil, nil end
local function festhalten(maus_frei)
    local ziel = unter_der_maus(maus_frei ~= false)
    local b = ziel and beschreibe(ziel) or (maus_frei == nil and jetzt) or nil
    if b then fest, jetzt, letzter_stand = b, b, nil end
end

local function seite(s)
    M.seite = s
    loeschen_sicher = false
    if s == 'merken' then merkliste_zeigen() elseif s == 'suchen' then suche() end
    hilfe_id = nil
    hilfe_zeigen()
end

local function umbenennen(name)
    local e = merk.data.liste[merk_nr]
    name = gear.fmt.fit(name or '', 60)
    if e and name ~= '' and name ~= e.name then
        e.name = name
        merk:changed()
        doc:html('#e' .. merk_nr .. ' .links', esc(name))
    end
end

local klicks = {
    klickmodus = function()
        local an = not gear.settings.get('klick')
        gear.settings.set('klick', an)
        M.klick, letzter_stand = an, nil
    end,
    z_name = function() if jetzt then kopiere(jetzt.name) end end,
    zu = function() schliessen() end,
    halten = function() if jetzt then fest, letzter_stand = jetzt, nil end end,
    loslassen = loslassen,
    k_pos = function() if jetzt and jetzt.x then kopiere(pos_zeile(jetzt)) end end,
    k_typ = function() if jetzt and jetzt.typ then kopiere(tostring(jetzt.typ)) end end,
    k_spawn = function()
        if not jetzt or not jetzt.typ then return end
        local x, y, l = jetzt.x, jetzt.y, jetzt.layer
        if not x then x, y, l = W.hero():position() end
        kopiere(spawn_zeile(jetzt.typ, x, y, l, jetzt.typname or jetzt.name))
    end,
    k_alles = function()
        if not jetzt then return end
        local z = {}
        for _, e in ipairs(jetzt.zeilen) do z[#z + 1] = e.links .. ': ' .. e.rechts end
        if #jetzt.werte > 0 then z[#z + 1] = T('werte') .. ':'; for _, w in ipairs(jetzt.werte) do z[#z + 1] = '  ' .. w end end
        kopiere(table.concat(z, '\n'))
    end,
    k_merken = function() merke(jetzt) end,
    m_hier = function()
        local held = W.hero()
        if not held then return end
        local x, y, l = held:position()
        merke({name = H.region(held) or T('boden'), x = x, y = y, layer = l, intern = ''})
    end,
    m_pos = function() local e = merk.data.liste[merk_nr]; if e then kopiere(pos_zeile({x = e.x, y = e.y, layer = e.ebene})) end end,
    m_springen = function() local e = merk.data.liste[merk_nr]; if e then springe(e.x, e.y, e.ebene) end end,
    m_loeschen = function()
        local e = merk.data.liste[merk_nr]
        if not e then return end
        if not loeschen_sicher then loeschen_sicher = true; M.loeschknopf = T('k_ja'); return melde(T('wirklich'), true) end
        table.remove(merk.data.liste, merk_nr)
        merk:changed(); merk:save()
        merk_nr, loeschen_sicher = 0, false
        merkliste_zeigen()
        melde(T('geloescht') .. e.name)
    end,
    m_lua = function() kopiere(export_lua()) end,
    m_json = function() kopiere(gear.json.encode(merk.data.liste)) end,
    m_datei = function()
        if gear.save('merkliste-export.lua', export_lua()) then melde(T('geschrieben') .. 'mods\\ancaria-lupe\\merkliste-export.lua') else melde(T('schreiben_nicht'), true) end
    end,
    d_kopie1 = function()
        local e = treffer[gewaehlt]
        if not e then return end
        if e.typ then kopiere(tostring(e.typ))
        elseif e.ort then kopiere(pos_zeile(e))
        else kopiere(e.id and ('gear.text.get(%d)  -- %s'):format(e.id, gear.fmt.fit((e.name:gsub('%s+', ' ')), 80)) or e.name) end
    end,
    d_kopie2 = function()
        local e, held = treffer[gewaehlt], W.hero()
        if not e or not e.typ or not held then return end
        local x, y, l = held:position()
        kopiere(spawn_zeile(e.typ, x + 100, y - 100, l, e.name))
    end,
    d_erscheinen = function()
        local e, held = treffer[gewaehlt], W.hero()
        if not e or not e.typ or not held then return end
        if not H.solo() then return melde(T('nur_solo'), true) end
        local x, y, l = held:position()
        local k = W.spawn(e.typ, x + 130, y - 130, {layer = l, temporary = true})
        if not k then return melde(T('erscheinen_nicht'), true) end
        detail_zeigen()
        melde(T('erschienen') .. e.name)
    end,
    d_springen = function()
        local e = treffer[gewaehlt]
        if not e then return end
        if e.ort then return springe(e.x, e.y, e.layer) end
        local _, k = finde_nahe(e.typ)
        if k then local x, y, l = k:position(); springe(x + 60, y + 60, l) end
    end,
    zurueck1 = function() if zurueck then springe(zurueck.x, zurueck.y, zurueck.layer) end end,
}
klicks.zurueck2 = klicks.zurueck1

local function geklickt(e)
    local id = e.current ~= '' and e.current or e.target
    local art, nr = id:match('^([zte])(%d+)$')
    nr = tonumber(nr)
    if art == 'z' then
        local z = jetzt and jetzt.zeilen[nr]
        if z then kopiere(z.kopie) end
    elseif art == 't' then
        gewaehlt = nr
        detail_zeigen()
    elseif art == 'e' then
        merk_nr, loeschen_sicher = nr, false
        merkliste_zeigen()
    elseif id:find('^s_') then
        M.was = id:sub(3)
        suche()
    elseif klicks[id] then
        if id ~= 'm_loeschen' then loeschen_sicher = false; if M then M.loeschknopf = T('k_loeschen') end end
        klicks[id]()
    end
end

local function lade()
    if doc then return true end
    local fehler
    doc, fehler = ui.rml.load('ui/lupe.rml', {dp = true, model = anfangsmodell(), on_change = function(_, m)
        such_ab = gear.time() + 0.2
        if M.seite == 'merken' then umbenennen(m.merk_name) end
    end})
    if not doc then gear.log('Fenster laesst sich nicht laden: ' .. tostring(fehler)); return false end
    M = doc.model
    M.klick = gear.settings.get('klick') == true
    for _, s in ipairs({'zeigen', 'suchen', 'merken'}) do doc:on('#tab-' .. s, 'click', function() seite(s) end) end
    doc:on('button', 'click', gear.guard('klick', geklickt))
    local function hinweis(e) hilfe_id = e.current ~= '' and e.current or e.target; hilfe_zeigen() end
    local function weg() hilfe_id = nil; hilfe_zeigen() end
    for _, was in ipairs({'button', 'input'}) do doc:on(was, 'mouseover', hinweis); doc:on(was, 'mouseout', weg) end
    osk = gear.kit.osk({layout = H.ist_deutsch() and 'qwertz' or 'qwerty'})
    osk:attach(doc, {field = '#suchfeld', button = '#kbd-suche', open = function()
        osk:toggle({title = T('tab_suchen'), text = M.suchtext, max = 60, on_change = function(t) M.suchtext = t; such_ab = gear.time() + 0.2 end, get = function() return M.suchtext end})
    end})
    osk:attach(doc, {field = '#merkname', button = '#kbd-merk', open = function()
        osk:toggle({title = T('name'), text = M.merk_name, max = 60, on_change = function(t) M.merk_name = t; umbenennen(t) end, get = function() return M.merk_name end})
    end})
    texte_setzen()
    return true
end

local function oeffnen(s)
    if not W.hero() then return end
    if not lade() then return end
    offen, letzter_stand = true, nil
    if s then seite(s) end
end
schliessen = function()
    offen, fest = false, nil
    if merk.dirty then merk:save() end
    if osk then osk:close() end
end

local pick_zeit = 0
gear.on('draw', gear.guard('zeichnen', function(state)
    if not offen then return end
    if state.mode ~= 'game' or state.exclusive or state.escape_menu or state.message_box then return end
    local auf_fenster = ueber_spielfenster(state.mouse_x, state.mouse_y)
    local maus_frei
    if not auf_fenster and gear.settings.get('klick') and M.seite == 'zeigen' then
        local r = ui.region('welt', state.screen_left, state.screen_top, state.screen_right - state.screen_left, state.screen_bottom - state.screen_top, {layer = 'world', nav = false})
        maus_frei = r.hover
        if r.pressed then festhalten(true) end
    else
        maus_frei = not auf_fenster and not ui.over_ui()
    end
    local t = gear.time()
    if t - pick_zeit >= 0.12 then
        pick_zeit = t
        if fest then
            zeige(fest)
        elseif M.seite == 'zeigen' then
            local ziel = unter_der_maus(maus_frei)
            if ziel then jetzt = beschreibe(ziel) end
            zeige(jetzt, not ziel and not maus_frei and auf_fenster)
        end
        M.solo = H.solo()
        if such_ab and t >= such_ab then such_ab = nil; if M.seite == 'suchen' then suche() end end
        hilfe_zeigen()
    end
    doc:draw({layer = 'hud'})
    if ans_ende > 0 then
        ans_ende = ans_ende - 1
        local liste = ans_ende == 0 and M.seite == 'merken' and doc:query('#merkliste')
        if liste then liste:scroll('end') end
    end
    if osk then osk:draw() end
end))

gear.keys.on('lupe', function() if offen then schliessen() else oeffnen('zeigen') end end)
gear.keys.on('festhalten', function()
    if not offen or not M or M.seite ~= 'zeigen' then return end
    if fest then loslassen() else festhalten() end
end)

gear.on('settings.changed', function(id)
    if not doc then return end
    if id == 'sprache' then texte_setzen() elseif id == 'klick' then M.klick = gear.settings.get('klick') == true; letzter_stand = nil end
end)
gear.on('session.stop', function() offen, fest, jetzt, zurueck = false, nil, nil, nil; if M then M.kann_zurueck = false end end)
gear.on('savegame.changed', function() fest, jetzt, zurueck = nil, nil, nil; if M then M.kann_zurueck = false end end)
gear.on('unload', function() if merk.dirty then merk:save() end; if doc then doc:close(); doc, M = nil, nil end end)

local function eintragen()
    gear.emit('ancaria.eintrag', {id = 'lupe', reihenfolge = 70, ereignis = 'ancaria.lupe.oeffnen',
        de = {titel = 'Modder-Lupe', text = 'Zeigt Name, Nummer, Werte und Position von allem, worauf du zeigst.'},
        en = {titel = 'Modder\'s lens', text = 'Shows the name, number, values and position of whatever you point at.'}})
end
gear.events.declare('ancaria.lupe.kopiert', {doc = 'Die Lupe hat etwas in die Zwischenablage gelegt.', args = 'text'})
gear.on('load', eintragen)
gear.on('ancaria.suche', eintragen)
gear.on('ancaria.lupe.oeffnen', function(e) oeffnen(type(e) == 'table' and e.seite or 'zeigen') end)
gear.on('ancaria.lupe.schliessen', function() schliessen() end)
gear.on('ancaria.lupe.probe', function(p)
    probe = p and p.zeiger or nil
    if p and p.ohne_zwischenablage ~= nil then probe_zwischenablage = p.ohne_zwischenablage end
    if p and p.sprache then gear.settings.set('sprache', p.sprache) end
end)
