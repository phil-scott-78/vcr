# Tutorial "Build a Doc Widget": Mode static + Size fit + Padding -> a crisp,
# embeddable single-frame SVG of a colorized table. No animation, no command echo.
# Used in: tutorials/build-a-doc-widget.md, how--to/static-widgets.md
Output "doc-widget.svg"

Use doc
Set Mode static            # run Exec, let it settle, emit one static frame
Set Size fit               # crop the SVG to the measured content extent
Set Padding 24
Set Cols 64
Set Rows 24                # over-provisioned; Size fit trims the blank rows
Set DisableCursor true

Exec demo table
