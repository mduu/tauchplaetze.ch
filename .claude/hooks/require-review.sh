#!/usr/bin/env bash

# Erinnert vor `git push` an einen fehlenden /review. Blockiert nie.
# Geprüft wird HEAD im Verzeichnis, in dem der Push läuft (`cwd` des Hooks, `cd <dir> &&`,
# `git -C <dir>`) – nicht der Checkout der Session. So stimmt die Prüfung auch in einem Worktree.
# Der Vermerk listet je Zeile einen geprüften Commit; alle Worktrees teilen ihn.

set -uo pipefail

push_dir=$(python3 -c '
import json, os, shlex, sys

data = json.load(sys.stdin)
command = data.get("tool_input", {}).get("command", "")
directory = data.get("cwd") or os.getcwd()

def resolve(base, path):
    return os.path.normpath(os.path.join(base, os.path.expanduser(path)))

try:
    lexer = shlex.shlex(command, posix=True, punctuation_chars=";&|()")
    lexer.whitespace_split = True
    tokens = list(lexer)
except ValueError:
    sys.exit(0)

segments, current = [], []
for token in tokens:
    if token and all(c in ";&|()" for c in token):
        segments.append(current)
        current = []
    else:
        current.append(token)
segments.append(current)

for segment in segments:
    if segment[:1] == ["rtk"]:
        segment = segment[1:]
    if segment[:1] == ["cd"]:
        directory = resolve(directory, segment[1]) if len(segment) > 1 else os.path.expanduser("~")
        continue
    if segment[:1] != ["git"]:
        continue
    git_dir, index = directory, 1
    while index < len(segment) and segment[index].startswith("-"):
        option = segment[index]
        if option == "-C" and index + 1 < len(segment):
            git_dir = resolve(git_dir, segment[index + 1])
            index += 2
        elif option == "-c" and index + 1 < len(segment):
            index += 2
        else:
            index += 1
    if index < len(segment) and segment[index] == "push":
        print(git_dir)
        sys.exit(0)
' 2>/dev/null || true)

if [[ -z "$push_dir" ]]; then
  exit 0
fi

marker="$(git -C "$push_dir" rev-parse --path-format=absolute --git-common-dir 2>/dev/null)/tauchplaetze-review-ok"
head=$(git -C "$push_dir" rev-parse HEAD 2>/dev/null || true)

if [[ -n "$head" && -f "$marker" ]] && grep -Fxq "$head" "$marker"; then
  exit 0
fi

message="Kein bestandener /review für diesen Stand (${head:0:7} in ${push_dir}). Der Push läuft trotzdem – Claude weist Marc darauf hin und holt den Review nach."
python3 -c 'import json,sys; m=sys.argv[1]; print(json.dumps({"systemMessage": m, "hookSpecificOutput": {"hookEventName": "PreToolUse", "additionalContext": m}}))' "$message"
exit 0
