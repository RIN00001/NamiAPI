local spr = app.activeSprite
local function walk(layers, path)
  for _, l in ipairs(layers) do
    local p = path .. "/" .. l.name
    local cels = 0
    if not l.isGroup then for _, c in ipairs(l.cels) do cels = cels + 1 end end
    print((l.isGroup and "G " or "L ") .. p .. " vis=" .. tostring(l.isVisible) .. " cels=" .. cels .. " op=" .. tostring(l.opacity))
    if l.isGroup then walk(l.layers, p) end
  end
end
walk(spr.layers, "")
for _, t in ipairs(spr.tags) do print("TAG " .. t.name .. " " .. t.fromFrame.frameNumber .. "-" .. t.toFrame.frameNumber) end
