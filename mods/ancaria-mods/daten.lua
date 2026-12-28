local NAMEN, TEXTE = require('namen'), require('texte')
local S = gear.settings
local M = {gruppen = {'werkstatt', 'bequem', 'spiel', 'regeln', 'netz', 'modder', 'sonst'}}
local GRUPPEN = {
    de = {werkstatt = 'Ancaria-Werkstatt', bequem = 'Bequemer spielen', spiel = 'Neues im Spiel', regeln = 'Regeln ändern', netz = 'Für das Netzspiel', modder = 'Für Modder', sonst = 'Sonstige'},
    en = {werkstatt = 'Ancaria-Werkstatt', bequem = 'Comfort', spiel = 'New things to do', regeln = 'Change the rules', netz = 'For network games', modder = 'For modders', sonst = 'Other'},
}
local TAG = 86400

local erkannt
function M.sprache()
    local s = S.get('sprache')
    if s == 'de' or s == 'en' then return s end
    if not erkannt then
        local t = gear.data.object_types
        local id = t and t:find('ORC_WARRIOR.GRN')
        if not id then return 'en' end
        erkannt = t:display_name(id) == 'Orkkrieger' and 'de' or 'en'
    end
    return erkannt
end
function M.T(k, ...)
    local s = TEXTE[M.sprache()][k] or k
    return select('#', ...) > 0 and s:format(...) or s
end
local T = M.T
function M.gruppe(g) return GRUPPEN[M.sprache()][g] or GRUPPEN[M.sprache()].sonst end
function M.datum(t) return os.date(M.sprache() == 'de' and '%d.%m.%Y, %H:%M' or '%Y-%m-%d, %H:%M', t) end

