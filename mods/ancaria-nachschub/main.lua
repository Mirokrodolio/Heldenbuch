require 'schnellladen'
local N, X = require('nachschub'), require('texte')
local L, ui, guard, esc, S = X.L, gear.ui, gear.guard, gear.kit.esc, gear.settings

local offen, doc = false, nil
local wahl = nil
local naechste = 0
local meldung_bis = 0
local STUFEN = {langsam = {1, 5, 10, 15, 20, 25, 30, 40, 50, 60}, viel = {10, 30, 60, 90, 120, 180, 240, 300}}

local function region_name(id) return id and L.regionsnamen[id] or nil end

local gezeigt = {}
local function text(sel, t) if gezeigt[sel] ~= t then gezeigt[sel] = t; doc:text(sel, t) end end
local function html(sel, t) if gezeigt[sel] ~= t then gezeigt[sel] = t; doc:html(sel, t) end end

local function male_modus()
    local jetzt = S.get('modus')
    for _, m in ipairs(N.MODI) do
        doc:class('#m-' .. m, 'an', m == jetzt)
        text('#m-' .. m .. ' .name', L['m_' .. m])
        local p = N.pause(m)
        text('#m-' .. m .. ' .satz', p == 1 and L.s_eine or p and L['s_' .. m]:format(p) or L['s_' .. m])
        if p then text('#' .. m .. '-wert', L.minuten:format(p)) end
    end
    doc:class('#wo-alle', 'an', not S.get('nur_leer'))
    doc:class('#wo-leer', 'an', S.get('nur_leer'))
end

