local D = require('daten')
local T, ui = D.T, gear.ui
local F = {offen = false, reiter = 'meine', filter = 'alle', suche = '', wahl = {}}
local doc, zeilen, fuss_grund, stand_alt
local angesehen = {}

local function sicher(s) return (tostring(s):gsub('&', '&amp;'):gsub('<', '&lt;'):gsub('>', '&gt;'):gsub('"', '&quot;')) end

local STIL = [[
body { width: 100%; font-family: "Segoe UI"; font-size: 15dp; color: #ece6d8; }
#fenster { position: absolute; left: 32dp; top: 16dp; width: 960dp; height: 736dp; box-sizing: border-box; }
.grund { position: absolute; left: 23dp; top: 25dp; right: 23dp; bottom: 28dp; background-color: #0b0a0c; z-index: -1; }
.kopf { position: absolute; left: 30dp; right: 30dp; top: 27dp; height: 40dp; text-align: center; font-family: "Sacred Start"; font-size: 32dp; line-height: 38dp; color: #ffd780; }
.tabbar { position: absolute; left: 32dp; right: 32dp; top: 74dp; height: 34dp; margin: 0; }
.mitte { position: absolute; left: 32dp; right: 32dp; top: 120dp; bottom: 92dp; }
.mitte.kuerzer { bottom: 136dp; }
.streifen { position: absolute; left: 32dp; right: 32dp; bottom: 92dp; height: 38dp; display: flex; flex-direction: row; align-items: center; background-color: #2a1f12; border: 1dp #8c7440; box-sizing: border-box; padding: 0 6dp 0 12dp; }
.streifen .was { flex: 1 1 auto; min-width: 0; height: 20dp; line-height: 20dp; overflow: hidden; white-space: nowrap; color: #efe4c8; }
.streifen .titel { flex: none; color: #ffd780; margin-right: 8dp; }
.fuss { position: absolute; left: 32dp; right: 32dp; bottom: 34dp; height: 52dp; box-sizing: border-box; display: flex; flex-direction: row; align-items: center; border-top: 1dp #6b5630a0; padding: 6dp 0 0 4dp; }
#erklaerung { flex: 1 1 auto; min-width: 0; color: #efe4c8; line-height: 19dp; max-height: 38dp; padding-right: 14dp; white-space: normal; overflow: hidden; }
#erklaerung.ruhig { color: #a89f8c; }
.fuss button.game-button { flex: none; margin: 0; font-size: 16dp; }

.links { position: absolute; left: 0; top: 0; bottom: 0; width: 446dp; }
.werkzeug { position: absolute; left: 0; right: 0; top: 0; height: 32dp; display: flex; flex-direction: row; align-items: center; }
.suchfeld { position: relative; flex: none; width: 146dp; height: 28dp; margin-right: 8dp; }
.suchfeld input.field { display: block; width: 146dp; height: 28dp; box-sizing: border-box; padding: 3dp 8dp; font-size: 15dp; line-height: 20dp; }
.suchfeld .leer { position: absolute; left: 10dp; top: 4dp; color: #8c8c8c; font-size: 15dp; line-height: 20dp; pointer-events: none; }
button.filter { display: block; flex: none; height: 26dp; min-width: 0; margin: 0 2dp 0 0; padding: 0 8dp; line-height: 24dp; border: 0; border-bottom: 2dp #00000000; background-color: transparent; decorator: none; color: #cfc6b2; font-size: 14dp; white-space: nowrap; transform: none; }
button.filter:hover, button.filter:focus { color: #ffffff; background-color: transparent; border: 0; border-bottom: 2dp #8c7440; transform: none; }
button.filter.on { color: #ffcf40; border: 0; border-bottom: 2dp #ffcf40; }
.werkzeug button.alleupd { margin: 0; font-size: 15dp; }
#liste { position: absolute; left: 0; right: 0; top: 40dp; bottom: 0; overflow-x: hidden; overflow-y: auto; background-color: #12101480; border: 1dp #4a4030; }
.gr { padding: 8dp 10dp 4dp 10dp; font-family: "Sacred Game"; font-size: 17dp; line-height: 22dp; color: #f0c860; }
button.zeile { display: block; position: relative; box-sizing: border-box; height: 46dp; min-width: 0; margin: 0 4dp 2dp 4dp; padding: 0; text-align: left; border: 1dp #00000000; background-color: #17131080; decorator: none; color: #ece6d8; transform: none; font-effect: none; cursor: pointer; overflow: hidden; }
button.zeile:hover, button.zeile:focus { background-color: #2a1f12; border: 1dp #8c7440; transform: none; color: #ffffff; }
button.zeile.gewaehlt { background-color: #3a2a14; border: 1dp #ffd780; }
.punkt { position: absolute; left: 11dp; top: 17dp; width: 10dp; height: 10dp; border-radius: 5dp; background-color: #6a665e; }
.punkt.gut { background-color: #7fd37f; } .punkt.warn { background-color: #ffc060; } .punkt.rot { background-color: #ff6a5a; } .punkt.neu { background-color: #9cd0ff; }
.zn { position: absolute; left: 32dp; right: 10dp; top: 3dp; height: 21dp; line-height: 21dp; font-size: 16dp; color: #ffe2a0; white-space: nowrap; overflow: hidden; }
.zeile.aus .zn { color: #b8ae98; }
.zt { position: absolute; left: 32dp; right: 10dp; top: 23dp; height: 18dp; line-height: 18dp; font-size: 13dp; color: #a89f8c; white-space: nowrap; overflow: hidden; }
.marke { position: absolute; right: 8dp; top: 5dp; height: 17dp; line-height: 16dp; padding: 0 7dp; font-size: 12dp; color: #17120d; background-color: #9cd0ff; border-radius: 3dp; }
.marke.problem { background-color: #ff8a6a; } .marke.vor { background-color: #ffd780; } .marke.neu { background-color: #7fd37f; }
.nichts { padding: 30dp 24dp; text-align: center; color: #cfc6b2; white-space: normal; line-height: 21dp; }

.rechts { position: absolute; left: 460dp; top: 0; right: 0; bottom: 0; }
#inhalt { position: absolute; left: 0; right: 0; top: 0; overflow-y: auto; padding-right: 6dp; }
#knoepfe { position: absolute; left: 0; right: 0; bottom: 0; }
.kreihe { display: flex; flex-direction: row; margin-top: 7dp; }
.kreihe button.game-button { flex: 1 1 0; min-width: 0; box-sizing: border-box; margin: 0 6dp 0 0; padding: 0; border: 1dp #6b5630; font-size: 16dp; text-align: center; white-space: nowrap; }
.kreihe button.game-button:hover, .kreihe button.game-button:focus { border: 1dp #ffd780; }
.kreihe button.game-button.vor { color: #ffd54a; }
.dn { font-family: "Sacred Game"; font-size: 25dp; line-height: 31dp; color: #ffd780; white-space: normal; word-break: break-word; }
.dm { font-size: 13dp; line-height: 18dp; color: #a89f8c; white-space: normal; margin-bottom: 8dp; word-break: break-word; }
.dz { position: relative; padding: 0 0 0 20dp; font-size: 16dp; line-height: 22dp; color: #ffffff; }
.dz .punkt { left: 2dp; top: 7dp; }
.dg { padding: 2dp 0 0 20dp; line-height: 20dp; color: #ffdca0; white-space: normal; }
.dk { padding: 3dp 0 0 20dp; font-size: 12dp; line-height: 16dp; color: #9a917e; white-space: normal; word-break: break-word; }
.dt { margin-top: 9dp; line-height: 21dp; white-space: normal; word-break: break-word; }
.dw { margin-top: 7dp; font-size: 14dp; line-height: 19dp; color: #a89f8c; white-space: normal; }
.dw.warn { color: #ffc878; }
.du { margin: 12dp 0 3dp 0; font-family: "Sacred Game"; font-size: 17dp; line-height: 22dp; color: #f0c860; border-bottom: 1dp #6b563080; white-space: normal; }
.dv { margin-top: 5dp; font-size: 13dp; line-height: 18dp; color: #ffe2a0; }
.dp { position: relative; padding-left: 14dp; margin-top: 3dp; font-size: 14dp; line-height: 19dp; color: #d8d0bc; white-space: normal; word-break: break-word; }
.dp .strich { position: absolute; left: 2dp; top: 8dp; width: 5dp; height: 2dp; background-color: #8c7440; }
.dl { font-size: 14dp; line-height: 19dp; color: #c8c0ac; white-space: normal; word-break: break-word; }

.wsatz { height: 40dp; line-height: 20dp; color: #cfc6b2; white-space: normal; }
#karten { position: absolute; left: 0; right: 0; top: 44dp; bottom: 0; display: flex; flex-direction: row; flex-wrap: wrap; align-content: flex-start; overflow-x: hidden; overflow-y: auto; }
button.karte { display: block; position: relative; box-sizing: border-box; flex: none; width: 274dp; height: 236dp; margin: 0 8dp 10dp 0; padding: 0; min-width: 0; overflow: hidden; border: 2dp #6b5630; background-color: #17120d; decorator: none; text-align: left; transform: none; font-effect: none; cursor: pointer; color: #ece6d8; }
button.karte:hover, button.karte:focus { border: 2dp #ffd780; background-color: #2a1f12; transform: none; }
button.karte.vor { border: 2dp #ffd54a; } button.karte.jetzt { border: 2dp #7fd37f; }
.kbild { position: absolute; left: 0; top: 0; right: 0; height: 128dp; opacity: 0.8; }
.kschrift { position: absolute; left: 0; right: 0; bottom: 0; height: 142dp; background-color: #0b0a0ce8; border-top: 1dp #6b5630; padding: 4dp 10dp 0 10dp; box-sizing: border-box; }
.kn { height: 27dp; line-height: 27dp; font-family: "Sacred Game"; font-size: 20dp; color: #ffe2a0; white-space: nowrap; overflow: hidden; text-align: center; }
.kt { height: 54dp; font-size: 14dp; line-height: 18dp; color: #cfc6b2; white-space: normal; overflow: hidden; text-align: center; }
.kz { height: 18dp; font-size: 13dp; line-height: 18dp; color: #a89f8c; white-space: nowrap; overflow: hidden; text-align: center; }
.ka { margin-top: 3dp; height: 20dp; font-size: 14dp; line-height: 20dp; color: #ffd780; text-align: center; white-space: nowrap; overflow: hidden; }
.karte.jetzt .ka { color: #7fd37f; }

.ohne { position: absolute; left: 130dp; right: 130dp; top: 56dp; }
.ohne .ot { font-family: "Sacred Game"; font-size: 25dp; line-height: 32dp; color: #ffd780; text-align: center; margin-bottom: 14dp; white-space: normal; }
.ohne .os { font-size: 16dp; line-height: 23dp; white-space: normal; text-align: center; margin-bottom: 10dp; }
.ohne .op { position: relative; margin: 0 40dp 7dp 60dp; padding-left: 18dp; font-size: 16dp; line-height: 22dp; color: #ffe2a0; white-space: normal; }
.ohne .op .punkt { left: 0; top: 7dp; background-color: #8c7440; }
.ohne .oe { margin-top: 16dp; font-size: 15dp; line-height: 21dp; color: #a89f8c; text-align: center; white-space: normal; }
]]

local BILD = {klassisch = {'GUI_QBP_GLAD', '18%'}, bequem = {'GUI_QBP_WELF', '18%'}, alles = {'GUI_QBP_SERA', '18%'}, modder = {'GUI_QBP_DWA', '18%'}}
local EIGEN = {{'GUI_QBP_DELF', '18%'}, {'GUI_QBP_VAMP', '18%'}, {'GUI_HERO_MAGE2', '50%'}, {'GUI_HERO_VAMP2', '50%'}, {'GUI_QBP_MAGE', '18%'}, {'GUI_QBP_DAE', '18%'}}

local function eintrag(id) for _, m in ipairs(zeilen or {}) do if m.id == id then return m end end end
local function vorgemerkt(m)
    local w = D.wunsch()
    return m.holen and (w.einbauen[m.id] or w.aktualisieren[m.id]) or not m.holen and (w.an[m.id] or w.aus[m.id] or w.aktualisieren[m.id])
end

local function zeile(i, m, gewaehlt)
    local marke
    if vorgemerkt(m) then marke = {'vor', T('m_vor')} elseif m.problem then marke = {'problem', T('m_problem')}
    elseif m.neu and F.reiter == 'meine' then marke = {'neu', T('m_neu')} elseif m.update then marke = {'', T('m_update')} end
    local platz = marke and 32 or 40
    return ('<button class="zeile%s%s" id="z%d" data-no-padkey=""><div class="punkt %s"></div><div class="zn">%s</div><div class="zt">%s</div>%s</button>'):format(
        (m.an or m.holen) and '' or ' aus', gewaehlt and ' gewaehlt' or '', i, m.farbe, sicher(D.kurz(m.name, platz)), sicher(D.kurz(m.text, 55)), marke and ('<div class="marke %s">%s</div>'):format(marke[1], sicher(marke[2])) or '')
end

local function passt(m)
    if F.reiter == 'meine' then
        if F.filter == 'an' and not m.an or F.filter == 'probleme' and not m.problem or F.filter == 'neu' and not (m.neu or m.update) then return false end
    end
    return F.suche == '' or m.such:find(D.falten(F.suche), 1, true) ~= nil
end

local sichtbar = {}
local function fuelle_liste()
    if not doc:query('#liste') then return end
    local kasten = doc:query('#liste')
    local oben = kasten:scroll()
    local t, g = {}, nil
    sichtbar = {}
    for _, m in ipairs(zeilen) do if passt(m) then
        sichtbar[#sichtbar + 1] = m
    end end
    local da = false
    for _, m in ipairs(sichtbar) do da = da or m.id == F.wahl[F.reiter] end
    if not da then F.wahl[F.reiter] = sichtbar[1] and sichtbar[1].id end
    for i, m in ipairs(sichtbar) do
        if m.gruppe ~= g then g = m.gruppe t[#t + 1] = '<div class="gr">' .. sicher(g == 'updates' and T('updates') or D.gruppe(g)) .. '</div>' end
        t[#t + 1] = zeile(i, m, m.id == F.wahl[F.reiter])
    end
    if #sichtbar == 0 then
        local s = #zeilen == 0 and F.reiter == 'entdecken' and 'nichts_entdecken' or F.suche == '' and F.filter == 'probleme' and 'nichts_probleme' or F.suche == '' and F.filter == 'neu' and 'nichts_neu' or 'nichts'
        t[1] = '<div class="nichts">' .. sicher(T(s)) .. '</div>'
    end
    kasten:html(table.concat(t))
    if oben then kasten:scroll(oben) end
end

local function punkte(t, e)
    if #e.punkte == 0 then return end
    t[#t + 1] = '<div class="dv">' .. sicher(T('version', e.version) .. (e.datum and ', ' .. (D.sprache() == 'de' and e.datum:gsub('(%d+)%-(%d+)%-(%d+)', '%3.%2.%1') or e.datum) or '')) .. '</div>'
    for _, p in ipairs(e.punkte) do t[#t + 1] = '<div class="dp"><div class="strich"></div>' .. sicher(p) .. '</div>' end
end

local function knopf(id, text, vor) return ('<button class="game-button%s" id="%s" data-no-padkey="">%s</button>'):format(vor and ' vor' or '', id, sicher(text)) end

local function fuelle_rechts()
    if not doc:query('#inhalt') then return end
    local m = eintrag(F.wahl[F.reiter])
    if not m or #sichtbar == 0 then doc:html('#inhalt', '') doc:html('#knoepfe', '') return end
    local t, w, einzeln = {}, D.wunsch(), gear.mp.mode() == 'single'
    local function add(k, s) t[#t + 1] = '<div class="' .. k .. '">' .. s .. '</div>' end
    add('dn', sicher(m.name))
    local fuss = {}
    if m.version ~= '' then fuss[#fuss + 1] = T('version', m.version) end
    if m.autor ~= '' then fuss[#fuss + 1] = T('von', m.autor) end
    add('dm', sicher(table.concat(fuss, ' ')))
    add('dz', '<div class="punkt ' .. m.farbe .. '"></div>' .. sicher(m.zustand))
    if m.grund then add('dg', sicher(m.grund)) end
    if m.technik then add('dk', sicher(m.technik)) end
    if m.text ~= '' then add('dt', sicher(m.text)) end
    if m.holen and not m.update then
        local mit, fehlt = {}, {}
        for _, b in ipairs(m.braucht) do if not gear.mods.get(b) then local x = D.angebot.mods[b] table.insert(x and x.neu and mit or fehlt, D.name(b)) end end
        if #mit > 0 then add('dw', sicher(T('kommt_mit', table.concat(mit, ', ')))) end
        if #fehlt > 0 then add('dw warn', sicher(T('bekommt_nicht', table.concat(fehlt, ', ')))) end
    elseif not m.holen and not m.unlesbar then
        add(m.neustart and 'dw warn' or 'dw', sicher(m.neustart and T('neustart') or T('sofort')))
        if #m.braucht > 0 then local n = {} for i, b in ipairs(m.braucht) do n[i] = D.name(b) end add('dw', sicher(T('braucht', table.concat(n, ', ')))) end
        if not einzeln then add('dw warn', sicher(T('netz'))) end
    end
    if m.neu and F.reiter == 'meine' then angesehen[m.id] = true end
    if m.neues then add('du', sicher(T('updates') .. ': ' .. T('version', m.update or m.version))) add('dl', (sicher(m.neues):gsub('\r?\n', '<br/>'))) end
    if not m.holen and not m.unlesbar then
        local l = D.aenderungen(m.id, m.neu and m.neu.von, m.version)
        if m.neu and not m.neu.von and #l == 0 then add('dw', sicher(T('neu_eingebaut') .. '.'))
        elseif m.neu or #l > 0 then add('du', sicher(m.neu and (m.neu.von and T('neu_seit', m.neu.von) or T('neu_eingebaut')) or T('zuletzt'))) end
        if m.neu and m.neu.von and #l == 0 then add('dl', sicher(T('keine_liste'))) end
        for _, e in ipairs(l) do punkte(t, e) end
        if m.lang and D.falten(m.lang) ~= D.falten(m.text) then add('du', sicher(T('autor_text'))) add('dl', sicher(m.lang)) end
    end
    local k, reihe = {}, function(...) local s = table.concat{...} return s ~= '' and '<div class="kreihe">' .. s .. '</div>' or nil end
    local function dazu(s) if s then k[#k + 1] = s end end
    if m.holen then
        local l = m.update and 'aktualisieren' or 'einbauen'
        dazu(reihe(knopf('holen', w[l][m.id] and T('streichen') or m.update and T('aktualisieren', D.kurz(m.update, 14)) or T('einbauen'), w[l][m.id])))
    elseif not m.unlesbar then
        dazu(reihe(m.einstellungen and knopf('einstellungen', T('einstellungen')) or '', m.tasten and knopf('tasten', T('tasten')) or ''))
        local spaeter = ''
        if D.angebot then
            local liste = m.an and 'aus' or 'an'
            spaeter = knopf('spaeter', w[liste][m.id] and T('streichen') or T(m.an and 'spaeter_aus' or 'spaeter_an'), w[liste][m.id])
        end
        dazu(reihe(einzeln and knopf('jetzt', T('jetzt')) or '', spaeter))
        if m.update then dazu(reihe(knopf('update', w.aktualisieren[m.id] and T('streichen') or T('aktualisieren', D.kurz(m.update, 14)), w.aktualisieren[m.id]))) end
    end
    doc:html('#knoepfe', table.concat(k))
    doc:style('#inhalt', 'bottom', (#k * 45 + 6) .. 'dp')
    doc:html('#inhalt', table.concat(t))
    doc:query('#inhalt'):scroll(0)
end

local function streifen()
    local w, t = D.wunsch(), {}
    if D.wunsch_leer() then return nil end
    if w.spielweise then
        local n = w.spielweise
        for _, x in ipairs(D.angebot and D.angebot.weisen or {}) do if x.id == n then n = x.name[D.sprache()] break end end
        t[1] = T('v_weise', D.kurz(n, 40))
    end
    for _, l in ipairs{'einbauen', 'aktualisieren', 'an', 'aus'} do
        local n = {}
        for id in pairs(w[l]) do n[#n + 1] = D.kurz(D.name(id), 32) end
        table.sort(n)
        for _, x in ipairs(n) do t[#t + 1] = T('v_' .. l, x) end
    end
    local s, k = '', 0
    for i, x in ipairs(t) do
        local neu = s == '' and x or s .. ', ' .. x
        if i > 1 and #neu > 76 then break end
        s, k = neu, i
    end
    if k < #t then s = s .. ' ' .. T('v_mehr', #t - k) end
    return s
end

local function listenseite()
    local t = {'<div class="links"><div class="werkzeug"><div class="suchfeld"><input type="text" class="field" id="suche" maxlength="40" value="', sicher(F.suche), '"/><div class="leer" id="suchwort">', F.suche == '' and sicher(T('suchen')) or '', '</div></div>'}
    if F.reiter == 'meine' then
        local z = {alle = #zeilen, an = 0, probleme = 0, neu = 0}
        for _, m in ipairs(zeilen) do if m.an then z.an = z.an + 1 end if m.problem then z.probleme = z.probleme + 1 end if m.neu or m.update then z.neu = z.neu + 1 end end
        for _, f in ipairs{'alle', 'an', 'probleme', 'neu'} do t[#t + 1] = ('<button class="filter%s" id="f_%s" data-no-padkey="">%s %d</button>'):format(F.filter == f and ' on' or '', f, sicher(T(f)), z[f]) end
    else
        local n = 0
        for _, m in ipairs(zeilen) do if m.update and not D.wunsch().aktualisieren[m.id] then n = n + 1 end end
        if n > 1 then t[#t + 1] = '<button class="game-button alleupd" id="alleupd" data-no-padkey="">' .. sicher(T('alle_updates')) .. '</button>' end
    end
    t[#t + 1] = '</div><div id="liste" data-nav-scroll=""></div></div><div class="rechts"><div id="inhalt" data-nav-scroll=""></div><div id="knoepfe"></div></div>'
    return table.concat(t)
end

local karten = {}
local function kartenseite()
    local L, t, eigen = D.sprache(), {'<div class="wsatz">', sicher(T('weisen_satz')), '</div><div id="karten" data-nav-scroll="">'}, 0
    karten = D.weisen()
    for i, k in ipairs(karten) do
        local w, vor = k.w, D.wunsch().spielweise == k.w.id
        local b = BILD[w.id:match('^fest%-(.+)$') or '']
        if not b then eigen = eigen + 1 b = EIGEN[(eigen - 1) % #EIGEN + 1] end
        local jetzt = k.anders == 0
        local zahl = k.zahl == 0 and T('w_ohne') or k.zahl == 1 and T('w_zahl1') or T('w_zahl', k.zahl)
        if not jetzt then zahl = zahl .. ', ' .. T('w_anders', k.anders) end
        if #w.fehlt > 0 then zahl = zahl .. ', ' .. (#w.fehlt == 1 and T('w_fehlt1') or T('w_fehlt', #w.fehlt)) end
        t[#t + 1] = ('<button class="karte%s%s" id="w%d" data-no-padkey=""><div class="kbild" style="decorator: image(&quot;gear:texture/%s.TGA&quot; cover center %s);"></div><div class="kschrift"><div class="kn">%s</div><div class="kt">%s</div><div class="kz">%s</div><div class="ka">%s</div></div></button>'):format(
            vor and ' vor' or '', jetzt and not vor and ' jetzt' or '', i, b[1], b[2], sicher(D.kurz(w.name[L], 26)), sicher(D.kurz(w.text[L], 105)), sicher(zahl), sicher(T(vor and 'w_vor' or jetzt and 'w_jetzt' or w.aktiv and 'w_zurueck' or 'w_vormerken')))
    end
    t[#t + 1] = '</div>'
    return table.concat(t)
end

local function ohne_zentrale()
    local k = D.angebot_kaputt
    local t = {'<div class="ohne"><div class="ot">', sicher(T(k and 'ohne_kaputt' or 'ohne_titel')), '</div><div class="os">', sicher(T(k and 'ohne_kaputt_satz' or 'ohne_satz')), '</div>'}
    for i = 1, 3 do t[#t + 1] = '<div class="op"><div class="punkt"></div>' .. sicher(T('ohne_' .. i)) .. '</div>' end
    t[#t + 1] = '<div class="oe">' .. sicher(T('ohne_ende')) .. '</div></div>'
    return table.concat(t)
end

local function grundtext()
    local a = D.angebot
    if F.reiter ~= 'meine' and a then
        if os.time() - a.zeit > 14 * 86400 then return T('alt', D.datum(a.zeit)) end
        return T('stand_von', D.datum(a.zeit))
    end
    return F.reiter == 'meine' and T('grundhilfe') or ''
end

local function daten_holen() zeilen = F.reiter == 'meine' and D.meine() or F.reiter == 'entdecken' and D.entdecken() or {} end
local function abdruck()
    local t = {}
    for _, m in ipairs(gear.mods.list()) do t[#t + 1] = m.id .. m.state .. m.errors .. tostring(m.enabled) end
    return table.concat(t, ' ')
end

local function vorgemerktes()
    local s = streifen()
    doc:class('.mitte', 'kuerzer', s ~= nil)
    doc:style('.streifen', 'display', s and 'flex' or 'none')
    if s then doc:text('#was', s) end
end

function F.zeige(text, ruhig)
    if not doc then return end
    doc:class('#erklaerung', 'ruhig', ruhig == true)
    doc:text('#erklaerung', D.kurz(text, 190))
end

function F.neu()
    if not F.offen then return end
    daten_holen()
    fuss_grund = grundtext()
    for _, r in ipairs{'meine', 'weisen', 'entdecken'} do doc:class('#r_' .. r, 'on', r == F.reiter) end
    if F.reiter ~= 'meine' and not D.angebot then doc:html('.mitte', ohne_zentrale())
    elseif F.reiter == 'weisen' then
        local alt = doc:query('#karten')
        local oben = alt and alt:scroll()
        doc:html('.mitte', kartenseite())
        if oben then doc:query('#karten'):scroll(oben) end
    else doc:html('.mitte', listenseite()) fuelle_liste() fuelle_rechts() end
    vorgemerktes()
    F.zeige(fuss_grund, true)
end
local function auffrischen() daten_holen() fuelle_liste() fuelle_rechts() vorgemerktes() end

local function reiter(r)
    if F.reiter == r then return end
    F.reiter, F.suche, F.filter = r, '', 'alle'
    F.neu()
end

local function waehlen(id)
    F.wahl[F.reiter] = id
    for i, m in ipairs(sichtbar) do doc:class('#z' .. i, 'gewaehlt', m.id == id) end
    fuelle_rechts()
end
local function vormerken(liste, id, ja)
    if not D.vormerken(liste, id, ja) then F.zeige(T('speichern_fehler')) end
end

function F.oeffnen(nach_aussen)
    if F.offen then return true end
    D.angebot_lesen()
    D.aufraeumen()
    local kopf = {aktiv = 'mods', sprache = D.sprache()}
    gear.emit('ancaria.kopf', kopf)
    local err
    doc, err = ui.rml and ui.rml.load_string(table.concat{'<rml><head><style>', STIL, kopf.stil or '', '</style></head><body><div id="fenster" class="thick-frame bg-fill-settings"><div class="grund"></div><div class="kopf">', kopf.rml or sicher(T('titel')),
        '</div><div class="tabbar"><a class="link tab" id="r_meine">', sicher(T('meine')), '</a><a class="link tab" id="r_weisen">', sicher(T('weisen')), '</a><a class="link tab" id="r_entdecken">', sicher(T('entdecken')),
        '</a></div><div class="mitte"></div><div class="streifen"><div class="titel">', sicher(T('vorgemerkt')), ':</div><div class="was" id="was"></div><button class="filter" id="streichen" data-no-padkey="">', sicher(T('alles_streichen')),
        '</button></div><div class="fuss"><div id="erklaerung"></div><button class="game-button" id="zu">', sicher(T('schliessen')), '</button></div></div></body></rml>'}, {dp = true})
    if not doc then print('Fenster nicht geladen: ' .. tostring(err)) return false end
    F.offen, stand_alt = true, abdruck()
    F.neu()
    local function hilfe(sel, f)
        for _, art in ipairs{'mouseover', 'focus'} do doc:on(sel, art, function(ev) local s = type(f) == 'function' and f(ev) or type(f) == 'string' and T(f) if s then F.zeige(s) end end) end
        doc:on(sel, 'mouseout', function() F.zeige(fuss_grund or '', true) end)
    end
    local function nr(ev) return tonumber((ev.current or ''):match('(%d+)$') or 0) end
    local w = D.wunsch
    hilfe('.zeile', function(ev) local m = sichtbar[nr(ev)] return m and (m.text ~= '' and m.text or m.name) end)
    for _, r in ipairs{'meine', 'weisen', 'entdecken'} do hilfe('#r_' .. r, r .. '_hilfe') doc:on('#r_' .. r, 'click', function() reiter(r) end) end
    for _, f in ipairs{'alle', 'an', 'probleme', 'neu'} do
        hilfe('#f_' .. f, f .. '_hilfe')
        doc:on('#f_' .. f, 'click', function() F.filter = f for _, x in ipairs{'alle', 'an', 'probleme', 'neu'} do doc:class('#f_' .. x, 'on', x == f) end fuelle_liste() fuelle_rechts() end)
    end
    hilfe('#suche', 'suche_hilfe') hilfe('#zu', 'schliessen_hilfe') hilfe('#einstellungen', 'einstellungen_hilfe') hilfe('#tasten', 'tasten_hilfe') hilfe('#jetzt', 'jetzt_hilfe') hilfe('#alleupd', 'alle_updates_hilfe')
    hilfe('#streichen', 'alles_streichen_hilfe') hilfe('#was', 'streifen_hilfe')
    local function gewaehlt() return eintrag(F.wahl[F.reiter]) end
    hilfe('#spaeter', function() local m = gewaehlt() return m and T(w()[m.an and 'aus' or 'an'][m.id] and 'streichen_hilfe' or 'spaeter_hilfe') end)
    hilfe('#update', function() local m = gewaehlt() return m and T(w().aktualisieren[m.id] and 'streichen_hilfe' or 'aktualisieren_hilfe') end)
    hilfe('#holen', function() local m = gewaehlt() local l = m and (m.update and 'aktualisieren' or 'einbauen') return m and T(w()[l][m.id] and 'streichen_hilfe' or l .. '_hilfe') end)
    hilfe('.karte', function(ev) local k = karten[nr(ev)] return k and k.w.text[D.sprache()] .. (not k.fenster and ' ' .. T('w_fenster_weg') or '') end)

    doc:on('.zeile', 'click', function(ev) local m = sichtbar[nr(ev)] if m then waehlen(m.id) end end)
    doc:on('#suche', 'change', function(ev)
        F.suche = (ev.params and ev.params.value or doc:value('#suche') or ''):match('^%s*(.-)%s*$')
        doc:text('#suchwort', (doc:value('#suche') or '') == '' and T('suchen') or '')
        fuelle_liste() fuelle_rechts()
    end)
    doc:on('#einstellungen', 'click', function() local m = gewaehlt() if m then nach_aussen(m.seite, m.id) end end)
    doc:on('#tasten', 'click', function() local m = gewaehlt() if m then nach_aussen('keys', m.id) end end)
    doc:on('#jetzt', 'click', function() local m = gewaehlt() if m then nach_aussen('liste', m.id) end end)
    doc:on('#spaeter', 'click', function() local m = gewaehlt() if m then local l = m.an and 'aus' or 'an' vormerken(l, m.id, not w()[l][m.id]) auffrischen() end end)
    doc:on('#update', 'click', function() local m = gewaehlt() if m then vormerken('aktualisieren', m.id, not w().aktualisieren[m.id]) auffrischen() end end)
    doc:on('#holen', 'click', function() local m = gewaehlt() if m then local l = m.update and 'aktualisieren' or 'einbauen' vormerken(l, m.id, not w()[l][m.id]) auffrischen() end end)
    doc:on('#alleupd', 'click', function() for _, m in ipairs(zeilen) do if m.update then vormerken('aktualisieren', m.id, true) end end F.neu() end)
    doc:on('.karte', 'click', function(ev)
        local k = karten[nr(ev)]
        if not k then return end
        local vor = w().spielweise == k.w.id
        if vor or k.anders > 0 then vormerken('spielweise', k.w.id, not vor) F.neu() end
    end)
    doc:on('#streichen', 'click', function() D.alles_streichen() F.neu() end)
    doc:on('#zu', 'click', F.schliessen)
    doc:on('.kopfreiter', 'click', function(ev) local e = kopf.ziele and kopf.ziele[ev.current or ''] if e then F.schliessen() gear.emit(e, {}) end end)
    return true
end

function F.schliessen()
    if not F.offen then return end
    for id in pairs(angesehen) do D.gelesen(id) end
    angesehen = {}
    F.suche, F.filter = '', 'alle'
    F.offen = false
    if doc then doc:close() doc = nil end
    if F.zu then F.zu() end
end

local geprueft = 0
function F.zeichnen()
    doc:draw({layer = 'top', modal = true})
    if not F.offen or gear.time() - geprueft < 1 then return end
    geprueft = gear.time()
    local a = abdruck()
    if a ~= stand_alt then stand_alt = a if F.reiter == 'weisen' then F.neu() elseif F.reiter == 'meine' or D.angebot then auffrischen() end end
end

return F
