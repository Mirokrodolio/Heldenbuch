local K, X = require 'kern', require 'worte'
local ui, guard, esc = gear.ui, gear.guard, gear.kit.esc
local F = {offen = false}
local doc, L, gewaehlt, zuletzt
local TITEL = {'GL_1_L_TITEL', 'GL_2_L_TITEL', 'GL_3_L_TITEL', 'GL_4_L_TITEL', 'GL_5_L_TITEL', 'GL_6_L_TITEL'}

local function worte() return X[K.sprache() or 'de'] end
F.worte = worte
local function name(i) return (K.text(TITEL[i]):gsub('%s*%(%d/%d%)$', '')) end

function F.ziel(s)
    if not s.kapitel then return L.ende end
    if not s.laeuft then return L.neu[s.kapitel] end
    local z = s.ziel
    if s.kapitel == 4 and (s.lied >= 4 or not s.kantor) then z = 17 end
    return (L.ziel[s.kapitel][z] or L.neu[s.kapitel]):format(math.min(4, s.woelfe))
end
local function geschichte(i, s)
    local z = {}
    local function dazu(n) z[#z + 1] = '<p>' .. esc(K.text(n)) .. '</p>' end
    local fertig = i <= s.fertig
    if not fertig and i ~= s.kapitel then return '<p class="matt">' .. esc(L.noch) .. '</p>' end
    if not fertig and not s.laeuft then return '<p>' .. esc(i == 1 and L.start or L.neu[i]) .. '</p>' end
    dazu('GL_' .. i .. '_L_START')
    if i == 1 and (fertig or s.ziel == 3) then dazu('GL_1_L_TUCH') end
    if i == 2 and s.gnade > 0 then dazu(s.gnade == 1 and 'GL_2_L_GNADE' or 'GL_2_L_WACHE') end
    if i == 3 and (fertig or s.woelfe >= 4) then dazu('GL_3_L_ALLE') end
    if i == 4 and not fertig and s.kantor then dazu(s.lied >= 4 and 'GL_4_L_GELOEST' or 'GL_4_L_RAETSEL') end
    if i == 5 and not fertig and s.ziel == 1 then dazu('GL_5_L_TOT') end
    if i == 6 and not fertig and s.ziel == 1 then dazu('GL_6_L_HAENGT') end
    if fertig then dazu(i == 6 and ('GL_6_L_' .. (({'PIP', 'MAGDA', 'SCHNODDER'})[s.laeuter] or 'PIP')) or ('GL_' .. i .. '_L_ENDE')) end
    return table.concat(z)
end

local function male()
    local s = not K.verdraengt() and K.stand() or nil
    doc:text('#titel', L.titel); doc:text('#schliessen', L.schliessen); doc:text('#reisen', L.reisen)
    doc:class('#glocke', 'leer', not s)
    if not s then
        doc:html('#text', '<p>' .. esc(K.verdraengt() and L.verdraengt:format(K.verdraengt()) or gear.mp and gear.mp.active and gear.mp.active() and L.aus_mehrspieler or L.aus_kampagne) .. '</p>')
        doc:html('#liste', ''); doc:text('#kopf', ''); doc:html('#ziel', ''); doc:text('#hinweis', L.h_schliessen)
        return
    end
    local i = gewaehlt or s.kapitel or K.ANZAHL
    local t = {}
    for n = 1, K.ANZAHL do
        local art = n <= s.fertig and 'fertig' or n == s.kapitel and (s.laeuft and 'laeuft' or 'offen') or 'spaeter'
        local bild = ({fertig = 'check', laeuft = 'play-arrow', offen = 'play-arrow'})[art]
        t[#t + 1] = ('<button id="kap-%d" class="kap %s%s"><span class="zeichen">%s</span><span class="kname">%s</span><span class="kart">%s</span></button>'):format(n, art, n == i and ' an' or '',
            bild and ('<span class="icon icon-' .. bild .. '"></span>') or tostring(n), esc(name(n)), esc(L[art]))
    end
    doc:html('#liste', table.concat(t))
    doc:text('#kopf', name(i))
    doc:html('#text', geschichte(i, s))
    doc:html('#ziel', '<span class="gold">' .. esc(s.kapitel and L.jetzt or '') .. '</span> ' .. esc(F.ziel(s)))
    doc:class('#reisen', 'weg', not s.kapitel or not gear.settings.get('reisen'))
end

function F.oeffnen()
    if F.offen or F.gesperrt or not gear.world.hero() then return end
    F.offen, gewaehlt, zuletzt, F.meldung = true, nil, nil, nil
end
function F.schliessen()
    F.offen = false
    if doc then doc:close(); doc = nil end
end
local gefangen
function F.tasten(sofort)
    if F.offen then gefangen = true; ui.capture_keys(true)
    elseif gefangen and (sofort or not ui.key_down('escape')) then gefangen = nil; ui.capture_keys(false) end
end
function F.umschalten() if F.offen then F.schliessen() else F.oeffnen() end end

function F.klick(id)
    if id == 'zu' or id == 'schliessen' then return F.schliessen() end
    if id == 'reisen' then
        local ok, warum = K.reise()
        if ok then return F.schliessen() end
        F.meldung = L['n_' .. warum] or L.n_ging
        doc:html('#hinweis', '<span class="rot">' .. esc(F.meldung) .. '</span>')
        return
    end
    local n = id:match('^kap%-(%d)$')
    if n then gewaehlt, zuletzt = tonumber(n), nil end
end
local function hinweis(id)
    local n = id:match('^kap%-(%d)$')
    doc:text('#hinweis', n and L.h_kapitel:format(tonumber(n)) or id == 'zu' and L.h_schliessen or L['h_' .. id] or L.h_leer)
end
local function lade()
    local fehler
    doc, fehler = ui.rml.load('ui/glocke.rml', {dp = true})
    if not doc then print('Fenster: ' .. tostring(fehler)); F.offen = false return end
    doc:on('button', 'click', guard('glocke.klick', function(e) F.klick(e.current) end))
    doc:on('button', 'mouseover', guard('glocke.hinweis', function(e) hinweis(e.current) end))
    doc:text('#hinweis', L.h_leer)
end
function F.zeichne()
    if not F.offen then return end
    local mods = {}; gear.emit('mods.query', mods)
    if mods.open then return F.schliessen() end
    L = worte()
    if not doc then lade(); if not doc then return end end
    if ui.key_pressed('escape') or ui.back_pressed() then return F.schliessen() end
    local s = K.stand()
    local bild = table.concat({tostring(gewaehlt), K.sprache() or '', s and gear.json.encode(s) or 'aus', tostring(gear.settings.get('reisen'))}, '/')
    if bild ~= zuletzt then zuletzt = bild; male(); if not doc then return end end
    doc:draw({layer = 'top', modal = true})
end
return F
