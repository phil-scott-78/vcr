# WebM (VP9, yuva420p) keeps transparency; MP4 (H.264, yuv420p) is opaque.
# Used in: how--to/transparency.md, reference/output-formats.md
Output "transparency.webm"
Output "transparency.mp4"

Use doc
Set Theme "Tokyo Night"
Set TransparentBackground true
Set Cols 56
Set Rows 14

Exec demo hero
Wait
