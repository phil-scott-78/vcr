# Env sets a variable for the session that the launched process can read.
# Used in: how--to/env-workdir.md
Output "env-vars.svg"

Use doc
Set Cols 80
Set Rows 8

Env DEMO_GREETING "hello from Env"
Type "echo $env:DEMO_GREETING"
Enter
Wait
