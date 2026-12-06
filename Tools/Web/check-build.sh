#!/usr/bin/env bash
set -u
folder=""
login=0
for arg in "$@"; do
  case "$arg" in
    --with-login) login=1 ;;
    *) folder="$arg" ;;
  esac
done
if [ -z "$folder" ]; then
  echo "usage: check-build.sh <folder> [--with-login]" >&2
  exit 2
fi
problems=0
fail() {
  echo "check-build: $1"
  problems=$((problems + 1))
}
[ -d "$folder" ] || { echo "check-build: $folder is not a folder"; exit 1; }
[ -f "$folder/index.html" ] || fail "index.html is missing"
if [ -f "$folder/_headers" ]; then
  grep -q 'Referrer-Policy: no-referrer' "$folder/_headers" || fail "_headers has no Referrer-Policy: no-referrer line"
  grep -q 'Content-Security-Policy: frame-ancestors' "$folder/_headers" || fail "_headers has no frame-ancestors line"
  grep -q 'Content-Encoding: br' "$folder/_headers" || fail "_headers has no Content-Encoding: br line"
else
  fail "_headers is missing"
fi
if [ -d "$folder/Build" ]; then
  while IFS= read -r file; do
    name="$(basename "$file")"
    case "$name" in
      *.unityweb) fail "Build/$name is a .unityweb file" ;;
      *.loader.js)
        echo "$name" | grep -Eq '^[0-9a-f]{32}\.loader\.js$' || fail "Build/$name is not named by hash"
        ;;
      *.br)
        echo "$name" | grep -Eq '^[0-9a-f]{32}\.(framework\.js|wasm|data)\.br$' || fail "Build/$name is not a hashed framework, wasm or data file"
        ;;
      *.wasm|*.data) fail "Build/$name is uncompressed" ;;
      *) fail "Build/$name is not an expected build file" ;;
    esac
  done < <(find "$folder/Build" -type f)
  ls "$folder"/Build/*.loader.js > /dev/null 2>&1 || fail "Build/ has no loader"
  ls "$folder"/Build/*.wasm.br > /dev/null 2>&1 || fail "Build/ has no .wasm.br file"
  ls "$folder"/Build/*.data.br > /dev/null 2>&1 || fail "Build/ has no .data.br file"
  ls "$folder"/Build/*.framework.js.br > /dev/null 2>&1 || fail "Build/ has no .framework.js.br file"
else
  fail "Build/ is missing"
fi
if [ "$login" = 1 ] && [ ! -f "$folder/google-auth/index.html" ]; then
  fail "google-auth/index.html is missing"
fi
if [ "$problems" -gt 0 ]; then
  exit 1
fi
echo "check-build: $folder is fine"
