local world = gear.world
local STANDS = world.FLAGS.behavior.STANDS_800
local LOOK = {[0] = {1, 1}, {0, 1}, {-1, 1}, {-1, 0}, {-1, -1}, {0, -1}, {1, -1}, {1, 0}}
local TRADE = {trader = 'MERCHANT', smith = 'SMITH', master = 'COMBAT_MASTER'}
local WINDOWS = {trader = 'UI_WND_MERCHANT', smith = 'UI_WND_BLACKSMITH', master = 'UI_WND_MASTER'}
local STOP_AT, GO_AT, PATIENCE = 170, 260, 12
local HUNT_FROM, GIVE_UP = 2500, 700

local Life = {}
Life.__index = Life

local function new(options)
    options.state = {}
    options.beaten = options.beaten or {data = {}, changed = function() end}
    return setmetatable(options, Life)
end

local function away(x, y, a, b) return math.sqrt((x - a) ^ 2 + (y - b) ^ 2) end
local function has_route(figure) return figure.route ~= nil and figure.route[1] ~= nil end
local function stand(creature, on) creature:set_flags('behavior', on and STANDS or 0, on and 0 or STANDS) end
local function turn(creature, dx, dy)
    local x, y = creature:position()
    creature:order_move(x + dx * 20, y + dy * 20)
    creature:order_stop()
end

function Life:name_text(figure)
    local key, name = self.prefix .. figure.id, figure.name or gear.data.object_types:label(figure.type)
    if not figure.says then return gear.text.key(key, name) end
    return gear.npc.define(key, {type = figure.type, name = name, dialog = {start = 'hello',
        pages = {hello = {text = figure.says, options = {{label = self.farewell, close = true}}}}}}).name_text
end

local function at_peace(creature)
    local hero, x, y, layer = world.hero(), creature:position()
    local others = world.creatures_near(x, y, 900, {layer = layer, limit = 40})
    for _, side in ipairs({3, 4, 7, 0}) do
        creature:set_allegiance{faction = side, aggressive = false}
        local quarrel = creature:is_enemy(hero) or hero:is_enemy(creature)
        for _, other in ipairs(others) do
            quarrel = quarrel or hero:is_enemy(other) and (creature:is_enemy(other) or other:is_enemy(creature))
        end
        if not quarrel then return end
    end
    creature:set_allegiance{faction = 3, aggressive = false}
end

function Life:put(figure)
    local state, name, creature, problem = {at = 1, step = 1}, self:name_text(figure), nil, nil
    self.state[figure.id] = state
    if figure.says then
        creature, problem = gear.npc.spawn(self.prefix .. figure.id, figure.x, figure.y, {layer = figure.layer})
        if creature then creature:set_temporary(true) end
    else
        creature, problem = world.spawn(figure.type, figure.x, figure.y, {layer = figure.layer, temporary = true})
    end
    if not creature then
        state.failed = tostring(problem)
        return print(figure.id .. ': ' .. state.failed)
    end
    creature:set_name_text(name)
    state.creature, state.key = creature, creature:name_key()
    if figure.kind == 'enemy' then
        local hero, power = world.hero(), self.strength and self.strength[figure.strength]
        creature:set_level(figure.level and figure.level > 0 and figure.level or hero:level())
        creature:set_allegiance{aggressive = true}
        for _, side in ipairs({12, 13, 2, 5}) do
            if creature:is_enemy(hero) then break end
            creature:set_allegiance{faction = side, aggressive = true}
        end
        if power then creature:set_modifiers{health = power.health, damage = power.damage} end
    else
        at_peace(creature)
        state.safe = true
        if TRADE[figure.kind] then creature:set_flags('state', world.FLAGS.state[TRADE[figure.kind]]) end
    end
    stand(creature, true)
    turn(creature, LOOK[figure.facing][1], LOOK[figure.facing][2])
    state.rest = gear.time() + math.max(figure.pause or 0, 1)
end

function Life:creature(figure)
    local state = self.state[figure.id]
    local creature = state and state.creature
    return creature and creature:exists() and creature:name_key() == state.key and creature or nil
end
function Life:place()
    self.state = {}
    local count = 0
    for _, figure in ipairs(self.figures) do
        if not self.beaten.data[figure.id] then self:put(figure) end
        if self:creature(figure) then count = count + 1 end
    end
    return count
end

local corner = math.random(0, 2703)
function Life:take_all()
    local talk = gear.npc.dialog_state()
    if talk then gear.npc.close() end
    for _, figure in ipairs(self.figures) do
        local creature, state = self:creature(figure), self.state[figure.id]
        if not creature and state and state.body and state.body:exists() and state.body:name_key() == state.key then creature = state.body end
        if creature then
            corner = (corner + 1) % 2704
            creature:teleport((6340.5 + corner % 52) * world.TILE, (6340.5 + math.floor(corner / 52)) * world.TILE, 0)
            if figure.says then gear.npc.remove(creature) else creature:remove() end
        end
    end
    self.state = {}
end

local function point(figure, n)
    if n == 1 then return figure.x, figure.y end
    return figure.route[n - 1][1], figure.route[n - 1][2]
end
local function next_point(figure, state)
    local count = #figure.route + 1
    if not figure.back then return state.at % count + 1 end
    if state.at >= count then state.step = -1 elseif state.at <= 1 then state.step = 1 end
    return state.at + state.step
