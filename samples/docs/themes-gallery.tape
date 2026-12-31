# Same palette swatch rendered across every built-in theme via --set Theme=NAME
# (the render script loops the themes). Mode static -> one crisp frame per theme,
# showing the theme's own background. Used in: how--to/themes.md
Output "themes-gallery.svg"

Use doc
Set TransparentBackground false   # show each theme's own background
Set Mode static
Set Size fit
Set Padding 16
Set Cols 64
Set Rows 16
Set DisableCursor true

Exec demo palette
