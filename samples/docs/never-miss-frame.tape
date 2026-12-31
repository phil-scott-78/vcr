# A fast in-place TUI redraw a periodic sampler would miss; event-driven capture keeps
# every transient state. Used in: explanation/capture-finishes.md
Output "never-miss-frame.svg"

Use doc
Set Cols 72
Set Rows 14

Exec demo "live --fast --steps 30"
Wait+Screen /Pipeline complete/
