# MaxColors: a small GIF palette bands a smooth truecolor ramp (and is clamped to a
# floor of 4 at encode time). Used in: how--to/multiple-formats.md, reference/ffmpeg-options.md
Output "gradient-banding.gif"

Use doc
Set TransparentBackground false
Set MaxColors 8
Set Cols 80
Set Rows 8

Exec demo gradient
Wait
