# Typing cadence: Set TypingSpeed sets the default; Type@ overrides it for one command.
# Used in: tutorials/typing-demo.md, how--to/keyboard-input.md
Output "typing-speed.svg"

Use doc
Set Cols 80
Set Rows 10
Set TypingSpeed 35ms

Type "echo 'default cadence'"
Enter
Wait
Sleep 600ms
Type@180ms "echo 'slow, deliberate cadence'"
Enter
Wait
