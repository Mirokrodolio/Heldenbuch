local K, X, B, T = require 'kern', require 'texte', require 'beute', require 'themen'
local ORTE, S = require 'orte', require 'setzen'
local W, KACHEL = gear.world, gear.world.TILE
local pi = math.pi

local G = {lauf = nil, ergebnis = nil, blende = 0, tote = {}}
G.liste = gear.store.file('bestenliste.json', {helden = {}}, {every = 5})
local ORT_NR, ORT_ID = {}, {}
for _, o in ipairs(ORTE) do ORT_NR[o.nr] = o; ORT_ID[o.id] = o end
G.ORTE, G.ORT_NR, G.ORT_ID = ORTE, ORT_NR, ORT_ID
local jetzt = 0
function G.zeit() return jetzt end

local E = {}
local function leuchten()
    if E.da then return end
    E.da = true
    local bild = 'PARTICLE_GLOW01.TGA'
    local function em(id, t) t.id, t.texture = id, bild; return gear.pfx.emitter(t) end
    for i, t in ipairs(T.themen) do
        E[t.id] = em(100 + i, {name = 'Tor ' .. t.id, duration = 0.7, rate = 70, burst = 12, life = {0.4, 0.8}, size = {5, 12}, size_end = 0.2, speed = {60, 130}, spread = 12, radius = 26,
            color_start = t.farbe, color_end = t.farbe, alpha = 0.8, fade_in = 0.1, fade_out = 0.6, max = 90})
        E['aura_' .. t.id] = em(200 + i, {name = 'Boss ' .. t.id, duration = 0, rate = 16, life = {0.9, 1.5}, size = {4, 8}, size_end = 0.2, speed = {25, 50}, spread = 25, radius = 34, color_start = t.farbe,
            color_end = 0xFFD070, alpha = 0.7, fade_in = 0.2, fade_out = 0.6, max = 40})
    end
    E.kugel = em(1, {name = 'Heilkugel', duration = 14, rate = 26, life = {0.5, 0.9}, size = {7, 12}, size_end = 0.3, speed = {8, 26}, spread = 60, radius = 9, height = 14, color_start = 0x50E868, color_end = 0x189038, alpha = 0.6, max = 40})
    E.heil = em(2, {name = 'Heilung', duration = 0.5, rate = 60, burst = 14, life = {0.6, 1.0}, size = {5, 9}, size_end = 0.1, speed = {50, 110}, spread = 20, radius = 24, color_start = 0x90FFA0, color_end = 0x30C060, alpha = 0.8, max = 60})
    E.warnung = em(3, {name = 'Warnung', duration = 1.3, rate = 60, life = {0.3, 0.5}, size = {4, 7}, size_end = 0.4, speed = {4, 12}, spread = 90, radius = 55, color_start = 0xFFB040, color_end = 0xC04010, alpha = 0.6, max = 60})
    E.feuer = em(4, {name = 'Feuer', duration = 4, rate = 85, life = {0.4, 0.8}, size = {10, 20}, size_end = 0.3, speed = {50, 110}, spread = 12, radius = 52, color_start = 0xFFC050, color_end = 0xC02808, alpha = 0.7, max = 90})
    E.gold = em(5, {name = 'Gold', duration = 0, rate = 14, life = {0.5, 0.9}, size = {4, 7}, size_end = 0.2, speed = {30, 60}, spread = 40, radius = 18, color_start = 0xFFE060, color_end = 0xE09020, alpha = 0.9, max = 30})
    E.weg = em(6, {name = 'Weg', duration = 0.4, rate = 60, burst = 16, life = {0.3, 0.6}, size = {6, 12}, size_end = 0.2, speed = {30, 90}, spread = 180, radius = 16, height = 24, color_start = 0xC0C8D0, color_end = 0x606870, alpha = 0.6, max = 50})
    E.sieg = em(7, {name = 'Sieg', duration = 0.8, rate = 90, burst = 24, life = {0.7, 1.2}, size = {4, 9}, size_end = 0.1, speed = {120, 220}, spread = 30, gravity = 180, radius = 12, color_start = 0xFFE890, color_end = 0xFF9030, alpha = 0.9, max = 120})