function M.kurz(s, zeichen)
    local ende, n = #s + 1, 0
    for i = 1, #s do
        local b = s:byte(i)
        if b < 0x80 or b >= 0xC0 then n = n + 1 if n > zeichen then ende = i break end end
    end
    if ende > #s then return s end
    local t = s:sub(1, ende - 1)
    local w = t:match('^(.+)%s%S*$')
    return ((w and #w > #t * 0.6 and w or t):gsub('[%s,;:%.%-]+$', '')) .. ' …'
end
local FALTEN = {['Ä'] = 'a', ['ä'] = 'a', ['Ö'] = 'o', ['ö'] = 'o', ['Ü'] = 'u', ['ü'] = 'u', ['ß'] = 'ss'}
function M.falten(s) return (s:gsub('\195[\128-\191]', FALTEN):lower()) end

function M.vergleiche(a, b)
    local function teile(s) local t = {} for x in tostring(s or ''):gsub('^[vV](%d)', '%1'):gmatch('[^%.%-_%+ ]+') do t[#t + 1] = x end return t end
    local x, y = teile(a), teile(b)
    for i = 1, math.max(#x, #y) do
        local p, q = x[i] or '0', y[i] or '0'
        local pn, qn = p:match('^%d+$') and tonumber(p), q:match('^%d+$') and tonumber(q)
        if pn and qn then if pn ~= qn then return pn < qn and -1 or 1 end
        elseif pn then return 1 elseif qn then return -1
        elseif p ~= q then return p < q and -1 or 1 end
    end
    return 0
end

local function id_gut(s) return type(s) == 'string' and #s <= 64 and s:match('^[%w_%-]+$') ~= nil end
local function wort(s, max)
    if type(s) ~= 'string' then return nil end
    s = s:gsub('[%z\1-\8\11-\31]', ''):match('^%s*(.-)%s*$')
    return s ~= '' and M.kurz(s, max) or nil
end
local function beide(t, max)
    if type(t) == 'string' then t = {de = t, en = t} end
    if type(t) ~= 'table' then return nil end
    local de, en = wort(t.de, max), wort(t.en, max)
    if not (de or en) then return nil end
    return {de = de or en, en = en or de}
end
local function ids(t, max)
    local r, da = {}, {}
    if type(t) == 'table' then for i = 1, math.min(#t, max) do if id_gut(t[i]) and not da[t[i]] then da[t[i]] = true r[#r + 1] = t[i] end end end
    return r
end

M.angebot, M.angebot_kaputt = nil, false
local roh_alt
function M.angebot_lesen()
    local text = gear.read('angebot.json')
    if text == roh_alt then return M.angebot end
    roh_alt, M.angebot, M.angebot_kaputt = text, nil, false
    if not text then return nil end
    M.angebot_kaputt = true
    if #text > 4 * 1024 * 1024 then return nil end
    local ok, d = pcall(gear.json.decode, text)
    if not ok or type(d) ~= 'table' or d.art ~= 'ancaria-angebot' or d.version ~= 1 or type(d.zeit) ~= 'number' or type(d.mods) ~= 'table' then return nil end
    local a = {zeit = math.floor(math.max(0, math.min(d.zeit, 32503680000))), mods = {}, liste = {}, weisen = {}}
    for i = 1, math.min(#d.mods, 500) do
        local m = d.mods[i]
        if type(m) == 'table' and id_gut(m.id) and not a.mods[m.id] then
            local e = {id = m.id, name = beide(m.name, 80) or {de = m.id, en = m.id}, text = beide(m.text, 600) or {de = '', en = ''}, gruppe = GRUPPEN.de[m.gruppe] and m.gruppe or 'sonst',
                autor = wort(m.autor, 80), da = m.da == true, version = wort(m.version, 40), neu = wort(m.neu, 40), neues = wort(m.neues, 1500), braucht = ids(m.braucht, 20), kaputt = m.kaputt == true}
            a.mods[e.id], a.liste[#a.liste + 1] = e, e
        end
    end
    if type(d.spielweisen) == 'table' then
        for i = 1, math.min(#d.spielweisen, 60) do
            local w = d.spielweisen[i]
            local name = type(w) == 'table' and beide(w.name, 80)
            if name and id_gut(w.id) then
                a.weisen[#a.weisen + 1] = {id = w.id, name = name, text = beide(w.text, 300) or {de = TEXTE.de.w_eigen, en = TEXTE.en.w_eigen}, fest = w.fest == true, aktiv = w.aktiv == true, mods = ids(w.mods, 500), fehlt = ids(w.fehlt, 100)}
            end
        end
    end
    local e = d.ergebnis
    if type(e) == 'table' and type(e.zeit) == 'number' and beide(e.text, 600) then a.ergebnis = {zeit = e.zeit, gut = e.gut == true, text = beide(e.text, 600)} end
    M.angebot, M.angebot_kaputt = a, false
    return a
end

local merk
local function merken() return gear.store.save('stand.json', merk) end
function M.stand()
    if merk then return merk end
    merk = gear.store.load('stand.json', {})
    local erstes = type(merk.gesehen) ~= 'table'
    if erstes then merk.gesehen = {} end
    if type(merk.neu) ~= 'table' then merk.neu = {} end
    merk.frisch = {}
    for _, m in ipairs(gear.mods.list()) do
        local alt = merk.gesehen[m.id]
        if not m.builtin and alt ~= m.version then
            if type(alt) == 'string' and M.vergleiche(m.version, alt) > 0 then
                local vor = merk.neu[m.id]
                merk.neu[m.id] = {von = type(vor) == 'table' and vor.von or alt}
                merk.frisch[#merk.frisch + 1] = m.id
            elseif alt == nil and not erstes then merk.neu[m.id] = {} end
            merk.gesehen[m.id] = m.version
        end
    end
    merken()
    return merk
end
function M.gelesen(id) if M.stand().neu[id] then merk.neu[id] = nil merken() end end
function M.gemeldet(was, wert) if M.stand()[was] == wert then return true end merk[was] = wert merken() return false end

local LISTEN = {'einbauen', 'aktualisieren', 'an', 'aus'}
local wunsch
function M.wunsch()
    if wunsch then return wunsch end
    wunsch = {einbauen = {}, aktualisieren = {}, an = {}, aus = {}}
    local d = gear.store.load('wunsch.json', nil)
    if type(d) == 'table' and d.art == 'ancaria-wunsch' and type(d.zeit) == 'number' and math.abs(os.time() - d.zeit) < 14 * TAG then
        for _, l in ipairs(LISTEN) do for _, id in ipairs(ids(d[l], 100)) do wunsch[l][id] = true end end
        if id_gut(d.spielweise) then wunsch.spielweise = d.spielweise end
    end
    return wunsch
end
function M.wunsch_leer()
    local w = M.wunsch()
    if w.spielweise then return false end
    for _, l in ipairs(LISTEN) do if next(w[l]) then return false end end
    return true
end
local function schreiben()
    local d = {art = 'ancaria-wunsch', version = 1, zeit = os.time(), spielweise = wunsch.spielweise}
    for _, l in ipairs(LISTEN) do
        local t = {}
        for id in pairs(wunsch[l]) do t[#t + 1] = id end
        table.sort(t)
        if #t > 0 then d[l] = t end
    end
    return gear.store.save('wunsch.json', d)
end
function M.vormerken(liste, id, ja)
    local w = M.wunsch()
    if liste == 'spielweise' then w.spielweise = ja and id or nil
    else
        w[liste][id] = ja and true or nil
        if ja and liste == 'an' then w.aus[id] = nil elseif ja and liste == 'aus' then w.an[id] = nil end
    end
    return schreiben()
end
function M.alles_streichen() wunsch = {einbauen = {}, aktualisieren = {}, an = {}, aus = {}} return schreiben() end
function M.aufraeumen()
    local w, a, etwas = M.wunsch(), M.angebot, false
    if M.wunsch_leer() then return end
    local function weg(l, id) w[l][id] = nil etwas = true end
    for id in pairs(w.einbauen) do if gear.mods.get(id) or a and not (a.mods[id] and a.mods[id].neu) then weg('einbauen', id) end end
    for id in pairs(w.aktualisieren) do local m, x = gear.mods.get(id), a and a.mods[id] if not m or a and not (x and x.neu and M.vergleiche(x.neu, m.version) > 0) then weg('aktualisieren', id) end end
    if not w.spielweise then
        for id in pairs(w.an) do local m = gear.mods.get(id) if not m or m.enabled then weg('an', id) end end
        for id in pairs(w.aus) do local m = gear.mods.get(id) if not m or not m.enabled then weg('aus', id) end end
    end
    if a and w.spielweise then
        local da = false
        for _, x in ipairs(a.weisen) do da = da or x.id == w.spielweise end
        if not da then w.spielweise = nil etwas = true end
    end
    if etwas then schreiben() end
end

local function halb(id, s)
    if id:sub(1, 8) ~= 'ancaria-' then return s end
    local a, b = s:match('^(.-) / (.+)$')
    return a and (M.sprache() == 'de' and a or b) or s
end
function M.name(id)
    local L = M.sprache()
    if NAMEN[id] then return NAMEN[id][L][1] end
    local m = gear.mods.get(id)
    if m then return M.kurz(halb(id, m.name), 80) end
    local a = M.angebot and M.angebot.mods[id]
    return a and a.name[L] or id
end

local test = {}
function M.versteckt(id) return id:match('%-test$') or id:match('_selftest$') or test[id] end

local overlay = {}
local function neustart(id)
    if overlay[id] == nil then
        overlay[id] = false
        for _, f in ipairs(gear.mods.files(id, '') or {}) do if f:lower() == 'overlay.txt' then overlay[id] = true end end
    end
    return overlay[id]
end

local function zustand(m)
    if m.state == 'on' then
        if m.errors > 0 then return 'warn', T('z_fehler_an'), m.errors == 1 and T('g_fehler_an1') or T('g_fehler_an', m.errors), T('technik_log') end
        return 'gut', T('z_an')
    elseif m.state == 'error' then
        if m.reason then return 'rot', T('z_kaputt'), T('g_kaputt'), T('technik', M.kurz(tostring(m.reason):match('^[^\r\n]*'), 220)) end
        if m.errors >= 10 then return 'rot', T('z_ab'), T('g_ab'), T('technik_log') end
        return 'rot', T('z_kaputt'), T('g_kaputt'), T('technik_log')
    elseif m.state == 'blocked' then
        local r = tostring(m.reason or '')
        local wer = r:match('requires ([%w_%-]+)')
        return 'warn', T('z_wartet'), wer and T(r:find('not installed', 1, true) and 'g_fehlt' or 'g_ist_aus', M.name(wer)) or nil, not wer and T('technik', M.kurz(r, 220)) or nil
    elseif m.state == 'pending' then return 'gut', T('z_startet') end
    return 'aus', T('z_aus')
end

function M.meine()
    local L, l, neu, a = M.sprache(), {}, M.stand().neu, M.angebot
    for _, m in ipairs(gear.mods.list()) do
        if not m.builtin and not M.versteckt(m.id) then
            local n, x = NAMEN[m.id], a and a.mods[m.id]
            local farbe, kurz, grund, technik = zustand(m)
            local lang = halb(m.id, m.description)
            l[#l + 1] = {id = m.id, name = M.name(m.id), text = n and n[L][2] or lang, lang = n and m.id:sub(1, 8) ~= 'ancaria-' and lang ~= '' and lang or nil, gruppe = n and n.g or (m.id:sub(1, 8) == 'ancaria-' and 'werkstatt') or 'sonst',
                version = m.version, autor = m.author, an = m.enabled, farbe = farbe, zustand = kurz, grund = grund, technik = technik, problem = farbe == 'rot' or farbe == 'warn', neustart = neustart(m.id), braucht = m.requires,
                einstellungen = m.has_settings or m.has_page, tasten = m.has_keys, seite = m.has_settings and 'settings' or 'page', neu = neu[m.id], update = x and x.neu and M.vergleiche(x.neu, m.version) > 0 and x.neu or nil, neues = x and x.neues}
        end
    end
    if a then for _, x in ipairs(a.liste) do if x.kaputt and x.da and not gear.mods.get(x.id) then
        l[#l + 1] = {id = x.id, name = M.name(x.id), text = x.text[L], gruppe = x.gruppe, version = x.version or '', autor = x.autor or '', an = false, farbe = 'rot', zustand = T('z_unlesbar'), grund = T('g_unlesbar'), problem = true, unlesbar = true, braucht = {}}
    end end end
    return M.ordnen(l)
end
function M.entdecken()
    local L, l, a = M.sprache(), {}, M.angebot
    if not a then return l end
    for _, x in ipairs(a.liste) do
        local m = gear.mods.get(x.id)
        if x.neu and not M.versteckt(x.id) and (not m or M.vergleiche(x.neu, m.version) > 0) then
            local n = NAMEN[x.id]
            l[#l + 1] = {id = x.id, name = n and n[L][1] or x.name[L], text = n and n[L][2] or x.text[L], gruppe = m and 'updates' or n and n.g or x.gruppe, version = x.neu, alt = m and m.version, autor = x.autor or '', braucht = x.braucht, neues = x.neues,
                farbe = m and 'neu' or 'aus', zustand = m and T('bei_dir', m.version, x.neu) or T('noch_nicht'), update = m and x.neu or nil, holen = true}
        end
    end
    return M.ordnen(l)
end
function M.ordnen(l)
    local rang = {updates = 0}
    for i, g in ipairs(M.gruppen) do rang[g] = i end
    for _, m in ipairs(l) do m.sort = M.falten(m.name) m.such = M.falten(m.id .. ' ' .. m.name .. ' ' .. m.text .. ' ' .. (m.lang or '')) end
    table.sort(l, function(p, q)
        local a, b = rang[p.gruppe] or 99, rang[q.gruppe] or 99
        if a ~= b then return a < b end
        if p.sort ~= q.sort then return p.sort < q.sort end
        return p.id < q.id
    end)
    return l
end

function M.weisen()
    local l, an, n = {}, {}, 0
    if not M.angebot then return l end
    for _, m in ipairs(gear.mods.list()) do if m.enabled and not m.builtin and not M.versteckt(m.id) then an[m.id] = true n = n + 1 end end
    for _, w in ipairs(M.angebot.weisen) do
        local anders, gleich, fenster, zahl = 0, 0, false, 0
        for _, id in ipairs(w.mods) do if gear.mods.get(id) and not M.versteckt(id) then zahl = zahl + 1 if an[id] then gleich = gleich + 1 else anders = anders + 1 end end fenster = fenster or id == gear.mod.id end
        l[#l + 1] = {w = w, zahl = zahl, anders = anders + n - gleich, fenster = fenster}
    end
    return l
end

function M.zaehlen()
    local p, u = 0, 0
    for _, m in ipairs(M.meine()) do if m.problem then p = p + 1 end if m.update then u = u + 1 end end
    return p, u
end

local function putzen(s) return (s:gsub('%[([^%]]+)%]%([^%)]*%)', '%1'):gsub('%*%*', ''):gsub('`', ''):gsub('^%s+', ''):gsub('%s+$', '')) end
function M.aenderungen(id, von, bis)
    local v = {}
    for _, f in ipairs(gear.mods.files(id, 'changelog') or {}) do
        local x = f:match('^v(%d[%w%.%-]*)%.md$')
        if x and M.vergleiche(x, bis) <= 0 and (not von or M.vergleiche(x, von) > 0) then v[#v + 1] = x end
    end
    table.sort(v, function(a, b) return M.vergleiche(a, b) > 0 end)
    local l, zeichen = {}, 0
    for i = 1, math.min(#v, von and 8 or 1) do
        local text = gear.mods.read(id, 'changelog/v' .. v[i] .. '.md')
        if text and zeichen < 4000 then
            local e = {version = v[i], datum = text:match('%((%d%d%d%d%-%d%d%-%d%d)%)'), punkte = {}}
            for zeile in (text .. '\n'):gmatch('([^\r\n]*)\r?\n') do
                local p = zeile:match('^%s*[%-%*]%s+(.+)$')
                if p then e.punkte[#e.punkte + 1] = putzen(p)
                elseif #e.punkte > 0 and zeile:match('^%s+%S') then e.punkte[#e.punkte] = e.punkte[#e.punkte] .. ' ' .. putzen(zeile)
                elseif zeile:match('%S') and not zeile:match('^#') then e.punkte[#e.punkte + 1] = putzen(zeile) end
            end
            for k, p in ipairs(e.punkte) do e.punkte[k] = M.kurz(p, 420) zeichen = zeichen + #p end
            if #e.punkte > 0 then l[#l + 1] = e end
        end
    end
    return l
end

return M
