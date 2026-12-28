local N, M = require('namen'), require('mitschrift')
local E = {}

local SAETZE = {de = require('saetze_de'), en = require('saetze_en')}
local PRONOMEN = {
    de = {m = {er = 'er', ihn = 'ihn', ihm = 'ihm', sein = 'sein'}, w = {er = 'sie', ihn = 'sie', ihm = 'ihr', sein = 'ihr'}},
    en = {m = {er = 'he', ihn = 'him', ihm = 'him', sein = 'his'}, w = {er = 'she', ihn = 'her', ihm = 'her', sein = 'her'}},
}
local WEIBLICH = {seraphim = true, woodelf = true, vampiress = true, daemon = true}
local BESCHREIBEND = {CITY_END = true, CITY_TYR_HADDAR = true, CITY_KLOSTERFESTE_9 = true, CITY_KRAEHENFELS_10 = true, CITY_HOHENMUT_12_13_14 = true,
    CITY_OASE_24 = true, CITY_STERNENTAL_23 = true, CITY_DRAKENSCHANZE_21 = true}
local function beschreibend(k) return k:sub(1, 4) == 'LOC_' or BESCHREIBEND[k] == true end
E.beschreibend = beschreibend

function E.zahl(n)
    local s = tostring(math.floor(n or 0))
    local punkt = N.sprache() == 'en' and ',' or '.'
    while true do
        local neu, k = s:gsub('^(%d+)(%d%d%d)', '%1' .. punkt .. '%2')
        s = neu
        if k == 0 then return s end
    end
end
function E.ort(k) return k and N.text(k) or nil end
local function region(name) return N.text(name) or name end
E.region = region

local function gross(s)
    local a = s:sub(1, 1)
    if a:match('%l') then return a:upper() .. s:sub(2) end
    return s
end