end
local function funke(em, x, y, opt) if em then gear.pfx.emit(em, x, y, opt or {layer = 0}) end end

local function held() return W.hero() end
local function begleiter()
    local t = {}
    if gear.party.available() then
        for _, c in ipairs(gear.party.companions() or {}) do t[#t + 1] = c end
        for _, c in ipairs(gear.party.mercenaries() or {}) do t[#t + 1] = c end
    end
    return t
end
local function bringe(x, y, layer)
    local h = held()
    if not h then return false end
    local ok = S.nach(h, x, y, layer)
    for i, c in ipairs(begleiter()) do S.nach(c, x + math.cos(i * 1.3) * KACHEL, y + math.sin(i * 1.3) * KACHEL, layer) end
    return ok
end
local function fern(c, x, y)
    local cx, cy = c:position()
    return cx and math.sqrt((cx - x) ^ 2 + (cy - y) ^ 2) / KACHEL or 1e9
end
local function lebt(h, c)
    if c:is_dead() then return false end
    if h:is_enemy(c) then return true end
    c:set_allegiance{faction = 2, aggressive = true}
    return h:is_enemy(c) == true
end
local function melde(text, dauer, farbe)
    local l = G.lauf
    if l then l.ansage = {text = text, bis = jetzt + (dauer or 2.2), farbe = farbe} end
end
G.melde = melde

local function reitet(h)
    if W.has_flag(h:flags('object') or 0, W.FLAGS.object.NOT_IN_WORLD) then return true end
    local x, y, layer = h:position()
    for _, c in ipairs(W.creatures_near(x, y, 0.3 * KACHEL, {limit = 20, layer = layer})) do
        if c.id ~= h.id and (gear.data.object_types:name(c:type()) or ''):upper():find('HORSE') then return true end
    end
    return false
end

function G.hindernis()
    if gear.mp and gear.mp.mode and gear.mp.mode() ~= 'single' then return 'n_netz' end
    local h = held()
    if not h then return 'n_held' end
    if h:is_dead() then return 'n_tot' end
    if reitet(h) then return 'n_pferd' end
    if not W.can_change() then return 'n_sonst' end
end

function G.start(c)
    local grund = G.hindernis()
    if grund then return false, grund end
    if G.lauf then return false, 'n_sonst' end
    leuchten()
    local h, d = held(), B.d()
    local x, y, layer = h:position()
    d.aktiv, d.heim = true, {x = x, y = y, layer = layer}
    d.lauf = {gold = 0, dinge = {}}
    B.datei:save()
    G.ergebnis = nil
    G.lauf = {
        c = c, ort = ORT_NR[c.ort] or ORTE[1], held = h, held_id = h.id, name = h:name() or '?', klasse = h:class(), stufe = h:level(),
        phase = 'anreise', seit = jetzt, welle = 0, geschafft = 0, punkte = 0, gold = 0, dinge = {}, segen = {}, gegner = {}, nach_id = {}, tore = {}, kugeln = {}, feuer = {},
        schlecht = {}, platz_nr = 0, hp_vorher = h:hp(), treffer = 0, summe = 0, kampfzeit = 0,
    }
    return true
end

local function raeume_natur(l, weit)
    local mx, my = l.ort.x * KACHEL, l.ort.y * KACHEL
    local bit = W.FLAGS.object.MADE_BY_ENTER
    for _, c in ipairs(W.creatures_near(mx, my, weit * KACHEL, {limit = 200, layer = 0})) do
        if not l.nach_id[c.id] and c.id ~= l.held_id and not B.ist_helfer(c.id) and l.held:is_enemy(c) and not c:is_dead() and not G.tote[c.id]
            and (c:is_temporary() or W.has_flag(c:flags('object') or 0, bit)) then S.weg(c) end
    end
end

local RICHTUNGEN = 16
local function platz(l, nah)
    local o, h = l.ort, l.held
    local hx, hy = h:position()
    if nah then
        l.platz_nr = l.platz_nr + 1
        local w = l.platz_nr * 2.4
        return hx + math.cos(w) * 2 * KACHEL, hy + math.sin(w) * 2 * KACHEL
    end
    local bx, by, bi, bw
    for i = 1, RICHTUNGEN do
        local nr = (l.platz_nr + i * 5) % RICHTUNGEN
        local grad = nr * 360 / RICHTUNGEN
        if not o.von or grad >= o.von and grad <= o.bis then
            local r = o.r * (1 - 0.18 * (nr % 2)) * (l.plan.thema.langsam and 0.65 or 1)
            local x, y = (o.x + math.cos(math.rad(grad)) * r) * KACHEL, (o.y + math.sin(math.rad(grad)) * r) * KACHEL
            local d = math.sqrt((x - hx) ^ 2 + (y - hy) ^ 2) / KACHEL
            local wert = i + (l.schlecht[nr] or 0) * 40 + (d < 2.5 and 25 or 0) + (d > o.r * 1.7 and 4 or 0)
            if not bw or wert < bw then bx, by, bi, bw = x, y, nr, wert end
        end
    end
    l.platz_nr = bi
    return bx, by, bi
end

local function befehl(g) if g.c:exists() and not g.c:is_dead() then g.c:order_attack(G.lauf.held) end end

local function setze(l, p, x, y, nr)
    local c, fehler = W.spawn(p.typ, x, y, {layer = 0, temporary = true})
    if not c then gear.log('Arena: Typ ' .. tostring(p.typ) .. ': ' .. tostring(fehler)); return end
    local plan, w = l.plan, l.plan.werte
    local stufe = K.gegnerstufe(l.held:level(), l.welle)
    c:set_level(stufe)
    if l.held:is_enemy(c) then c:set_allegiance{aggressive = true} else c:set_allegiance{faction = 2, aggressive = true} end
    local leben, mods = w.leben, {}
    if plan.regeln.zaeh then leben = leben * 1.45 end
    if plan.regeln.schwarm then leben = leben * 0.55 end
    if p.schatz then leben = leben * 1.6 end
    if p.boss then
        leben = leben * p.boss.leben
        if p.boss.zuege.riese then leben = leben * 1.3 end
        if p.boss.zuege.dornen then mods.reflect = 0.06 end
        if p.boss.zuege.zaeh then mods.regen = 0.006 end
    end
    mods.max_hp = math.max(1, math.floor(c:max_hp() * math.max(0.02, leben) + 0.5))
    mods.base_hp = mods.max_hp
    c:set_modifiers(mods)
    local g = {c = c, id = c.id, typ = p.typ, boss = p.boss, schatz = p.schatz, kugel = p.kugel, seit = jetzt, befehl = jetzt + 0.45, traf = jetzt, max = c:max_hp(), platz = nr, x = x, y = y, pruefe = jetzt + 1.5, steht = 0, ruf = p.ruf}
    l.nach_id[c.id] = g
    G.tote[c.id] = nil
    l.gegner[#l.gegner + 1] = g
    local tempo = (plan.regeln.schnell and 1.35 or 1) * (p.boss and p.boss.zuege.flink and 1.35 or 1)
    if tempo > 1 then gear.buffs.apply(c, {id = 'arena_schnell' .. math.floor(tempo * 100), name = 'Schnell', speed_factors = {move_speed = tempo, attack_speed = 1 + (tempo - 1) * 0.6}}) end
    if p.boss then
        l.boss = g
        c:set_flags('rank', W.FLAGS.rank.CHAMPION)
        local id = gear.text.key('ancaria-arena.boss', X.sprache() == 'de' and p.boss.de or p.boss.en)
        if id then c:set_name_text(id) end
        c:set_pet{scale = p.boss.zuege.riese and 1.5 or 1.2}
        gear.pfx.attach(c, E['aura_' .. plan.thema.id], {key = 'arena:boss', height = 4})
    elseif p.schatz then
        c:set_tint(0xFFD840)
        gear.pfx.attach(c, E.gold, {key = 'arena:schatz', height = 30})
        g.weg = jetzt + 25
        melde(X.L().a_schatz, 3, 0xFFFFE070)
    end
    return g
end

local function tor(l, p, nah)
    local x, y, nr = platz(l, nah)
    funke(E[l.plan.thema.id], x, y, {layer = 0, scale = p.boss and 1.8 or 1})
    l.tore[#l.tore + 1] = {p = p, x = x, y = y, nr = nr, wann = jetzt + 0.4}
end

local function umsetzen(l, g)
    if g.platz then l.schlecht[g.platz] = (l.schlecht[g.platz] or 0) + 1 end
    g.versetzt = (g.versetzt or 0) + 1
    l.versetzt = (l.versetzt or 0) + 1
    local ax, ay = g.c:position()
    funke(E.weg, ax, ay)
    local x, y, nr = platz(l, g.versetzt > 1)
    funke(E[l.plan.thema.id], x, y)
    S.nach(g.c, x, y, 0)
    g.x, g.y, g.platz, g.steht, g.pruefe, g.befehl, g.traf = x, y, nr, 0, jetzt + 1.5, jetzt + 0.4, jetzt
end

local function beginne_welle(l, w)
    l.welle, l.plan = w, K.welle(l.c, w)
    l.schlange, l.anzahl, l.erledigt = {}, 0, 0
    if l.plan.boss then
        local b = l.plan.boss
        l.schlange[1] = {typ = b.typ, boss = b}
    end
    for _, p in ipairs(l.plan.gegner) do l.schlange[#l.schlange + 1] = p end
    l.anzahl = #l.schlange
    l.boss, l.phase, l.seit, l.naechster, l.kampf_seit = nil, 'countdown', jetzt, 0, nil
    l.gerufen = 0
    l.lohn, l.gewaehlt = nil, nil
end

local function naechste_belohnung(l)
    l.lohn = K.belohnungen(l.c, l.welle)
    l.lohn_fertig = false
    local karten = {}
    for _, k in ipairs(l.lohn) do
        if k.art == 'ding' then karten[#karten + 1] = k
        elseif k.art == 'gold' then k.gold = K.gold(l.c.stufe, l.stufe, l.welle) * 3 end
    end
    gear.task(function()
        local x, y = l.held:position()
        B.ziehe(karten, l.held, x, y, 0)
        if G.lauf ~= l then return end
        for _, k in ipairs(l.lohn) do
            if k.art == 'ding' and not k.bytes then k.art, k.gold = 'gold', K.gold(l.c.stufe, l.stufe, l.welle) * 3 end
        end
        l.lohn_fertig = true
    end)
end

local function gesichert(l) local d = B.d(); d.lauf = {gold = l.gold, dinge = l.dinge}; B.datei:changed() end

local function geschafft(l)
    l.phase, l.seit, l.geschafft = 'geschafft', jetzt, l.welle
    l.dauer = jetzt - (l.kampf_seit or jetzt)
    local grund, eile = K.punkte_welle(l.c.stufe, l.welle, l.anzahl, l.dauer)
    l.punkte = l.punkte + grund + eile
    l.bonus = eile
    local gold = K.gold(l.c.stufe, l.stufe, l.welle)
    if l.segen.beute then gold = math.floor(gold * (1 + 0.25 * l.segen.beute)) end
    l.gold = l.gold + gold
    l.feuer, l.tore = {}, {}
    local x, y = l.held:position()
    funke(E.sieg, x, y)
    melde(X.L().a_geschafft, 1.8, 0xFFFFE090)
    gesichert(l)
    naechste_belohnung(l)
end

local function besiegt(l, g)
    local c = g.c
    if l.nach_id[g.id] ~= g or not c:exists() then return true end
    if c:type() ~= g.typ then return true end
    return not lebt(l.held, c)
end

local function aufraeumen(l)
    for _, g in ipairs(l.gegner) do
        if g.c:exists() and g.c:is_temporary() and l.nach_id[g.id] == g then if besiegt(l, g) then G.tote[g.id] = true else S.weg(g.c) end end
    end
    l.gegner, l.tore, l.schlange, l.feuer, l.kugeln, l.boss = {}, {}, {}, {}, {}, nil
end

local function zerfallen()
    local h = held()
    if not h then return end
    for id in pairs(G.tote) do
        local c = W.object(id)
        if not c or not c:exists() or not c:is_temporary() or B.ist_helfer(id) then G.tote[id] = nil
        elseif lebt(h, c) then
            local x, y = c:position()
            funke(E.weg, x, y)
            S.weg(c)
            G.tote[id] = nil
        end
    end
end

local function tot(l, g)
    g.tot = jetzt
    G.tote[g.id] = true
    l.erledigt = l.erledigt + 1
    local p = K.punkte_gegner(l.c.stufe, l.welle, g)
    l.punkte = l.punkte + p
    local x, y
    if g.c:exists() and l.nach_id[g.id] == g then x, y = g.c:position() end
    x, y = x or g.x, y or g.y
    if g.schatz then
        local gold = K.gold(l.c.stufe, l.stufe, l.welle) * 2
        l.gold = l.gold + gold
        funke(E.sieg, x, y)
        melde(X.L().a_schatz_gold:format(X.zahl(gold)), 2.5, 0xFFFFE070)
    end
    for _ = 1, 4 do
        for _, k in ipairs(l.kugeln) do
            if (k.x - x) ^ 2 + (k.y - y) ^ 2 < (0.9 * KACHEL) ^ 2 then local w = math.random() * 2 * pi; x, y = k.x + math.cos(w) * KACHEL, k.y + math.sin(w) * KACHEL end
        end
    end
    if g.kugel or g.boss then l.kugeln[#l.kugeln + 1] = {x = x, y = y, bis = jetzt + 14}; funke(E.kugel, x, y) end
    if g.boss then funke(E.sieg, x, y, {layer = 0, scale = 1.6}); l.boss = nil end
end

local function heile(l, anteil)
    local h = l.held
    local hp, max = h:hp(), h:max_hp()
    h:set_hp(math.min(max, math.floor(hp + max * anteil + 0.5)))
    local x, y = h:position()
    funke(E.heil, x, y)
end

local function takt_kampf(l)
    local plan, h = l.plan, l.held
    local hx, hy = h:position()

    for i = #l.tore, 1, -1 do
        local t = l.tore[i]
        if jetzt >= t.wann then
            table.remove(l.tore, i)
            if not setze(l, t.p, t.x, t.y, t.nr) then l.erledigt = l.erledigt + 1 end
        end
    end

    local lebend, dicht = 0, 0
    for _, g in ipairs(l.gegner) do
        local x, y = g.c:position()
        if x and (x - hx) ^ 2 + (y - hy) ^ 2 < (2 * KACHEL) ^ 2 then dicht = dicht + 1 end
    end
    for i = #l.gegner, 1, -1 do
        local g = l.gegner[i]
        if besiegt(l, g) then
            table.remove(l.gegner, i)
            tot(l, g)
        elseif g.weg and jetzt >= g.weg then
            local x, y = g.c:position()
            funke(E.weg, x, y); S.weg(g.c)
            table.remove(l.gegner, i)
            l.erledigt = l.erledigt + 1
            melde(X.L().a_schatz_weg, 2.5)
        else
            lebend = lebend + 1
            if jetzt >= g.befehl then befehl(g); g.befehl = jetzt + ((plan.thema.langsam or jetzt - g.traf < 3) and 2.4 or 1.1) end
            if jetzt >= g.pruefe then
                g.pruefe = jetzt + 1
                local x, y = g.c:position()
                local weg = math.sqrt((x - g.x) ^ 2 + (y - g.y) ^ 2) / KACHEL
                local fern = math.sqrt((x - hx) ^ 2 + (y - hy) ^ 2) / KACHEL
                g.x, g.y = x, y
                if fern > 1.3 and weg < 0.3 and jetzt - g.traf > 3 and not g.c:casting() and not (dicht >= 4 and fern < 6) then g.steht = g.steht + (fern > 2.6 and 1 or 0.2) else g.steht = math.max(0, g.steht - 1) end
                if g.steht >= (plan.thema.langsam and 5.9 or 2.9) or fern > l.ort.weit + 5 then umsetzen(l, g) end
            end
            if g.boss and g.boss.zuege.rufer and l.gerufen < 2 and g.c:hp() < g.max * (l.gerufen == 0 and 0.66 or 0.33) then
                l.gerufen = l.gerufen + 1
                l.anzahl = l.anzahl + 2
                for _, typ in ipairs(g.boss.ruf) do tor(l, {typ = typ}) end
                melde(X.L().a_ruf:format(X.sprache() == 'de' and g.boss.de or g.boss.en), 2.5, 0xFFFFA070)
            end
        end
    end

    local hoechstens = math.min(plan.werte.gleichzeitig + (plan.regeln.schwarm and 2 or 0), l.ort.platz)
    if #l.schlange > 0 and lebend + #l.tore < hoechstens and jetzt >= l.naechster then
        tor(l, table.remove(l.schlange, 1))
        l.naechster = jetzt + (lebend < 2 and 0.25 or 0.8)
    end

    for i = #l.kugeln, 1, -1 do
        local k = l.kugeln[i]
        if jetzt > k.bis then table.remove(l.kugeln, i)
        elseif h:hp() < h:max_hp() and (k.x - hx) ^ 2 + (k.y - hy) ^ 2 < (1.6 * KACHEL) ^ 2 then
            table.remove(l.kugeln, i)
            heile(l, 0.18 + 0.1 * (l.segen.kugeln or 0))
            l.geheilt = (l.geheilt or 0) + 1
        end
    end

    if plan.regeln.feuer then
        if jetzt >= (l.feuer_naechstes or 0) then
            l.feuer_naechstes = jetzt + 2.2
            local w, r = math.random() * 2 * pi, math.random() * 2.4 * KACHEL
            local x, y = hx + math.cos(w) * r, hy + math.sin(w) * r
            l.feuer[#l.feuer + 1] = {x = x, y = y, ab = jetzt + 1.3, bis = jetzt + 5.2}
            funke(E.warnung, x, y)
        end
        for i = #l.feuer, 1, -1 do
            local f = l.feuer[i]
            if jetzt >= f.ab and not f.an then f.an = true; funke(E.feuer, f.x, f.y) end
            if jetzt > f.bis then table.remove(l.feuer, i)
            elseif f.an and (f.x - hx) ^ 2 + (f.y - hy) ^ 2 < (1.15 * KACHEL) ^ 2 and jetzt >= (l.verbrannt or 0) then
                l.verbrannt = jetzt + 0.5
                local hp = h:hp() - math.max(1, math.floor(h:max_hp() * 0.035))
                if hp < 1 then l.gefallen = true else h:set_hp(hp) end
                melde(X.L().a_feuer, 1.2, 0xFFFF9050)
            end
        end
    end

    local mx, my = l.ort.x * KACHEL, l.ort.y * KACHEL
    if (hx - mx) ^ 2 + (hy - my) ^ 2 > ((l.ort.weit + 4) * KACHEL) ^ 2 then
        bringe(mx, my, 0); melde(X.L().a_zurueck, 2.2)
    end
    if jetzt >= (l.natur or 0) then
        l.natur = jetzt + 2
        raeume_natur(l, l.ort.weit + 6)
        for id, g in pairs(l.nach_id) do if g.tot and jetzt - g.tot > 5 then l.nach_id[id] = nil end end
    end

    if #l.schlange == 0 and #l.tore == 0 and #l.gegner == 0 then geschafft(l) end
end

local function eintragen(e)
    if e.punkte <= 0 then return nil, false end
    local alle = G.liste.data
    alle.helden = alle.helden or {}
    local l = alle.helden[e.held] or {}
    l[#l + 1] = {punkte = e.punkte, welle = e.welle, code = e.code, stufe = e.stufe, klasse = e.klasse, zeit = os.time(), held = e.held}
    local neu = l[#l]
    table.sort(l, function(a, b) if a.punkte ~= b.punkte then return a.punkte > b.punkte end return (a.zeit or 0) < (b.zeit or 0) end)
    local nr
    for i, x in ipairs(l) do if x == neu then nr = i end end
    while #l > 10 do table.remove(l) end
    alle.helden[e.held] = l
    G.liste:save()
    return nr <= 10 and nr or nil, nr == 1
end

function G.beende(grund)
    local l = G.lauf
    if not l or l.phase == 'heim' then return end
    aufraeumen(l)
    l.grund = grund
    if grund ~= 'raus' and grund ~= 'still' then l.gold = math.floor(l.gold / 2) end
    gear.buffs.remove(l.held, 'arena_eile')
    l.phase, l.seit = 'heim', jetzt
    gesichert(l)
    if grund == 'still' then G.heimkehr() end
end

function G.am_kampfplatz()
    local x, y, layer = held():position()
    for _, o in ipairs(ORTE) do if layer == 0 and (x - o.x * KACHEL) ^ 2 + (y - o.y * KACHEL) ^ 2 < (60 * KACHEL) ^ 2 then return true end end
    return false
end
function G.vergiss() local d = B.d(); d.aktiv, d.heim, d.lauf = nil, nil, nil; B.datei:save() end

function G.heimkehr()
    local l, d, h = G.lauf, B.d(), held()
    if not d.aktiv or not h then G.lauf = nil; return false end
    local z = d.heim
    if z and z.x then bringe(z.x, z.y, z.layer or 0) end
    local soll = math.max(l and l.hp_vorher or 0, math.floor(h:max_hp() * 0.5))
    if not h:is_dead() and h:hp() < soll then h:set_hp(math.min(h:max_hp(), soll)) end
    local beute = d.lauf or {}
    d.truhe.gold = d.truhe.gold + (tonumber(beute.gold) or 0)
    for _, hex in ipairs(beute.dinge or {}) do d.truhe.dinge[#d.truhe.dinge + 1] = hex end
    d.aktiv, d.heim, d.lauf = nil, nil, nil
    local gelegt, rest, gold = B.ausliefern()
    B.datei:save()
    if l then
        local e = {held = l.name, klasse = l.klasse, stufe = l.stufe, code = l.c.code, welle = l.geschafft, punkte = l.punkte, gold = gold, gelegt = gelegt, rest = rest, grund = l.grund, ort = l.ort.id, schwierigkeit = l.c.stufe}
        e.platz, e.rekord = eintragen(e)
        if l.grund ~= 'still' then G.ergebnis = e end
    end
    G.lauf = nil
    return true, gelegt, rest, gold
end

function G.preis(k)
    local l = G.lauf
    if k.art ~= 'gold' then return K.preis(l.c.stufe, l.stufe, l.welle, k.art) end
end
function G.waehle(nr)
    local l = G.lauf
    local k = l and l.phase == 'pause' and l.lohn_fertig and l.lohn[nr]
    if not k or k.genommen then return false end
    if l.gewaehlt then
        local preis = G.preis(k)
        if not preis or l.gold < preis then return false end
        l.gold = l.gold - preis
    end
    l.gewaehlt, k.genommen = l.gewaehlt or nr, true
    if k.art == 'gold' then l.gold = l.gold + k.gold
    elseif k.art == 'ding' then l.dinge[#l.dinge + 1] = gear.inv.hex(k.bytes)
    else
        l.segen[k.segen] = (l.segen[k.segen] or 0) + 1
        if k.segen == 'eile' then gear.buffs.apply(l.held, {id = 'arena_eile', name = X.L().segen.eile, speed_factors = {move_speed = 1 + 0.2 * l.segen.eile}}, {key = 'arena_eile'}) end
    end
    gesichert(l)
    return true
end
function G.heilen()
    local l = G.lauf
    if not l or l.phase ~= 'pause' then return end
    heile(l, 1)
end
function G.weiter()
    local l = G.lauf
    if not l or l.phase ~= 'pause' then return end
    beginne_welle(l, l.welle + 1)
end

gear.on('simulation.tick', gear.guard('arena.takt', function(dt)
    jetzt = jetzt + (tonumber(dt) or 0.1)
    if next(G.tote) then zerfallen() end
    local l = G.lauf
    if not l then return end
    if not l.held:exists() then G.lauf = nil; return end
    local her = jetzt - l.seit
    if l.phase == 'anreise' then
        if not l.da and her >= 0.5 then
            l.da = true
            if not bringe(l.ort.x * KACHEL, l.ort.y * KACHEL, 0) then l.grund = 'still'; G.heimkehr(); return end
        elseif l.da and her >= 1.6 then
            if fern(l.held, l.ort.x * KACHEL, l.ort.y * KACHEL) > l.ort.weit + 4 then
                l.grund = 'still'; G.heimkehr()
                gear.toast.show(X.L().m_titel, X.L().n_ankunft)
                return
            end
            raeume_natur(l, l.ort.weit + 12)
            beginne_welle(l, l.erste or 1)
        end
        return
    elseif l.phase == 'heim' then
        if her >= 0.6 then G.heimkehr() end
        return
    end
    if l.gefallen or l.held:is_dead() then
        if l.held:is_dead() then l.held:revive(math.max(1, math.floor(l.held:max_hp() * 0.5))) end
        l.gefallen = true
        return G.beende('tot')
    end
    if l.phase == 'countdown' then
        if her >= 3 then l.phase, l.seit, l.kampf_seit = 'kampf', jetzt, jetzt; melde(X.L().a_los, 1, 0xFFFFE090) end
    elseif l.phase == 'kampf' then takt_kampf(l)
    elseif l.phase == 'geschafft' then
        if her >= 1.6 and (l.lohn_fertig or her > 8) then
            if not l.lohn_fertig then for _, k in ipairs(l.lohn) do if k.art == 'ding' and not k.bytes then k.art, k.gold = 'gold', K.gold(l.c.stufe, l.stufe, l.welle) * 3 end end; l.lohn_fertig = true end
            l.kugeln = {}
            l.phase, l.seit = 'pause', jetzt
        end
    end
end))

gear.on('damage', gear.guard('arena.treffer', function(d)
    local l = G.lauf
    if not l or l.phase == 'anreise' then return end
    local von, an = l.nach_id[d.attacker], l.nach_id[d.victim]
    if d.victim == l.held_id then
        if l.phase ~= 'kampf' or l.gefallen then return 0 end
        local n = d.damage
        if von then
            local luecke = math.min(6, jetzt - von.traf)
            von.traf = jetzt
            l.eingesteckt = (l.eingesteckt or 0) + 1
            n = n * l.plan.werte.schaden * K.schonung(l.stufe) * (von.boss and von.boss.schaden or 1) * (l.plan.regeln.schwarm and 0.6 or 1)
            if n > 0 then n = math.max(n, l.held:max_hp() * l.plan.werte.mindest * luecke * K.schonung(l.stufe) * (von.boss and 3 or 1) * (l.plan.regeln.schwarm and 0.6 or 1)) end
            n = math.max(1, n * 0.85 ^ (l.segen.schutz or 0))
        end
        local max = l.held:max_hp()
        local voll = max * l.plan.werte.druck * K.schonung(l.stufe) * 0.88 ^ (l.segen.schutz or 0)
        l.topf = math.min(voll * 1.6, (l.topf or voll) + (jetzt - (l.topf_seit or jetzt)) * voll)
        l.topf_seit = jetzt
        n = math.floor(math.min(n, l.topf) + 0.5)
        l.topf = l.topf - n
        l.verloren = (l.verloren or 0) + n
        if n >= l.held:hp() then l.gefallen = true; return 0 end
        return n
    end
    if an then
        if von then return 0 end
        local n = d.damage
        if n <= 0 then return end
        if d.attacker == l.held_id then
            local luecke = math.min(5, math.max(0.1, jetzt - (l.zuletzt or jetzt - 0.8)))
            l.zuletzt = jetzt
            l.treffer = l.treffer + 1
            l.summe, l.kampfzeit = l.summe * 0.93 + n, l.kampfzeit * 0.93 + luecke
        end
        local kraft = l.kampfzeit > 0 and l.summe / l.kampfzeit or n
        local zeit = l.plan.werte.zeit * (an.boss and 3.4 or 1) * (l.plan.regeln.schwarm and 0.6 or 1)
        local mal = math.max(1, an.max / math.max(1, kraft * zeit))
        return math.max(1, math.floor(n * mal * (1 + 0.2 * (l.segen.kraft or 0)) + 0.5))
    end
    if von then
        for _, c in ipairs(begleiter()) do
            if c.id == d.victim then von.traf = jetzt; return d.damage * l.plan.werte.schaden < c:hp() and math.floor(d.damage * l.plan.werte.schaden) or 0 end
        end
        return 0
    end
    if d.attacker == l.held_id then
        local c = W.object(d.victim)
        if c and c.is_enemy and not l.held:is_enemy(c) then return 0 end
    end
end))

gear.on('drops.roll', gear.guard('arena.beute', function(e)
    local l = G.lauf
    if l and l.nach_id[e.id] and not B.ist_helfer(e.id) then return false end
end))

return G
