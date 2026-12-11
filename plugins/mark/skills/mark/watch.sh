#!/usr/bin/env bash
# Event stream for the Monitor tool: one line per new mark in the session's folder.
#   bash watch.sh "<session mark folder, Windows path>"
# Emits:  MARK <id>  |  LISTENER-STOPPED  |  LISTENER-MOVED <other folder>
dir="$(cygpath -u "$1")"
root="$(cygpath -u "$USERPROFILE")/.claude/marks"
i=0
while true; do
  for f in "$dir"/[0-9]*.json; do
    [ -e "$f" ] || continue
    seen="${f%.json}.seen"
    [ -e "$seen" ] && continue
    : > "$seen"
    echo "MARK $(basename "$f" .json)"
  done
  if [ $((i % 5)) -eq 0 ]; then
    if [ ! -f "$root/listener.pid" ]; then echo "LISTENER-STOPPED"; exit 0; fi
    t="$(cut -d'|' -f1 < "$root/listener.target" 2>/dev/null | tr -d '\r\n')"
    if [ -n "$t" ] && ! [ "$(cygpath -u "$t")" -ef "$dir" ]; then echo "LISTENER-MOVED $t"; exit 0; fi
  fi
  i=$((i + 1))
  sleep 1
done
