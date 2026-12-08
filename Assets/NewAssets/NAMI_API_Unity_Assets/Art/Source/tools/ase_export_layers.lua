-- Export every cel of every layer as a full-canvas RGBA PNG (no compositing with other layers).
-- Output: <out>/<layer name with spaces/slashes as _>__<frame index 0-based>__<duration ms>.png
local spr = app.activeSprite
local out = app.params["out"]
for _, l in ipairs(spr.layers) do
  if not l.isGroup then
    for _, c in ipairs(l.cels) do
      local img = Image(spr.spec)
      img:clear()
      img:drawImage(c.image, c.position)
      local name = l.name:gsub("[ /]", "_")
      local f = c.frameNumber
      img:saveAs(out .. "/" .. name .. "__" .. string.format("%02d", f - 1) .. "__" .. math.floor(spr.frames[f].duration * 1000) .. ".png")
    end
  end
end
