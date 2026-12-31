# FontFamily: the raster (GIF) path loads the named system font; SVG only NAMES the
# family, so a viewer lacking it falls back. Used in: how--to/raster-styling.md
Output "font-compare.svg"
Output "font-compare.gif"

Use doc
Set FontFamily "Cascadia Mono"
Set TransparentBackground false
Set Cols 72
Set Rows 8

Run "echo 'AaBbGg 0123 -> {} [] () => != >='"
