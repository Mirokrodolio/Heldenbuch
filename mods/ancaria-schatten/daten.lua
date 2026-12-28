local K = require('kern')
local M = {}
local HOECHSTENS = 200

local function zahl(v, a, b, sonst)
    v = tonumber(v)
    if not v or v ~= v then return sonst end
    return math.floor(math.max(a, math.min(b, v)))
end

local function pruefen(t)
    local neu = {trophaeen = {}, erlebt = {}, farbe = 1, spruch = ''}
    if type(t) ~= 'table' then return neu end
    neu.farbe = zahl(t.farbe, 1, 6, 1)
    neu.spruch = K.saeubern(t.spruch, K.MAX_SPRUCH)
    for _, e in ipairs(type(t.trophaeen) == 'table' and t.trophaeen or {}) do
        local d = type(e) == 'table' and K.entpacken(e.code)
        if d and d.art == 'schatten' and #neu.trophaeen < HOECHSTENS then
            neu.trophaeen[#neu.trophaeen + 1] = {code = e.code, zeit = zahl(e.zeit, 0, 7200, 0), datum = zahl(e.datum, 0, 4102444800, 0), siege = zahl(e.siege, 1, 99999, 1),
                held = K.text_ok(e.held, K.MAX_NAME) or '?', klasse = zahl(e.klasse, 1, 9, 1), stufe = zahl(e.stufe, 1, 255, 1)}
        end
    end
    for _, e in ipairs(type(t.erlebt) == 'table' and t.erlebt or {}) do
        local d = type(e) == 'table' and K.entpacken(e.code)
        if d and d.art == 'antwort' and #neu.erlebt < HOECHSTENS then neu.erlebt[#neu.erlebt + 1] = {code = e.code, datum = zahl(e.datum, 0, 4102444800, 0)} end
    end
    return neu
end

M.datei = gear.store.file('schatten.json', {}, {every = 5, check = pruefen})
if type(M.datei.data.trophaeen) ~= 'table' then M.datei.data = pruefen(M.datei.data) end

function M.merken(farbe, spruch)
    local t = M.datei.data
    if t.farbe == farbe and t.spruch == spruch then return end
    t.farbe, t.spruch = farbe, spruch
    M.datei:changed()
end

function M.trophaee(code, zeit, held)
    local liste = M.datei.data.trophaeen
    local e
    for i, t in ipairs(liste) do if t.code == code then e = table.remove(liste, i); break end end
    if e then
        e.siege = e.siege + 1
        if zeit < e.zeit then e.zeit, e.held, e.klasse, e.stufe = zeit, held.name, held.klasse, held.stufe end
        e.datum = os.time()
    else
        e = {code = code, zeit = zeit, datum = os.time(), siege = 1, held = held.name, klasse = held.klasse, stufe = held.stufe}
    end
    table.insert(liste, 1, e)
    while #liste > HOECHSTENS do table.remove(liste) end
    M.datei:changed(); M.datei:save()
end

function M.nachricht(code)
    local liste = M.datei.data.erlebt
    for _, e in ipairs(liste) do if e.code == code then return false end end
    table.insert(liste, 1, {code = code, datum = os.time()})
    while #liste > HOECHSTENS do table.remove(liste) end
    M.datei:changed(); M.datei:save()
    return true
end

return M
