# Size grid (the default): renders the full Cols x Rows viewport, blank rows included.
# Animated mode — in Mode static the SVG is always cropped to content, so grid vs fit
# only differs here. Used in: how--to/static-widgets.md (the three-up comparison)
Output "size-grid.svg"

Use doc
Set Size grid
Set Cols 60
Set Rows 24
Set DisableCursor true

Exec demo table
Wait
