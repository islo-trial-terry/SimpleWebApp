#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")"

run_restore() { dotnet restore; }
run_format() { dotnet format --verify-no-changes; }
run_build() { dotnet build -c Release --no-restore; }
run_test() { dotnet test -c Release --no-build --logger trx --results-directory TestResults; }
run_docker() { docker build -t simplewebapp .; }
run_pages() {
  rm -rf artifacts/publish artifacts/pages
  dotnet publish src/SimpleWebApp -c Release -o artifacts/publish
  mkdir -p artifacts/pages
  cp -R artifacts/publish/wwwroot/. artifacts/pages/
  # Drop the precompressed copies from publish; GitHub Pages compresses responses itself.
  find artifacts/pages -type f \( -name '*.br' -o -name '*.gz' \) -delete
  local f
  for f in index.html about.html css/site.css images/about-placeholder.svg; do
    if [[ ! -f "artifacts/pages/$f" ]]; then
      echo "pages: missing artifacts/pages/$f" >&2
      exit 1
    fi
  done
}

# Create wwwroot/<route>.html from templates/page.html, the shared page layout.
# {{root}} and {{home}} become relative paths back to the site root, so the page works at /
# locally and under /SimpleWebApp/ on GitHub Pages at any folder depth.
run_new_page() {
  local route="${1:-}" title="${2:-}"
  if [[ ! "$route" =~ ^[a-z0-9-]+(/[a-z0-9-]+)*$ || -z "$title" ]]; then
    echo "Usage: $0 new-page <route> <title>   e.g. $0 new-page docs/getting-started \"Getting started\"" >&2
    exit 2
  fi
  if [[ "$title" == *[\\\&/\|\<\>]* ]]; then
    echo "new-page: title must not contain \\ & / | < >" >&2
    exit 2
  fi
  local file="src/SimpleWebApp/wwwroot/$route.html" root="" home="./" i depth
  if [[ -e "$file" || "$route" == index || "$route" == */index ]]; then
    echo "new-page: $file already exists or is reserved" >&2
    exit 1
  fi
  depth="$(tr -cd / <<<"$route" | wc -c)"
  for ((i = 0; i < depth; i++)); do root+="../"; done
  [[ -n "$root" ]] && home="$root"
  mkdir -p "$(dirname "$file")"
  sed -e "s|{{root}}|$root|g" -e "s|{{home}}|$home|g" -e "s|{{title}}|$title|g" templates/page.html >"$file"
  echo "Created $file (served at /$route)"
}

usage() {
  echo "Usage: $0 [restore|format|build|test|all|docker|pages|new-page <route> <title>]" >&2
}

target="${1:-all}"
case "$target" in
  restore) run_restore ;;
  format) run_format ;;
  build) run_build ;;
  test) run_test ;;
  all)
    run_restore
    run_format
    run_build
    run_test
    ;;
  docker) run_docker ;;
  pages) run_pages ;;
  new-page) run_new_page "${2:-}" "${3:-}" ;;
  -h | --help) usage ;;
  *)
    usage
    exit 2
    ;;
esac
