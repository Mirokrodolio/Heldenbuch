local X, E, M = require('texte'), require('erzaehler'), require('mitschrift')
local N = require('namen')
local L = X.L
local A = {DATEI = 'chronik-daten.txt', dauer = 0}
local ANFANG = 'CHRONIKEN = window.CHRONIKEN || {};'

function A.paare(z)
    local d = M.daten()
    local t = {
        {L.z_stufe, (d.anfangsstufe or d.stufe) == d.stufe and tostring(d.stufe) or L.z_von_bis:format(d.stufe or 0, d.anfangsstufe or 0)},
        {L.z_seit, X.datum(d.beginn or 0)},
        {L.z_zeit, X.dauer(d.zeit)},
        {L.z_tage, E.zahl(d.tag)},
        {L.z_gesamt, E.zahl(d.gesamt)},
        {L.z_arten, E.zahl(#z.arten)},
    }
    local bosse = 0
    for _, n in pairs(d.bosse) do bosse = bosse + n end
    t[#t + 1] = {L.z_bosse, E.zahl(bosse)}
    t[#t + 1] = {L.z_tod, E.zahl(d.tode)}
    t[#t + 1] = {L.z_orte, L.z_von:format(z.orte, #M.orte)}
    t[#t + 1] = {L.z_regionen, L.z_von:format(z.regionen, 9)}
    t[#t + 1] = {L.z_tiefen, E.zahl(z.tiefen)}
    t[#t + 1] = {L.z_quests, E.zahl(z.quests)}
    t[#t + 1] = {L.z_funde, E.zahl(z.funde)}
    t[#t + 1] = {L.z_weg, L.z_felder:format(E.zahl(d.schritte))}
    t[#t + 1] = {L.z_gold, E.zahl(d.gold)}
    return t
end

local function daten()
    local d, b = M.daten(), E.buch()
    if not b then return nil end
    local z = E.zahlen()
    local r = {sprache = N.sprache(), titel = b.titel, held = d.name, klasse = X.klasse(d.klasse), stand = os.time(), datum = X.datum(os.time()),
        kapitel = {}, schluss = b.schluss, zahlen = A.paare(z), arten = {}, familien = {}, tode = {}, weg = d.weg, orte = {}, stationen = {},
        worte = {zahlen = L.zahlen, reise = L.reise, siege = L.z_siege, familien = L.z_familien, tode = L.z_tode, stationen = L.stationen, inhalt = L.inhalt}}
    for i, k in ipairs(b.kapitel) do r.kapitel[i] = {nr = E.kapitelzeile(k.nr), name = k.name, unter = k.unter, absaetze = k.absaetze} end
    for i = 1, math.min(15, #z.arten) do r.arten[i] = z.arten[i] end
    for i, f in ipairs(z.familien) do r.familien[i] = {X.gruppe(f[1]), f[2]} end
    for i = 1, math.min(8, #z.tode) do r.tode[i] = z.tode[i] end
    for i, o in ipairs(M.orte) do r.orte[i] = {E.ort(o[3]) or o[3], o[1], o[2]} end
    for i, s in ipairs(E.stationen()) do r.stationen[i] = {s[2], s[3], s[4], s[5] < 5 and L.sofort or L.nach:format(X.dauer(s[5]))} end
    return r
end

function A.schreibe()
    local t0 = gear.time()
    local r = daten()
    if not r then return false, 'leer' end
    local kopf = 'CHRONIKEN[' .. gear.json.encode(r.held .. '|' .. (M.daten().klasse or '')) .. '] = '
    local zeilen = {}
    for zeile in (gear.read(A.DATEI) or ''):gmatch('[^\r\n]+') do
        if zeile:sub(1, 10) == 'CHRONIKEN[' and zeile:sub(1, #kopf) ~= kopf then zeilen[#zeilen + 1] = zeile end
    end
    while #zeilen > 19 do table.remove(zeilen, 1) end
    zeilen[#zeilen + 1] = kopf .. gear.json.encode(r) .. ';'
    local ok, fehler = gear.save(A.DATEI, ANFANG .. '\n' .. table.concat(zeilen, '\n') .. '\n')
    A.dauer = (gear.time() - t0) * 1000
    if not ok then gear.log('Chronik: ' .. tostring(fehler)); return false, fehler end
    return true
end

return A