end

local function meets_hero(figure, state, creature, distance, now)
    if not figure.says and not TRADE[figure.kind] then return false end
    local talk = gear.npc.dialog_state()
    if talk and talk.creature and talk.creature.id == creature.id or TRADE[figure.kind] and distance < GO_AT and gear.ui.window_open(WINDOWS[figure.kind]) then
        state.met = now
        return true
    end
    if distance > GO_AT then state.met = nil elseif distance < STOP_AT then state.met = state.met or now end
    return state.met ~= nil and now - state.met < PATIENCE
end

local function arrive(figure, state, creature, now)
    state.at, state.to, state.since, state.tries = state.to, nil, nil, 0
    if not has_route(figure) then state.at = 1 end
    if has_route(figure) and (figure.pause or 0) == 0 then return end
    creature:order_stop()
    stand(creature, true)
    if state.at == 1 then turn(creature, LOOK[figure.facing][1], LOOK[figure.facing][2]) end
    state.rest = now + (figure.pause or 0)
end

function Life:walk(figure, state, creature, hero, now)
    local distance = hero:distance(creature)
    if not distance or distance > 3000 then state.since = nil return end
    if meets_hero(figure, state, creature, distance, now) then
        if not state.held then
            state.held = true
            creature:order_stop()
            stand(creature, true)
            local x, y = hero:position()
            local a, b = creature:position()
            turn(creature, (x - a) / distance, (y - b) / distance)
        end
        return
    end
    if state.held then state.held, state.since = nil, nil end
    if state.rest and now < state.rest then return end
    state.rest = nil
    if not state.to then
        if not has_route(figure) then return end
        state.to, state.since = next_point(figure, state), nil
    end
    local x, y = creature:position()
    local to_x, to_y = point(figure, state.to)
    local left = away(x, y, to_x, to_y)
    local stops = not has_route(figure) or (figure.pause or 0) > 0
    if left <= (stops and 6 or figure.run and 50 or 22) then return arrive(figure, state, creature, now) end
    local function go()
        stand(creature, false)
        creature:order_move(to_x, to_y)
        creature:gait(figure.run and 2 or 1)
    end
    if not state.since then
        state.since, state.x, state.y, state.tries, state.way = now, x, y, 0, 0
        return go()
    end
    if now - state.since < 0.8 then return end
    local moved = away(x, y, state.x, state.y)
    state.since, state.x, state.y = now, x, y
    if moved > 25 then
        state.way = state.way + moved
        if state.way > 200 then state.tries = 0 end
        return
    end
    state.way, state.tries = 0, state.tries + 1
    if left < 70 and state.tries >= 2 then return arrive(figure, state, creature, now) end
    if state.tries < 4 then return go() end
    local from, to = state.at, state.to
    if figure.back then state.step = -state.step elseif has_route(figure) then state.at = to end
    creature:order_stop()
    stand(creature, true)
    state.to, state.since, state.rest = nil, nil, now + 3
    if self.on_blocked then self.on_blocked(figure, from, to) end
end

function Life:enemy(figure, state, creature, hero, now)
    local beaten = self.beaten.data[figure.id]
    if beaten then
        local minutes = figure.returns or 0
        if minutes > 0 and type(beaten) == 'number' and os.time() - beaten >= minutes * 60 then
            self.beaten.data[figure.id] = nil
            self.beaten:changed()
            self:put(figure)
        end
        return
    end
    if creature and creature:is_dead() or not creature and state.near then
        self.beaten.data[figure.id] = os.time()
        self.beaten:changed()
        self.state[figure.id] = {at = 1, step = 1, body = creature, key = state.key}
        return
    end
    if not creature then return not state.failed and self:put(figure) end
    local distance, _, _, layer = hero:distance(creature), hero:position()
    local reach = figure.hunts and HUNT_FROM or self.attack_from
    state.near = distance and distance < 2500
    if distance and distance <= reach + (state.fight and GIVE_UP or 0) and layer == figure.layer and not hero:is_dead() then
        if not state.fight then stand(creature, false) end
        state.fight = state.fight or 0
        if now - state.fight > 1.5 then
            state.fight = now
            creature:order_attack(hero)
        end
    elseif state.fight then
        state.fight, state.to, state.since, state.rest = nil, state.to or state.at, nil, nil
    end
end

function Life:tick()
    local hero, now = world.hero(), gear.time()
    if not hero then return end
    local look = now >= (self.look or 0)
    if look then self.look = now + 0.5 end
    for _, figure in ipairs(self.figures) do
        local state = self.state[figure.id]
        if not state then state = {at = 1, step = 1} self.state[figure.id] = state end
        if look then
            local creature = self:creature(figure)
            if figure.kind == 'enemy' then self:enemy(figure, state, creature, hero, now)
            elseif not creature and not state.failed then self:put(figure) end
            state = self.state[figure.id]
        end
        if not state.fight and (state.to or has_route(figure)) then
            local creature = self:creature(figure)
            if creature and not creature:is_dead() then self:walk(figure, state, creature, hero, now) end
        end
    end
end

function Life:of(id)
    for _, figure in ipairs(self.figures) do
        local state = self.state[figure.id]
        if state and state.creature and state.creature.id == id and self:creature(figure) then return figure, state end
    end
end
function Life:safe(id)
    local figure, state = self:of(id)
    return figure ~= nil and state.safe == true
end

return new
