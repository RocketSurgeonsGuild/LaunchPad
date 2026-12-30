#!/usr/bin/env bash
# Moves what a branch still has in a folder that moved on main to where the folder is now (retired-folders.txt), and corrects the paths of
# LaunchPad.slnx. Run it after merging main into a branch from before the move; when there is nothing to move, it changes nothing.
#
# It never overwrites or loses a file: one that is at the new path too, with another content, stays where it is and the script fails.
set -euo pipefail

cd "$(git rev-parse --show-toplevel)"
list=build/scripts/retired-folders.txt
moved=0
left=0

# The entries as "old<tab>new", the longest old path first, so that a folder inside another one wins.
entries() {
  sed -e 's/#.*//' "$list" | awk -F ' *-> *' 'NF == 2 { gsub(/^ +| +$/, "", $1); gsub(/^ +| +$/, "", $2); print length($1) "\t" $1 "\t" $2 }' | sort -rn | cut -f 2-
}

# move <old path> <new path> <tracked|untracked>
move() {
  if [ -e "$2" ]; then
    if cmp -s "$1" "$2"; then
      if [ "$3" = tracked ]; then git rm -q --force -- "$1"; else rm -- "$1"; fi
      echo "$1: removed, as $2 is the same file"
      moved=$((moved + 1))
    else
      echo "$1: not moved, as $2 is another file; put what you need of it there and delete it" >&2
      left=$((left + 1))
    fi
    return
  fi
  mkdir -p "$(dirname "$2")"
  if [ "$3" = tracked ]; then git mv -- "$1" "$2"; else mv -- "$1" "$2"; fi
  echo "$1 -> $2"
  moved=$((moved + 1))
}

while IFS=$'\t' read -r old new; do
  while IFS= read -r -d '' file; do
    # deleted, and not staged yet
    if [ -e "$file" ] || [ -L "$file" ]; then move "$file" "$new/${file#"$old"/}" tracked; fi
  done < <(git --literal-pathspecs ls-files -z -- "$old/")
  while IFS= read -r -d '' file; do
    move "$file" "$new/${file#"$old"/}" untracked
  done < <(git --literal-pathspecs ls-files -z --others --exclude-standard -- "$old/")

  if grep -qF "\"$old/" LaunchPad.slnx; then
    OLD="\"$old/" NEW="\"$new/" perl -pi -e 's/\Q$ENV{OLD}\E/$ENV{NEW}/g' LaunchPad.slnx
    echo "LaunchPad.slnx: $old/ is $new/"
    moved=$((moved + 1))
  fi
  # bin, obj and other ignored files: nothing the script can judge
  if [ -d "$old" ] && [ -n "$(git --literal-pathspecs ls-files --others -- "$old/" | head -n 1)" ]; then
    echo "$old still has files Git ignores, such as bin and obj; delete the folder when you need none of them"
  fi
done < <(entries)

if [ "$moved" -gt 0 ]; then echo "Build and test the branch before you commit: a relative path in a moved project, or to it, can still be the old one."; fi
if [ "$left" -gt 0 ]; then exit 1; fi
