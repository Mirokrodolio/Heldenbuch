local N, X, S = require('namen'), require('texte'), require('sammlung')
local L, ui, W, guard, esc = X.L, gear.ui, gear.world, gear.guard, gear.kit.esc

local offen, doc = false, nil
local reiter = 'album'
local filter = {klasse = nil, zustand = 'alle', suche = ''}
local liste, stelle = {}, 1
local nur_begonnen = true
local schmutzig = true
local zeige = nil
local kopiert_bis = 0
local sicht = 0
local klassen_auf = false
local info_typ, info_neu = nil, 0
local einzelspieler = true

local GROSS = {['Ä'] = 'ä', ['Ö'] = 'ö', ['Ü'] = 'ü'}
local function klein(s) return (s:lower():gsub('\195[\132\150\156]', GROSS)) end

local suchtext = {}
local function text_von(s)
    local t = suchtext[s.nr]
    if not t then
        t = {klein(S.setname(s))}
        for _, p in ipairs(s.teile) do t[#t + 1] = klein(S.teilname(p[1])) end
        t = table.concat(t, '\n')
        suchtext[s.nr] = t
    end
    return t
end

local function neue_liste(behalte)
    local vorher = behalte and liste[stelle]
    local wort = klein(filter.suche:gsub('^%s+', ''):gsub('%s+$', ''))
    liste = {}
    for _, s in ipairs(S.sets) do
        local n, von = S.zahl(s)
        local z = filter.zustand
        if (not filter.klasse or s.klasse == filter.klasse)
            and (z == 'alle' or z == 'begonnen' and n > 0 and n < von or z == 'fertig' and n == von or z == 'leer' and n == 0)
            and (wort == '' or text_von(s):find(wort, 1, true)) then
            liste[#liste + 1] = s
        end
    end
    stelle = 1
    for i, s in ipairs(liste) do if s == vorher then stelle = i end end
end

local function teile_wo(e)
    local wo = {}
    if e.g > 0 then wo[#wo + 1] = L.wo_g end
    if e.r > 0 then wo[#wo + 1] = L.wo_r end
    if e.t > 0 then wo[#wo + 1] = L.wo_t end
    return table.concat(wo, ', ')
end

local function wer_hat(typ)
    local bei = {}
    for _, e in ipairs((S.wer(typ))) do bei[#bei + 1] = ('%s (%s)'):format(e.held.name, teile_wo(e)) end
    return #bei > 0 and L.t_wer:format(gear.fmt.fit(table.concat(bei, '; '), 90)) or L.t_niemand
end

local function einzelheit(typ)
    local name = S.teilname(typ)
    local f = S.fund(typ)
    if not f then return esc(L.t_fehlt:format(name)) end
    return esc(L.t_gefunden:format(name, X.datum(f.z), f.h)) .. '<br/>' .. esc(wer_hat(typ))
end

local function besitz_zeilen(typ)
    local f = S.fund(typ)
    if not f then return '<div class="wz besitz">' .. esc(L.i_fehlt) .. '</div>' end
    return ('<div class="wz besitz">%s</div><div class="wz">%s</div>'):format(esc(L.i_gefunden:format(X.datum(f.z), f.h)), esc(wer_hat(typ)))
end

local function feld(t)
    local typ = t[1]
    local da = S.fund(typ)
    local _, anzahl = S.wer(typ)
    local bild = einzelspieler and ('<img class="bild" src="gear:item/%d"/>'):format(typ) or ''
    return ('<div class="teil%s" id="teil-%d"><div class="bildfeld"></div>%s%s%s<div class="text">%s</div></div>'):format(
        da and '' or ' fehlt', typ, bild,
        da and '<div class="ecken"><div class="ecke lo"></div><div class="ecke ro"></div><div class="ecke lu"></div><div class="ecke ru"></div></div>'
            or ('<div class="schleier"></div><div class="marke">%s</div>'):format(esc(L.fehlt)),
        anzahl > 1 and ('<div class="anzahl">%d×</div>'):format(anzahl) or '', esc(S.teilname(typ)))
end

local function male_blatt()
    local s = liste[stelle]
    doc:style('.zier', 'visibility', s and 'visible' or 'hidden')
    doc:style('.blaettern', 'visibility', s and 'visible' or 'hidden')
    for _, k in ipairs{'#zurueck', '#weiter'} do doc:style(k, 'visibility', #liste > 1 and 'visible' or 'hidden') end
    zeige = nil
    if not s then
        doc:class('#siegel', 'an', false)
        doc:text('#setname', ''); doc:text('#unterzeile', L.nichts); doc:html('#felder', ''); doc:text('#einzelheit', '')
        return
    end
    local n, von = S.zahl(s)
    local name = S.setname(s)
    doc:text('#setname', name)
    doc:style('#setname', 'font-size', #name > 34 and '24dp' or '31dp')
    doc:text('#unterzeile', L.unterzeile:format(s.nr, X.klasse(s.klasse), s.stufe))
    doc:class('#siegel', 'an', n == von)
    local je = von <= 4 and von or math.ceil(von / 2)
    doc:style('#felder', 'width', (je * 127) .. 'dp')
    doc:style('#felder', 'left', ((678 - je * 127) / 2) .. 'dp')
    local t = {}
    for _, p in ipairs(s.teile) do t[#t + 1] = feld(p) end
    doc:html('#felder', table.concat(t))
    doc:html('#einzelheit', esc(n == von and L.fertig or L.zaehler:format(n, von)) .. (einzelspieler and '' or '<br/>' .. esc(L.keine_bilder)))
    doc:text('#seitenzahl', L.seite:format(stelle, #liste))
end

local function male_liste()
    local t = {}
    for i, s in ipairs(liste) do
        local n, von = S.zahl(s)
        t[#t + 1] = ('<button class="set%s%s" id="set-%d" data-no-padkey=""><span class="name">%s</span><div class="klein"><span>%s</span><span>%d / %d</span></div><div class="balken"><div class="fuellung%s" style="width: %d%%;"></div></div></button>'):format(
            i == stelle and ' an' or '', n == von and ' fertig' or n == 0 and ' leer' or '', i, esc(S.setname(s)), esc(X.klasse(s.klasse)), n, von,
            n == von and ' voll' or '', math.floor(n / von * 100 + 0.5))
    end
    doc:html('#setliste', #t > 0 and table.concat(t) or ('<div class="zeile leise">%s</div>'):format(esc(L.nichts)))
end

local function male_filter()
    doc:html('#klasse', '<span class="icon icon-expand-more"></span>' .. esc(filter.klasse and X.klasse(filter.klasse) or L.alle_klassen))
    local t = {('<button class="opt%s" id="k-0" data-no-padkey="">%s</button>'):format(filter.klasse and '' or ' on', esc(L.alle_klassen))}
    for i, k in ipairs(X.KLASSENFOLGE) do
        t[#t + 1] = ('<button class="opt%s" id="k-%d" data-no-padkey="">%s</button>'):format(filter.klasse == k and ' on' or '', i, esc(X.klasse(k)))
    end
    doc:html('#klassenliste', table.concat(t))
    for _, z in ipairs{'alle', 'begonnen', 'fertig', 'leer'} do doc:class('#z-' .. z, 'an', filter.zustand == z) end
    doc:style('#suche-leer', 'visibility', filter.suche ~= '' and 'visible' or 'hidden')
end

local function male_stand()
    local t = {('<div class="ueber">%s</div>'):format(esc(L.stand))}
    for i, k in ipairs(X.KLASSENFOLGE) do
        local a, b, c, d = S.summe(k)
        t[#t + 1] = ('<button class="klassenzeile" id="zeile-%d" data-no-padkey=""><div class="oben"><span class="kname">%s</span><span>%d / %d %s  ·  %s</span></div><div class="blattbalken"><div class="%s" style="width: %d%%;"></div></div></button>'):format(
            i, esc(X.klasse(k)), a, b, esc(L.s_teile), esc(L.s_sets:format(c, d)), a == b and 'voll' or '', math.floor(a / b * 100 + 0.5))
    end
    doc:html('#klassen', table.concat(t))
    t = {}
    local function ueber(x) t[#t + 1] = ('<div class="ueber">%s</div><div class="absatz">'):format(esc(x)) end
    local function zeile(x, leise) t[#t + 1] = ('<div class="zeile%s">%s</div>'):format(leise and ' leise' or '', x) end
    ueber(L.s_zuletzt)
    local letzte = {}
    for typ, f in pairs(S.datei.data.gefunden) do if S.von_typ[tonumber(typ)] then letzte[#letzte + 1] = {tonumber(typ), f} end end
    table.sort(letzte, function(a, b) if a[2].z ~= b[2].z then return a[2].z > b[2].z end return a[1] < b[1] end)
    for i = 1, math.min(4, #letzte) do
        zeile(esc(gear.fmt.fit(S.teilname(letzte[i][1]), 48)))
        zeile(esc(('%s, %s'):format(X.datum(letzte[i][2].z), letzte[i][2].h)), true)
    end
    if #letzte == 0 then zeile(esc(L.s_noch_nichts)) end
    t[#t + 1] = '</div>'
    local bestes, luecke
    for _, s in ipairs(S.sets) do
        local n, von = S.zahl(s)
        if n * 2 >= von and n < von and (not luecke or von - n < luecke) then bestes, luecke = s, von - n end
    end
    if bestes then
        ueber(L.s_naechstes)
        zeile(esc(S.setname(bestes)))
        local f = {}
        for _, p in ipairs(bestes.teile) do if not S.fund(p[1]) then f[#f + 1] = S.teilname(p[1]) end end
        local text, da = f[1] or '', 1
        while f[da + 1] and #text + #f[da + 1] <= 110 do da = da + 1; text = text .. ', ' .. f[da] end
        if #f > da then text = text .. ', ' .. L.s_mehr_helden:format(#f - da) end
        zeile(esc(L.s_nur_noch:format(text)), true)
        t[#t + 1] = '</div>'
    end
    ueber(L.s_helden)
    local h = {}
    for _, e in pairs(S.datei.data.helden) do h[#h + 1] = e end
    table.sort(h, function(a, b) return (a.z or 0) > (b.z or 0) end)
    for i = 1, math.min(5, #h) do
        local n = 0
        for _, e in pairs(h[i].teile or {}) do n = n + (e.g or 0) + (e.r or 0) + (e.t or 0) end
        zeile(esc(n == 1 and L.s_held_eins:format(h[i].name, h[i].stufe or 0) or L.s_held:format(h[i].name, h[i].stufe or 0, n)))
    end
    if #h < 2 then zeile(esc(L.s_helden_hinweis), true) end
    if #h > 5 then zeile(esc(L.s_mehr_helden:format(#h - 5)), true) end
    t[#t + 1] = '</div>'
    doc:html('#nebenbei', table.concat(t))
end

local function fehlt_liste()
    local t = {}
    for _, s in ipairs(S.sets) do
        local n, von = S.zahl(s)
        if n < von and (n > 0 or not nur_begonnen) then
            local f = {}
            for _, p in ipairs(s.teile) do if not S.fund(p[1]) then f[#f + 1] = S.teilname(p[1]) end end
            t[#t + 1] = {set = s, namen = f}
        end
    end
    return t
end

local function doppelt_liste()
    local t = {}
    for _, s in ipairs(S.sets) do
        for _, p in ipairs(s.teile) do
            local wer, summe = S.wer(p[1])
            if summe > 1 then
                local bei = {}
                for _, e in ipairs(wer) do bei[#bei + 1] = e.held.name end
                t[#t + 1] = {name = S.teilname(p[1]), anzahl = summe, bei = table.concat(bei, ', ')}
            end
        end
    end
    return t
end

local function male_tausch()
    doc:class('#x-begonnen', 'an', nur_begonnen)
    doc:class('#x-alles', 'an', not nur_begonnen)
    local t, a, b = {}, S.summe()
    for _, e in ipairs(fehlt_liste()) do
        t[#t + 1] = ('<div class="satz"><span class="satzname">%s</span> (%s): %s</div>'):format(esc(S.setname(e.set)), esc(X.klasse(e.set.klasse)), esc(table.concat(e.namen, ', ')))
    end
    if #t == 0 then t[1] = '<div class="satz">' .. esc(a == b and L.x_alles_da or L.x_keine_begonnen) .. '</div>' end
    doc:html('#liste-fehlt', table.concat(t))
    t = {}
    for _, e in ipairs(doppelt_liste()) do t[#t + 1] = ('<div class="satz"><span class="satzname">%d× %s</span> (%s)</div>'):format(e.anzahl, esc(e.name), esc(e.bei)) end
    if #t == 0 then t[1] = '<div class="satz">' .. esc(L.x_keine_doppelt) .. '</div>' end
    doc:html('#liste-doppelt', table.concat(t))
end

local function tauschtext()
    local z = {L.x_kopf:format(X.datum(os.time()), L.gesamt:format(S.summe()):gsub('  ·  ', ', ')), '', L.x_fehlt:upper() .. (nur_begonnen and ' (' .. L.x_begonnen .. ')' or '')}
    local f = fehlt_liste()
    for _, e in ipairs(f) do z[#z + 1] = ('- %s (%s): %s'):format(S.setname(e.set), X.klasse(e.set.klasse), table.concat(e.namen, ', ')) end
    if #f == 0 then z[#z + 1] = '- ' .. (S.summe() == S.teile_gesamt and L.x_alles_da or L.x_keine_begonnen) end
    z[#z + 1] = ''
    z[#z + 1] = L.x_doppelt:upper()
    local d = doppelt_liste()
    for _, e in ipairs(d) do z[#z + 1] = ('- %d× %s'):format(e.anzahl, e.name) end
    if #d == 0 then z[#z + 1] = '- ' .. L.x_nichts end
    return table.concat(z, '\r\n')
end

local function male()
    schmutzig = false
    local a, b, c, d = S.summe()
    doc:text('#gesamt-text', L.gesamt:format(a, b, c, d))
    doc:style('#gesamt-fuellung', 'width', ('%d%%'):format(math.floor(a / b * 100 + 0.5)))
    for _, r in ipairs{'album', 'stand', 'tausch'} do
        doc:class('#seite-' .. r, 'offen', r == reiter)
        doc:class('#tab-' .. r, 'on', r == reiter)
    end
    if reiter == 'album' then male_filter(); male_liste(); male_blatt()
    elseif reiter == 'stand' then male_stand()
    else male_tausch() end
end

local HINWEIS = {zu = 'h_zu', ['tab-album'] = 'h_album', ['tab-stand'] = 'h_stand', ['tab-tausch'] = 'h_tausch', suche = 'h_suche', ['suche-leer'] = 'h_suche',
    klasse = 'h_klasse', zurueck = 'h_zurueck', weiter = 'h_weiter', kopieren = 'h_kopieren', ['x-begonnen'] = 'h_begonnen', ['x-alles'] = 'h_alles'}
local function klassenliste(auf)
    klassen_auf = auf
    doc:class('#klassenwahl', 'offen', auf)
    doc:class('#album', 'liste', auf)
end

local function hinweis(id)
    local k = HINWEIS[id] or id:match('^z%-') and 'h_zustand' or id:match('^set%-') and 'h_set' or id:match('^k%-') and 'h_klasse' or id:match('^zeile%-') and 'h_klassenzeile'
    doc:text('#hinweis', k and L[k] or L.hinweis_leer)
end

local function schliessen()
    offen, zeige = false, nil
    ui.capture_keys(false)
    if doc then
        doc:query('#suche'):focus(false)
        klassenliste(false)
        doc:class('#info', 'an', false)
        info_typ = nil
    end
end

local function in_sicht()
    local z = doc:query('#set-' .. stelle)
    local kasten = doc:query('#setliste')
    if z and kasten then
        local r, k, oben = z:rect(), kasten:rect(), kasten:scroll()
        if r and k and oben then
            if r.y < k.y then kasten:scroll(math.max(0, oben - (k.y - r.y))) elseif r.y + r.h > k.y + k.h then kasten:scroll(oben + r.y + r.h - k.y - k.h + 2) end
        end
    end
end

local function blaettern(um)
    if #liste < 2 then return end
    stelle = (stelle - 1 + um) % #liste + 1
    male_liste(); male_blatt(); in_sicht()
end

local function beschriften()
    for _, id in ipairs{'titel'} do doc:text('#' .. id, L[id]) end
    for _, r in ipairs{'album', 'stand', 'tausch'} do doc:text('#tab-' .. r, L[r]) end
    for _, z in ipairs{'alle', 'begonnen', 'fertig', 'leer'} do doc:text('#z-' .. z, L['f_' .. z]) end
    for id, k in pairs{zurueck = 'zurueck', weiter = 'weiter', ['x-fehlt'] = 'x_fehlt', ['x-doppelt'] = 'x_doppelt', ['x-begonnen'] = 'x_begonnen', ['x-alles'] = 'x_alles', kopieren = 'x_kopieren', hinweis = 'hinweis_leer'} do
        doc:text('#' .. id, L[k])
    end
    doc:attr('#suche', 'placeholder', L.suche)
end

local function lade()
    local fehler
    doc, fehler = ui.rml.load('ui/album.rml', {dp = true})
    if not doc then gear.log('Album: ' .. tostring(fehler)); offen = false; return end
    beschriften()
    doc:on('#zu', 'click', guard('zu', schliessen))
    for _, r in ipairs{'album', 'stand', 'tausch'} do doc:on('#tab-' .. r, 'click', guard('tab', function() klassenliste(false); reiter = r; schmutzig = true end)) end
    doc:on('#suche', 'change', guard('suche', function(e)
        filter.suche = e.params.value or doc:value('#suche') or ''
        neue_liste(true); male_filter(); male_liste(); male_blatt(); sicht = 2
    end))
    doc:on('#suche-leer', 'click', guard('leer', function() doc:value('#suche', ''); filter.suche = ''; neue_liste(true); schmutzig = true end))
    doc:on('#klasse', 'click', guard('klasse', function() klassenliste(not klassen_auf) end))
    doc:on('#daneben', 'click', guard('daneben', function() klassenliste(false) end))
    doc:on('.opt', 'click', guard('opt', function(e)
        filter.klasse = X.KLASSENFOLGE[tonumber(e.current:match('%d+'))]
        klassenliste(false)
        neue_liste(true); schmutzig = true
    end))
    doc:on('.mark', 'click', guard('mark', function(e) filter.zustand = e.current:sub(3); neue_liste(true); schmutzig = true end))
    doc:on('.set', 'click', guard('set', function(e) stelle = tonumber(e.current:match('%d+')); male_liste(); male_blatt() end))
    doc:on('.klassenzeile', 'click', guard('zeile', function(e)
        filter.klasse, filter.zustand, filter.suche = X.KLASSENFOLGE[tonumber(e.current:match('%d+'))], 'alle', ''
        doc:value('#suche', ''); reiter = 'album'; neue_liste(); schmutzig = true
    end))
    doc:on('#zurueck', 'click', guard('zurueck', function() blaettern(-1) end))
    doc:on('#weiter', 'click', guard('weiter', function() blaettern(1) end))
    doc:on('#x-begonnen', 'click', guard('b', function() nur_begonnen = true; male_tausch() end))
    doc:on('#x-alles', 'click', guard('a', function() nur_begonnen = false; male_tausch() end))
    doc:on('#kopieren', 'click', guard('kopieren', function()
        local ok = gear.clipboard.set(tauschtext())
        doc:text('#kopiert', ok and L.x_kopiert or L.x_fehler)
        kopiert_bis = gear.time() + 6
    end))
    for _, wahl in ipairs{'button', 'a', 'input'} do doc:on(wahl, 'mouseover', guard('hinweis', function(e) hinweis(e.current) end)) end
    doc:on('.teil', 'mouseover', guard('teil', function(e)
        local typ = tonumber(e.current:match('%d+'))
        if typ and typ ~= zeige then zeige = typ; doc:html('#einzelheit', einzelheit(typ)); doc:text('#hinweis', L.h_teil) end
    end))
end

local werte = {}
local function werte_von(typ)
    local m = werte[typ]
    if m ~= nil then return m end
    m = false
    local hex = gear.inv.type_record(typ)
    local satz = hex and #hex == 0x204 and gear.inv.unhex(hex:sub(0x101))
    local roh = satz and ui.item_tooltip_text(string.char(typ % 256, math.floor(typ / 256) % 256, 0, 0, 0, 0) .. satz)
    if roh then
        local z = {}
        for zeile in (roh .. '\n'):gmatch('([^\r\n]*)\r?\n') do
            local t, offen_farbe, i = {}, false, 1
            while i <= #zeile do
                local farbe = zeile:match('^\\[cw]%x%x(%x%x%x%x%x%x)', i)
                local bild = zeile:match('^\\g%x%x%x%x%x%x%x%x([%x ][%x ][%x ][%x ][%x ][%x ][%x ][%x ])', i)
                if farbe then
                    if offen_farbe then t[#t + 1] = '</span>' end
                    t[#t + 1] = '<span style="color: #' .. (farbe == '007700' and '58b058' or farbe) .. ';">'
                    offen_farbe, i = true, i + 10
                elseif bild then
                    local nr = tonumber((bild:gsub(' ', '')), 16)
                    if nr then t[#t + 1] = ('<img class="zeichen" src="gear:image/%d"/>'):format(nr) end
                    i = i + 18
                else
                    local bis = zeile:find('\\[cwg]%x%x%x%x', i + 1) or #zeile + 1
                    t[#t + 1] = esc(zeile:sub(i, bis - 1))
                    i = bis
                end
            end
            if offen_farbe then t[#t + 1] = '</span>' end
            if #t > 0 then z[#z + 1] = '<div class="wz">' .. table.concat(t) .. '</div>' end
        end
        if #z > 0 then m = table.concat(z) end
    end
    werte[typ] = m
    return m
end

local function zeichne_info()
    local r = zeige and reiter == 'album' and gear.settings.get('werte') and doc:query('#teil-' .. zeige)
    r = r and r:rect()
    if r then
        local mx, my = ui.mouse()
        if mx < r.x or mx > r.x + r.w or my < r.y or my > r.y + r.h then r, zeige = nil, nil end
    end
    local typ = r and zeige or nil
    if typ ~= info_typ then
        info_typ, info_neu = typ, 2
        local m = typ and werte_von(typ)
        doc:class('#info', 'an', m and true or false)
        doc:style('#info', 'visibility', 'hidden')
        doc:html('#info', m and m .. besitz_zeilen(typ) or '')
    elseif typ and info_neu > 0 then
        info_neu = info_neu - 1
        local k = doc:query('#info'):rect()
        if k and info_neu == 0 then
            local x = r.x + r.w + 10
            if x + k.w > 1010 then x = r.x - k.w - 10 end
            doc:style('#info', 'left', ('%ddp'):format(math.max(6, x)))
            doc:style('#info', 'top', ('%ddp'):format(math.max(6, math.min(r.y, 700 - k.h))))
            doc:style('#info', 'visibility', 'visible')
        end
    end
end

local meldungen, zettel, zettel_bis = {}, nil, 0
local function melde(neu, erster, held)
    if not gear.settings.get('meldung') or #neu == 0 then return end
    if #neu > 3 or erster and #neu > 1 then
        meldungen[#meldungen + 1] = {viele = true, t = L.neu, n = L.neu_viele:format(#neu), s = L.neu_viele_zeile:format(held)}
        return
    end
    for _, typ in ipairs(neu) do
        local s = S.von_typ[typ].set
        local n, von = S.zahl(s)
        meldungen[#meldungen + 1] = {typ = typ, t = n == von and L.neu_set or L.neu, n = S.teilname(typ), s = L.neu_zeile:format(S.setname(s), n, von)}
    end
end

local function zeichne_meldung()
    local jetzt = gear.time()
    if jetzt > zettel_bis then
        local m = table.remove(meldungen, 1)
        if not m then return end
        if not zettel then
            local fehler
            zettel, fehler = ui.rml.load('ui/neu.rml', {dp = true})
            if not zettel then gear.log('Album: ' .. tostring(fehler)); meldungen = {}; return end
        end
        zettel_bis = jetzt + 5
        zettel:class('#neu', 'viele', m.viele == true or not einzelspieler)
        zettel:html('#bild', m.typ and einzelspieler and ('<img src="gear:item/%d"/>'):format(m.typ) or '')
        zettel:text('#t', m.t); zettel:text('#n', m.n); zettel:text('#s', m.s)
    end
    zettel:draw({layer = 'hud'})
end

local aufgeschlagen = false
local function aufschlagen()
    gear.emit('ancaria.fenster', 'album')
    offen, schmutzig = true, true
    if aufgeschlagen then
        if filter.suche ~= '' then
            filter.suche = ''
            if doc then doc:value('#suche', '') end
            neue_liste(true)
        end
        return
    end
    aufgeschlagen = true
    neue_liste()
    local typ, zeit
    for t, f in pairs(S.datei.data.gefunden) do
        if S.von_typ[tonumber(t)] and (not zeit or f.z > zeit or f.z == zeit and tonumber(t) > typ) then typ, zeit = tonumber(t), f.z end
    end
    if typ then stelle = S.von_typ[typ].set.platz end
end
local function umschalten()
    if offen then return schliessen() end
    aufschlagen()
end

local function eintrag()
    gear.emit('ancaria.eintrag', {id = 'album', reihenfolge = 50, ereignis = 'ancaria.album.oeffnen',
        de = {titel = 'Sammelalbum', text = 'Alle 65 Item-Sets: was du schon gefunden hast und was noch fehlt.'},
        en = {titel = 'Collector\'s Album', text = 'All 65 item sets: what you have found and what is still missing.'}})
end
gear.on('load', guard('load', eintrag))
gear.on('ancaria.suche', guard('suche', eintrag))
gear.on('ancaria.album.oeffnen', guard('oeffnen', aufschlagen))
gear.on('ancaria.album.text', guard('text', function(antwort) if type(antwort) == 'table' then antwort.text, antwort.offen = tauschtext(), offen end end))
gear.keys.on('fenster', guard('taste', function() if offen or gear.world.hero() then umschalten() end end))

gear.on('savegame.changed', guard('stand', S.neuer_held))
gear.on('session.start', guard('start', S.neuer_held))
gear.on('ancaria.fenster', guard('platz', function(wer) if wer ~= 'album' and offen then schliessen() end end))
gear.on('session.stop', guard('stop', schliessen))
gear.on('unload', function() ui.capture_keys(false) end)
gear.on('settings.changed', guard('einstellung', function(id)
    if id == 'sprache' and doc then doc:close(); doc = nil end
    schmutzig = true
end))

local ruhe, war_tot = 0, false
gear.on('simulation.tick', guard('tick', function(dt)
    ruhe = ruhe + (tonumber(dt) or 0.1)
    if ruhe < 1.5 then return end
    ruhe = 0
    einzelspieler = gear.mp.mode() == 'single'
    local held_jetzt = W.hero()
    local tot = held_jetzt ~= nil and held_jetzt:is_dead()
    if tot and not war_tot and offen then schliessen() end
    war_tot = tot
    local neu, anders, erster, held = S.pruefen()
    if not neu then return end
    melde(neu, erster, held)
    if anders and offen then neue_liste(true); schmutzig = true end
end))

gear.on('draw', guard('draw', function(z)
    if type(z) ~= 'table' or z.mode ~= 'game' or z.exclusive or z.escape_menu then return end
    if not offen then return zeichne_meldung() end
    if not doc then lade(); if not doc then return end; schmutzig = true end
    if kopiert_bis > 0 and gear.time() > kopiert_bis then kopiert_bis = 0; doc:text('#kopiert', '') end
    ui.capture_keys(true)
    if ui.key_pressed('escape') or ui.back_pressed() then return schliessen() end
    if schmutzig then male(); sicht = 2 end
    doc:draw({layer = 'top'})
    if sicht > 0 then sicht = sicht - 1; if sicht == 0 and reiter == 'album' then in_sicht() end end
    zeichne_info()
end))

return {S = S, tauschtext = tauschtext}
