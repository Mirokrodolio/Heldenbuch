local DATEI = 'auftrag.json'
local letzte, beschaeftigt

local deutsch
local function sagt(de, en)
    local wahl = gear.settings.get('sprache')
    if wahl == 'auto' then
        if deutsch == nil then
            local t = gear.data.object_types
            local id = t:find('ORC_WARRIOR.GRN')
            local name = id and t:display_name(id)
            if name then deutsch = name == 'Orkkrieger' end
        end
        return deutsch == false and en or de
    end
    return wahl == 'en' and en or de
end

local function melde(titel, ...)
    if gear.settings.get('meldung') then gear.toast.show(titel, ...) end
end

local function auftrag()
    local text = gear.read(DATEI)
    if not text then return nil end
    local ok, a = pcall(gear.json.decode, text)
    if ok and type(a) == 'table' and type(a.id) == 'string' and a.nr then return a end
end

local function fenster()
    local o = {}
    gear.emit('mods.query', o)
    return o
end

local function warte(sekunden, fertig)
    local ende = gear.time() + sekunden
    while gear.time() < ende do
        if fertig() then return true end
        gear.wait(0.05)
    end
    return fertig()
end

local function neu_laden(id)
    local function mod() return gear.mods.get(id) end
    if not mod() then return nil, sagt('Diesen Mod kennt das Spiel noch nicht. Starte es einmal neu.', 'The game does not know this mod yet. Restart it once.') end
    if not gear.party.available() then return nil, sagt('Das geht nur im Einzelspieler mit einem Helden in der Welt.', 'This only works in single player with a hero in the world.') end
    local war_offen = fenster().open
    local function schalter()
        local o = fenster()
        return o.press and o.index and o.index.mods and o.index.mods[id] and o.index.mods[id].en, o
    end
    local offen_von_mir = false
    if not schalter() then
        gear.emit('mods.open', {})
        offen_von_mir = not war_offen
        warte(2, schalter)
    end
    local s, o = schalter()
    local gut
    if s then
        if mod().enabled then
            o.press(s)
            warte(2, function() return not mod().loaded end)
        end
        if not mod().enabled then o.press(s) end
        gut = warte(2, function() return mod().loaded or mod().state == 'error' end)
    end
    if offen_von_mir then
        o = fenster()
        if o.press then o.press('close') end
    end
    if gut then return true end
    return nil, sagt('Drück F11 und schalte ihn aus und wieder an.', 'Press F11 and switch it off and on.')
end

local function bring_hin(a)
    local held, ort = gear.world.hero(), a.ort
    if held and type(ort) == 'table' and ort[1] and gear.mp.mode() == 'single' then held:teleport(ort[1] + 4 * gear.world.TILE, ort[2] + 4 * gear.world.TILE, ort[3] or 0) end
end

local function bearbeite(a)
    local ok, grund = neu_laden(a.id)
    local m = gear.mods.get(a.id)
    local name = m and m.name or a.id
    if not ok then
        print('nicht neu geladen: ' .. a.id .. ': ' .. tostring(grund))
        melde(name, grund)
    elseif m.state == 'error' or m.errors > 0 then
        print('neu geladen mit Fehler: ' .. a.id)
        melde(name .. sagt(': Fehler', ': error'), sagt('Die Werkbank zeigt, in welcher Zeile.', 'The workbench shows the line.'))
    else
        print('neu geladen: ' .. a.id .. ' ' .. m.version)
        bring_hin(a)
        melde(name .. ' ' .. m.version, sagt('Neu geladen.', 'Reloaded.'))
    end
end

gear.on('load', function()
    local a = auftrag()
    letzte = a and a.nr or false
    if not a or not a.start or not a.ort or math.abs(os.time() - (a.zeit or 0)) > 900 then return end
    gear.task(function()
        if not gear.wait_until(function() return gear.world.hero() ~= nil end, 600) then return end
        gear.wait(1)
        bring_hin(a)
        a.start = false
        gear.save(DATEI, gear.json.encode(a))
    end)
end)

gear.every(0.5, function()
    if beschaeftigt or letzte == nil then return end
    local a = auftrag()
    if not a or a.nr == letzte then return end
    letzte = a.nr
    if not gear.settings.get('selbst') or a.id == gear.mod.id then return end
    beschaeftigt = true
    gear.task(function()
        local ok, err = pcall(bearbeite, a)
        beschaeftigt = nil
        if not ok then print('Fehler: ' .. tostring(err)) end
    end)
end)
