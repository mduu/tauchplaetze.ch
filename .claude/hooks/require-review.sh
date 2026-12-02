#!/usr/bin/env bash

# Erinnert vor `git push` an einen fehlenden /review. Blockiert nie.
# Prüft HEAD im Verzeichnis des Push (nicht im Checkout der Session), damit Worktrees stimmen.

set -uo pipefail

hook_input=$(cat)
session_dir=$(printf '%s' "$hook_input" | python3 -c 'import json,sys; print(json.load(sys.stdin).get("cwd") or "")' 2>/dev/null || true)

push_dir=$(printf '%s' "$hook_input" | python3 -c '
import json, os, shlex, sys

data = json.load(sys.stdin)
command = data.get("tool_input", {}).get("command", "")
directory = data.get("cwd") or os.getcwd()

def resolve(base, path):
    return os.path.normpath(os.path.join(base, os.path.expanduser(path)))

try:
    lexer = shlex.shlex(command, posix=True, punctuation_chars=";&|()\n")
    lexer.whitespace = " \t\r"
    lexer.whitespace_split = True
    tokens = list(lexer)
except ValueError:
    if "git" in command and "push" in command:
        print(directory)
    sys.exit(0)

segments, current = [], []
for token in tokens:
    if token and all(c in ";&|()\n" for c in token):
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
if [[ -z "$head" && -n "$session_dir" ]]; then
  push_dir=$session_dir
  marker="$(git -C "$push_dir" rev-parse --path-format=absolute --git-common-dir 2>/dev/null)/tauchplaetze-review-ok"
  head=$(git -C "$push_dir" rev-parse HEAD 2>/dev/null || true)
fi

if [[ -n "$head" && -f "$marker" ]] && grep -Fxq "$head" "$marker"; then
  exit 0
fi

message="Kein bestandener /review für diesen Stand (${head:0:7} in ${push_dir}). Der Push läuft trotzdem – Claude weist Marc darauf hin und holt den Review nach."
python3 -c 'import json,sys; m=sys.argv[1]; print(json.dumps({"systemMessage": m, "hookSpecificOutput": {"hookEventName": "PreToolUse", "additionalContext": m}}))' "$message"
exit 0
