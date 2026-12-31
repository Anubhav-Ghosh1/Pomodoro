#!/usr/bin/env bash
# Uploads the locally built APK to the "apk" branch; GitHub then puts it on the download page.
# That branch only ever holds one commit, so old APKs don't pile up in the repository.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
apk="${1:-PomodoroGarden/Builds/PomodoroGarden-test.apk}"
flow=.github/workflows/android.yml
[ -f "$apk" ] || { echo "No APK at $apk. Build it in Unity first."; exit 1; }
[ "$(wc -c < "$apk")" -lt 100000000 ] || { echo "GitHub refuses files over 100 MB."; exit 1; }

tree() { git mktree; }
flow_dir=$(printf '100644 blob %s\tandroid.yml\n' "$(git hash-object -w "$flow")" | tree)
github_dir=$(printf '040000 tree %s\tworkflows\n' "$flow_dir" | tree)
root=$(printf '040000 tree %s\t.github\n100644 blob %s\tPomodoroGarden.apk\n' "$github_dir" "$(git hash-object -w --no-filters "$apk")" | tree)
commit=$(git commit-tree "$root" -m "Test APK from $(git rev-parse --short HEAD)")
git push --force origin "$commit:refs/heads/apk"
echo "Uploaded. The download link updates in under a minute."
