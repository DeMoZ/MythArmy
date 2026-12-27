#!/usr/bin/env bash
set -u
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../.." && pwd)"
branch=""
folder=""
dry=0
for arg in "$@"; do
  case "$arg" in
    --dry-run) dry=1 ;;
    dev|main) if [ -z "$branch" ]; then branch="$arg"; else folder="$arg"; fi ;;
    *) folder="$arg" ;;
  esac
done
if [ -z "$branch" ]; then
  echo "usage: deploy.sh <dev|main> [folder] [--dry-run]" >&2
  exit 2
fi
folder="${folder:-$root/Builds/WebGL/MythArmy}"
if ! bash "$here/check-build.sh" --with-login "$folder"; then
  echo "deploy stopped: the build check failed" >&2
  exit 1
fi
sha="$(cd "$root" && git rev-parse HEAD)"
cmd=(npx "wrangler${WRANGLER_VERSION:+@$WRANGLER_VERSION}" pages deploy "$folder" --project-name mytharmy --branch "$branch" --commit-hash "$sha")
if [ "$dry" = 1 ]; then
  printf '%q ' "${cmd[@]}"
  echo
  exit 0
fi
"${cmd[@]}"