local function male_regionen()
    doc:class('#regionenliste', 'zu', wahl ~= nil)
    doc:class('#auswahl', 'offen', wahl ~= nil)
    if wahl then
        text('#regionen', region_name(wahl))
        local t = {}
        local jetzt = S.get('region' .. wahl)
        for _, m in ipairs{'wie', 'original', 'langsam', 'viel', 'sitzung', 'nie'} do
            t[#t + 1] = ('<button class="opt%s" id="w-%s" data-no-padkey="">%s</button>'):format(m == jetzt and ' an' or '', m, esc(m == 'wie' and L.wie or L['m_' .. m]))
        end
        t[#t + 1] = ('<button class="opt nichts" id="w-zurueck" data-no-padkey="">%s</button>'):format(esc(L.zurueck))
        html('#auswahl', table.concat(t))
        return
    end
    text('#regionen', L.regionen)
    local z = N.je_region()
    local hier = N.hier()
    local t = {}
    for i = 1, 9 do
        local m = S.get('region' .. i)
        local s = z[i]
        t[#t + 1] = ('<div class="region%s"><div class="wer"><div class="rname">%s</div><div class="stand">%s</div></div><button class="rwahl%s" id="r-%d" data-no-padkey="">%s</button></div>'):format(
            hier and hier.region == i and ' jetzt' or '', esc(region_name(i)), esc(s and L.r_orte:format(s.leer, s.orte) or L.r_leer),
            m ~= 'wie' and ' eigen' or '', i, esc(m == 'wie' and L.wie or L['k_' .. m]))
    end
    html('#regionenliste', table.concat(t))
end

local function male_hier()
    local h = N.hier()
    local z = {'', '', ''}
    if not N.aktiv() then z[1] = L.mp
    elseif h then
        if h.g then
            z[1] = L.leben:format(h.l, h.g)
            z[2] = not h.t and '' or h.l >= h.g and '' or h.frei == false and not h.minuten and L.n_nie or h.minuten and h.minuten > 0 and (h.minuten <= 1 and L.n_eine or L.n_min:format(math.ceil(h.minuten))) or L.n_sofort
        else z[1] = L.keine end
        if h.region and h.uebrig and h.noetig and h.noetig > 0 then z[3] = L.boss:format(X.zahl(h.uebrig)) end
    end
    text('#ort', h and region_name(h.region) and L.hier:format(region_name(h.region)) or L.hier_keine)
    for i = 1, 3 do text('#ort' .. i, z[i]) end
end

local function hinweis(satz, gut)
    text('#hinweis', satz or L.hinweis)
    doc:class('#hinweis', 'gut', gut == true)
end

local function beschriften()
    text('#titel', L.titel); text('#ein1', L.ein1); text('#wo', L.wo)
    text('#wo-alle', L.wo_alle); text('#wo-leer', L.wo_leer); text('#alles', L.alles)
    hinweis()
end

local function male() male_modus(); male_regionen(); male_hier() end

local function erklaere(id)
    if meldung_bis > gear.time() then return end
    hinweis(id == 'zu' and L.h_zu or id == 'alles' and L.h_alles or id == 'wo-alle' and L.h_wo_alle or id == 'wo-leer' and L.h_wo_leer
        or id:match('weniger$') and L.h_weniger or id:match('mehr$') and L.h_mehr or id:match('^m%-') and L.h_modus
        or id:match('^r%-') and L.h_region or id == 'w-zurueck' and L.h_zurueck or id:match('^w%-') and L.h_wahl or nil)
end

local function stelle(art, um)
    local id = art == 'langsam' and 'langsam_min' or 'viel_min'
    local wert, liste = S.get(id), STUFEN[art]
    local neu = wert
    if um > 0 then for i = 1, #liste do if liste[i] > wert then neu = liste[i]; break end end
    else for i = #liste, 1, -1 do if liste[i] < wert then neu = liste[i]; break end end end
    S.set(id, neu)
    male_modus(); male_hier()
end

local function schliessen() offen, wahl = false, nil end
local function oeffnen() offen = true; naechste = 0 end

local function lade()
    local fehler
    doc, fehler = ui.rml.load('ui/fenster.rml', {dp = true}); gezeigt = {}
    if not doc then gear.log('Nachschub: ' .. tostring(fehler)); offen = false; return end
    beschriften()
    doc:on('#zu', 'click', guard('zu', schliessen))
    doc:on('.modus', 'click', guard('modus', function(e) S.set('modus', e.current:sub(3)); male() end))
    for _, art in ipairs{'langsam', 'viel'} do
        doc:on('#' .. art .. '-weniger', 'click', guard('weniger', function() stelle(art, -1) end))
        doc:on('#' .. art .. '-mehr', 'click', guard('mehr', function() stelle(art, 1) end))
    end
    doc:on('#wo-alle', 'click', guard('alle', function() S.set('nur_leer', false); male_modus(); male_hier() end))
    doc:on('#wo-leer', 'click', guard('leer', function() S.set('nur_leer', true); male_modus(); male_hier() end))
    doc:on('.rwahl', 'click', guard('region', function(e) wahl = tonumber(e.current:match('%d+')); male_regionen() end))
    doc:on('.opt', 'click', guard('opt', function(e)
        if wahl and e.current ~= 'w-zurueck' then S.set('region' .. wahl, e.current:sub(3)) end
        wahl = nil; male_regionen(); male_hier()
    end))
    doc:on('#alles', 'click', guard('alles', function()
        N.vergessen(); male(); hinweis(L.alles_ok, true); meldung_bis = gear.time() + 4
    end))
    doc:on('button', 'mouseover', guard('hinweis', function(e) erklaere(e.current) end))
end

local function eintrag()
    gear.emit('ancaria.eintrag', {id = 'nachschub', reihenfolge = 60, ereignis = 'ancaria.nachschub.oeffnen',
        de = {titel = X.alle.de.titel, text = X.alle.de.menue}, en = {titel = X.alle.en.titel, text = X.alle.en.menue}})
end
gear.on('load', guard('load', eintrag))
gear.on('ancaria.suche', guard('suche', eintrag))
gear.on('ancaria.nachschub.oeffnen', guard('oeffnen', oeffnen))
gear.keys.on('fenster', guard('taste', function() if offen then schliessen() else oeffnen() end end))

gear.on('ancaria.nachschub.frage', guard('frage', function(t)
    if type(t) ~= 'table' then return end
    if t.sprache then X.auto = t.sprache == 'de'; if doc then doc:close(); doc = nil end end
    t.modus, t.nur_leer, t.zahl, t.hier, t.regionen = S.get('modus'), S.get('nur_leer'), N.zahl, N.hier(), N.je_region()
    t.titel = L['m_' .. S.get('modus')]
end))

gear.on('creature.created', guard('erzeugt', N.erzeugt))
gear.on('simulation.tick', guard('tick', N.tick))
gear.on('ancaria.gegner.ersetzt', guard('ersetzt', N.ersetzt))
gear.on('ancaria.gegner.zurueck', guard('zurueck', N.zurueck))
gear.on('ancaria.gegner.entfernt', guard('entfernt', N.entfernt))
gear.on('savegame.saving', guard('sichern', N.sichern))
gear.on('session.stop', guard('stop', schliessen))
gear.on('settings.changed', guard('einstellung', function(id)
    if id == 'sprache' and doc then doc:close(); doc = nil end
    naechste = 0
end))

gear.on('draw', guard('draw', function(z)
    if not offen or type(z) ~= 'table' or z.mode ~= 'game' or z.exclusive or z.escape_menu then return end
    if not doc then lade(); if not doc then return end; naechste = 0 end
    local jetzt = gear.time()
    if jetzt >= naechste then
        naechste = jetzt + 1
        if meldung_bis > 0 and jetzt > meldung_bis then meldung_bis = 0; hinweis() end
        male()
    end
    doc:draw({layer = 'top'})
end))
