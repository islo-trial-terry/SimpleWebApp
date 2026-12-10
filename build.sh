#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")"

run_restore() { dotnet restore; }
run_format() { dotnet format --verify-no-changes; }
run_build() { dotnet build -c Release --no-restore; }
run_test() { dotnet test -c Release --no-build --logger trx --results-directory TestResults; }
run_docker() { docker build -t simplewebapp .; }

usage() {
  echo "Usage: $0 [restore|format|build|test|all|docker]" >&2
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
  -h | --help) usage ;;
  *)
    usage
    exit 2
    ;;
esac
