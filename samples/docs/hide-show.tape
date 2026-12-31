# Hide pauses frame capture so noisy setup never appears; Show resumes it. The commands
# still run while hidden. Hide only stops the camera, not the shell, so the setup output stays
# painted on the grid — a `clear` before Show wipes it, so the recording opens on a clean prompt.
# Used in: how--to/hide-setup.md
Output "hide-show.svg"

Use doc
Set Cols 80
Set Rows 12

Hide
Type "echo 'noisy setup: $env:TOKEN = ...'"
Enter
Wait
Type "echo 'more setup we do not want on camera'"
Enter
Wait
Type "clear"
Enter
Wait                       # let the cleared prompt settle while still hidden
Show
Type "echo 'clean result'"
Enter
Wait
