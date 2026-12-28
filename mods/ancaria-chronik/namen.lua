local N = {}

local gemerkt = {}
function N.schluessel(name)
    local h = gemerkt[name]
    if h then return h end
    h = 0
    for i = 1, #name do
        local c = name:byte(i)
        if c >= 97 and c <= 122 then c = c - 32 end
        local s = (c + h * 113) % 4294967296
        if s >= 2147483648 then s = s - 4294967296 end
        h = math.fmod(s, 999999991)
    end
    h = h % 2147483648 + 2147483648
    gemerkt[name] = h
    return h
end

function N.text(name)
    local t = gear.text.get(N.schluessel(name))
    if not t then return nil end
    t = gear.fmt.plain(t, true)
    return t and t:gsub('%s+$', '') or nil
end

local deutsch
function N.sprache()
    local wahl = gear.settings.get('sprache')
    if wahl == 'de' or wahl == 'en' then return wahl end
    if deutsch == nil then
        local t = gear.data.object_types
        local id = t:find('ORC_WARRIOR.GRN')
        local name = id and t:display_name(id)
        if not name then return 'de' end
        deutsch = name == 'Orkkrieger'
    end
    return deutsch and 'de' or 'en'
end

return N
