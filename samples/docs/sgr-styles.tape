# Every SGR text attribute rendered to SVG (replaces the old external vt-styles.ps1).
# Shows the engine's full style model surviving into the browserless SVG output.
# Used in: explanation/browserless-engine.md
Output "sgr-styles.svg"

Use doc
Set Theme "Default"
Set Mode static
Set Size fit
Set Padding 16
Set Cols 72
Set Rows 16
Set DisableCursor true

Exec demo sgr
