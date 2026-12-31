# Arrow-key navigation reaching a real TUI (a Spectre SelectionPrompt via vcrdemo).
# Used in: how--to/keyboard-input.md
Output "prompt-nav.svg"

Use doc
Set Cols 64
Set Rows 12

Exec demo prompt
Sleep 1s
Down
Sleep 400ms
Down
Sleep 400ms
Enter
Wait+Screen /Selected/
