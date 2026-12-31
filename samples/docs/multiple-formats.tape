# One tape -> every format. SVG/PNG need no external tools; GIF needs FFmpeg.
# Used in: how--to/multiple-formats.md
Output "multiple-formats.svg"
Output "multiple-formats.gif"
Output "multiple-formats.png"

Use doc
Set TransparentBackground false
Set Cols 88
Set Rows 10

Run "echo 'one .tape -> SVG, GIF, MP4, WebM, PNG'"
