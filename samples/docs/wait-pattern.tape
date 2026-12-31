# A small CLI does some setup work, then asks for a project name. The tape can't type the answer
# until the prompt is on screen — and the setup takes an unpredictable beat — so it Waits for the
# prompt, types a response, then Waits for the confirmation. Used in: how--to/waiting.md
Output "wait-pattern.svg"

Use doc
Set Cols 80
Set Rows 14

Exec demo ask
Wait+Screen /Project name/     # block until the prompt appears (the setup work finished)
Type "vcr-demo"
Enter
Wait+Screen /Created project/  # block until the result is printed
Sleep 600ms
