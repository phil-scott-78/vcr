# PlaybackSpeed re-times the GIF without re-recording (2.0 = twice as fast).
# Used in: how--to/multiple-formats.md
Output "playback-speed.gif"

Use doc
Set TransparentBackground false
Set PlaybackSpeed 2.0
Set Cols 72
Set Rows 12

Exec demo "progress --steps 30 --delay 70"
Wait+Screen /Build succeeded/
