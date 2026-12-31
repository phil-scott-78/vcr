# Exec drives the vcrdemo progress bar (a build-like flow) as a hidden foreground
# process; the launch line is never echoed. Used in: tutorials/exec-commands.md
Output "exec-progress.svg"

Use doc
Set Cols 72
Set Rows 12

Exec demo "progress --steps 30 --delay 70"
Wait+Screen /Build succeeded/
