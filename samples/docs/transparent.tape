# TransparentBackground: the recording shows through the page's own background.
# Emitted as SVG (real alpha) and PNG (real alpha). Used in: how--to/transparency.md
Output "transparent.svg"
Output "transparent.png"

Use doc
Set Theme "Tokyo Night"
Set Mode static
Set Size fit
Set Padding 24
Set Cols 56
Set Rows 14
Set TransparentBackground true
Set DisableCursor true

Exec demo hero