local function reihe(t, und)
    if #t > 7 then
        local rest = #t - 6
        local kurz = {}
        for i = 1, 6 do kurz[i] = t[i] end
        return table.concat(kurz, ', ') .. und .. rest .. (N.sprache() == 'en' and ' more' or ' weitere')
    end
    if #t < 2 then return t[1] or '' end
    return table.concat(t, ', ', 1, #t - 1) .. und .. t[#t]
end

local function schreiber(d, sprache)
    local T = SAETZE[sprache]
    local w = {T = T, stand = {}, letzte_zeit = nil}
    local P = PRONOMEN[sprache][WEIBLICH[d.klasse] and 'w' or 'm']
    local start = 0
    for i = 1, #(d.name or '') do start = start + d.name:byte(i) end

    function w.zeit(m)
        if not m then return T.ohne_zeit end
        for _, z in ipairs(T.zeiten) do if m < z[1] then return z[2] end end
        return T.zeiten[#T.zeiten][2]
    end
    function w.bei(k)
        local name = k and E.ort(k)
        if not name then return T.bei_nichts end
        return ((beschreibend(k) and T.bei_name or T.bei):gsub('{O}', (name:gsub('%%', '%%%%'))))
    end

    function w.satz(art, e, werte)
        local vorrat = type(art) == 'table' and art or T[art]
        local st = w.stand[vorrat]
        if not st then
            st = {liste = {}, benutzt = {}, zahl = 0}
            for _, x in ipairs(vorrat) do
                local stern = x:sub(1, 1) == '*'
                if not stern or (d.anfangsstufe or 1) <= 2 then st.liste[#st.liste + 1] = stern and x:sub(2) or x end
            end
            st.n = start % #st.liste
            w.stand[vorrat] = st
        end
        vorrat = st.liste
        if st.zahl >= #vorrat then st.benutzt, st.zahl = {}, 0 end
        local zeit = w.zeit(e and e.m)
        local wahl, ersatz
        for i = 1, #vorrat do
            local k = (st.n + i) % #vorrat + 1
            if not st.benutzt[k] then
                ersatz = ersatz or k
                local mit_zeit = vorrat[k]:find('{[zZ]eit}')
                if not mit_zeit or zeit ~= w.letzte_zeit and e and e.m then wahl = k; break end
            end
        end
        wahl = wahl or ersatz
        st.benutzt[wahl], st.zahl, st.n = true, st.zahl + 1, wahl - 1
        local s = vorrat[wahl]
        if s:find('{[zZ]eit}') then w.letzte_zeit = zeit end
        local bei = w.bei(e and e.o)
        local v = {H = d.name, zeit = zeit, Zeit = gross(zeit), bei = bei, bei_klein = bei, Bei_klein = bei, Bei = gross(bei),
            er = P.er, ihn = P.ihn, ihm = P.ihm, sein = P.sein, Er = gross(P.er), K = T.klasse[d.klasse] or T.klasse.gladiator}
        for k, x in pairs(werte or {}) do v[k] = tostring(x) end
        return (s:gsub('{([%a_]+)}', function(k) return v[k] or '' end))
    end
    return w
end

local ANKER = {ort = true, region = true, tiefe = true, boss = true, tod = true, anfang = true}

local function kapitel_teilen(d)
    local k = {}
    for _, e in ipairs(d.eintraege) do
        local letztes = k[#k]
        local n = letztes and #letztes or 0
        if not letztes or e.a == 'region' and n >= 5 or e.a == 'ort' and n >= 11 or n >= 30 and ANKER[e.a] or n >= 45 then
            k[#k + 1] = {e}
        else
            letztes[n + 1] = e
        end
    end
    return k
end

local function szenen_teilen(ein)
    local s = {}
    for _, e in ipairs(ein) do
        local l = s[#s]
        if not l or ANKER[e.a] or #l >= 12 then s[#s + 1] = {e} else l[#l + 1] = e end
    end
    return s
end

local function dingname(typ)
    local n = gear.data.object_types:display_name(typ)
    return n and n ~= '' and gear.fmt.plain(n, true) or nil
end

local function absatz(w, d, szene, neu_im_kapitel)
    local T, t = w.T, {}
    local auf, zu = '„', '“'
    if T ~= SAETZE.de then auf, zu = '"', '"' end
    local e = szene[1]
    local function dazu(s) if s and s ~= '' then t[#t + 1] = s end end

    if e.a == 'anfang' then
        dazu(w.satz((e.s or 1) > 2 and 'anfang_alt' or 'anfang_jung', e, {n = e.s}))
    elseif e.a == 'ort' then
        local n = E.ort(e.o)
        if n then dazu(w.satz(beschreibend(e.o) and 'ort_name' or 'ort', e, {O = n})) end
    elseif e.a == 'region' then dazu(w.satz('region', e, {R = region(e.r)}))
    elseif e.a == 'tiefe' then dazu(w.satz((e.x or 1) > 1 and 'tiefe_wieder' or 'tiefe', e))
    elseif e.a == 'boss' then
        local n = M.typname(e.n)
        if n then dazu(w.satz((e.x or 1) > 1 and 'boss_wieder' or 'boss', e, {N = n})) end
    elseif e.a == 'tod' then
        local n = e.n and M.typname(e.n)
        dazu(w.satz(n and 'tod' or 'tod_unbekannt', e, {N = n}))
    end

    local an, aus, ganz, offen = {}, {}, {}, {}
    for _, x in ipairs(szene) do
        if x.a == 'quest' then
            if x.x == 1 then offen[x.i] = true; an[#an + 1] = x
            elseif offen[x.i] then ganz[#ganz + 1] = x
            else aus[#aus + 1] = x end
        end
    end
    local function titel(liste, ohne)
        local r = {}
        for _, x in ipairs(liste) do
            local raus = false
            for _, g in ipairs(ohne or {}) do if g.i == x.i then raus = true end end
            if not raus then r[#r + 1] = x.q end
        end
        return r
    end
    local function aufgaben(namen, eine, viele, x)
        if #namen == 1 then dazu(w.satz(eine, x, {Q = namen[1]}))
        elseif #namen > 1 then
            for i, n in ipairs(namen) do namen[i] = auf .. n .. zu end
            dazu(w.satz(viele, x, {Q = reihe(namen, T.und)}))
        end
    end
    aufgaben(titel(an, ganz), 'quest_an', 'quests_an', an[1])

    local familien, folge, erster = {}, {}, nil
    for _, x in ipairs(szene) do
        if x.a == 'sieg' then
            local n = M.typname(x.n)
            if n then
                erster = erster or x
                local g = M.gruppe(x.n)
                if not familien[g] then familien[g] = {}; folge[#folge + 1] = g end
                local f = familien[g]
                f[#f + 1] = n
            end
        end
    end
    if erster then
        local gr = folge[1]
        for _, g in ipairs(folge) do if #familien[g] > #familien[gr] then gr = g end end
        local rest = {}
        for _, g in ipairs(folge) do if g ~= gr then for _, n in ipairs(familien[g]) do rest[#rest + 1] = n end end end
        dazu(w.satz(T.gruppe[gr], erster, {N = reihe(familien[gr], T.und)}))
        if #rest == 1 then dazu(w.satz('sieg', erster, {N = rest[1]}))
        elseif #rest > 1 then dazu(w.satz('siege', erster, {N = reihe(rest, T.und)})) end
    end

    for _, x in ipairs(szene) do
        if x.a == 'zahl' then dazu(w.satz('zahl', x, {n = E.zahl(x.n)}))
        elseif x.a == 'tier' or x.a == 'untat' then
            local n = M.typname(x.n)
            if n then dazu(w.satz(x.a, x, {N = n})) end
        end
    end

    local st = {}
    for _, x in ipairs(szene) do if x.a == 'stufe' then st[#st + 1] = x end end
    if #st > 0 then
        local von, bis = st[1].v or st[1].s - 1, st[#st].s
        if bis - von > 2 then dazu(w.satz('stufen', st[1], {v = von, n = bis}))
        elseif bis <= 3 or math.floor(bis / 5) > math.floor(von / 5) then dazu(w.satz('stufe', st[1], {n = bis})) end
    end

    local funde = {}
    for _, x in ipairs(szene) do
        if x.a == 'fund' then
            local n = dingname(x.n)
            if n then funde[#funde + 1] = {n, x} end
        end
    end
    if #funde == 1 then dazu(w.satz(funde[1][2].x == 's' and 'fund_s' or 'fund_u', funde[1][2], {I = funde[1][1]}))
    elseif #funde > 1 then
        local n = {}
        for i, f in ipairs(funde) do n[i] = f[1] end
        dazu(w.satz('funde', funde[1][2], {I = reihe(n, T.und)}))
    end
    for _, x in ipairs(szene) do if x.a == 'gold' then dazu(w.satz('gold', x, {n = E.zahl(x.n)})) end end

    aufgaben(titel(ganz), 'quest_ganz', 'quests_aus', ganz[1])
    aufgaben(titel(aus), 'quest_aus', 'quests_aus', aus[1])
    return table.concat(t, ' ')
end

local function kapitelname(w, ein, nr)
    local T = w.T
    if nr == 1 then return T.kapitel_anfang end
    for i = 1, math.min(3, #ein) do
        local e = ein[i]
        if e.a == 'region' then return region(e.r) end
        if e.a == 'ort' and E.ort(e.o) then return E.ort(e.o) end
    end
    for _, e in ipairs(ein) do if e.a == 'ort' and E.ort(e.o) then return E.ort(e.o) end end
    local o = ein[1].o
    if o and E.ort(o) then return (T[beschreibend(o) and 'kapitel_um_name' or 'kapitel_um']:gsub('{O}', (E.ort(o):gsub('%%', '%%%%')))) end
    return T.kapitel_weg
end

function E.buch()
    local d, sprache = M.daten(), N.sprache()
    if not d.name or #d.eintraege == 0 then return nil end
    local w = schreiber(d, sprache)
    local T = w.T
    local b = {titel = T.buch:gsub('{H}', (d.name:gsub('%%', '%%%%'))), kapitel = {}}
    local stufe, siege, benutzt = d.anfangsstufe or 1, 0, {}
    local teile = kapitel_teilen(d)
    for nr, ein in ipairs(teile) do
        local k = {nr = nr, absaetze = {}}
        k.name = kapitelname(w, ein, nr)
        benutzt[k.name] = (benutzt[k.name] or 0) + 1
        if benutzt[k.name] > 1 then k.name = k.name .. ' (' .. benutzt[k.name] .. ')' end
        for _, s in ipairs(szenen_teilen(ein)) do
            local a = absatz(w, d, s)
            if a ~= '' then k.absaetze[#k.absaetze + 1] = a end
        end
        local von_stufe = stufe
        for _, e in ipairs(ein) do if e.a == 'stufe' then stufe = e.s end end
        local naechstes = teile[nr + 1]
        local bis_siege = naechstes and naechstes[1].z or d.gesamt
        local bis_tag = naechstes and ein[#ein].d or d.tag
        local u = {}
        u[1] = (ein[1].d == bis_tag and T.tage or T.tage_bis):gsub('{a}', tostring(ein[1].d or 1)):gsub('{b}', tostring(bis_tag or 1))
        u[2] = (von_stufe == stufe and T.stufen_kurz or T.stufen_bis):gsub('{a}', tostring(von_stufe)):gsub('{b}', tostring(stufe))
        local n = (bis_siege or 0) - siege
        siege = bis_siege or 0
        if n > 0 then u[3] = n == 1 and T.ein_sieg or (T.siege_kurz:gsub('{n}', E.zahl(n))) end
        k.unter = table.concat(u, '  ·  ')
        if #k.absaetze > 0 then b.kapitel[#b.kapitel + 1] = k end
    end
    b.schluss = w.satz('schluss', nil)
    return b
end
function E.kapitelzeile(nr) return (SAETZE[N.sprache()].kapitel:gsub('{n}', tostring(nr))) end

function E.zahlen()
    local d = M.daten()
    local r = {arten = {}, familien = {}, tode = {}, quests = 0, orte = 0, regionen = 0, funde = 0, tiefen = 0}
    local nach, fam, tod = {}, {}, {}
    for k, n in pairs(d.siege) do
        local typ = tonumber(k)
        local name = M.typname(typ)
        if name then nach[name] = (nach[name] or 0) + n end
        local g = M.gruppe(typ)
        fam[g] = (fam[g] or 0) + n
    end
    for k, n in pairs(d.todesursache) do
        local name = M.typname(tonumber(k))
        if name then tod[name] = (tod[name] or 0) + n end
    end
    local function liste(von, nach_t)
        for name, n in pairs(von) do nach_t[#nach_t + 1] = {name, n} end
        table.sort(nach_t, function(a, b) if a[2] ~= b[2] then return a[2] > b[2] end return a[1] < b[1] end)
    end
    liste(nach, r.arten); liste(fam, r.familien); liste(tod, r.tode)
    for _ in pairs(d.orte) do r.orte = r.orte + 1 end
    for _ in pairs(d.tiefen) do r.tiefen = r.tiefen + 1 end
    for _ in pairs(d.regionen) do r.regionen = r.regionen + 1 end
    for _, e in ipairs(d.eintraege) do
        if e.a == 'quest' and e.x == 2 then r.quests = r.quests + 1 end
        if e.a == 'fund' then r.funde = r.funde + 1 end
    end
    return r
end

function E.stationen()
    local d, t = M.daten(), {}
    for _, o in ipairs(M.orte) do
        local wann = d.orte[o[3]]
        if wann then t[#t + 1] = {o[3], E.ort(o[3]) or o[3], o[1], o[2], wann} end
    end
    table.sort(t, function(a, b) if a[5] ~= b[5] then return a[5] < b[5] end return a[1] < b[1] end)
    return t
end

function E.text()
    local b = E.buch()
    if not b then return '' end
    local t = {b.titel, ('='):rep(#(b.titel:gsub('[\128-\191]', ''))), ''}
    for _, k in ipairs(b.kapitel) do
        t[#t + 1] = E.kapitelzeile(k.nr) .. ': ' .. k.name
        t[#t + 1] = k.unter
        t[#t + 1] = ''
        for _, a in ipairs(k.absaetze) do t[#t + 1] = a; t[#t + 1] = '' end
    end
    t[#t + 1] = b.schluss
    return table.concat(t, '\r\n')
end

return E
