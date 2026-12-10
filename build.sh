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

usage() {
  echo "Usage: $0 [restore|format|build|test|all|docker|pages]" >&2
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
  -h | --help) usage ;;
  *)
    usage
    exit 2
    ;;
esac
