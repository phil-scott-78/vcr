# Size fit-height: crops the HEIGHT to content but keeps the full Cols width, so a
# batch of screenshots scales to a uniform apparent font size. (fit-rows is an alias;
# the hyphen form must be quoted.) Used in: how--to/static-widgets.md
Output "size-fit-height.svg"

Use doc
Set Size "fit-height"
Set Cols 60
Set Rows 24
Set DisableCursor true

Exec demo table
Wait
