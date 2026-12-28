local H = {}
local function schluessel(name)
    local h = 0
    for i = 1, #name do
        local c = name:byte(i)
        if c >= 0x61 and c <= 0x7A then c = c - 0x20 end
        local s = (c + h * 113) % 4294967296
        if s >= 2147483648 then s = s - 4294967296 end
        local r = math.abs(s) % 999999991
        h = s < 0 and -r or r
    end
    return h % 2147483648
end
function H.region(kreatur)
    local r = gear.data.regions:of_creature(kreatur)
    if not r or r.name == '' then return nil end
    return gear.text.get(schluessel(r.name) + 2147483648) or nil
end
return H
