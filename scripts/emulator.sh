#!/usr/bin/env bash
# Starts or stops one AWS Emulator for the integration tests. It runs in Docker, builds its image the first time and
# keeps it, so later runs start in seconds. Nothing reaches a real AWS account.
#
#   ./scripts/emulator.sh start
#   ./scripts/emulator.sh stop
#
# DACTRO_EMULATOR_PORT changes the port (default 9297).
set -euo pipefail
cd "$(dirname "$0")/.."

port="${DACTRO_EMULATOR_PORT:-9297}"
image="dactro-aws-emulator"
container="dactro-aws-emulator-$port"
files="$HOME/.aws/emulator"

start() {
  if docker container inspect "$container" >/dev/null 2>&1; then
    echo "AWS Emulator is already running on port $port."
    return
  fi
  if ! docker image inspect "$image" >/dev/null 2>&1; then
    docker build -t "$image" scripts/emulator
  fi

  mkdir -p "$files"
  user=()
  if [[ "$(uname -s)" == "Linux" ]]; then
    user=(--user "$(id -u):$(id -g)")
  fi
  # The emulator writes its keys and certificate under HOME, so the folder is shared with this machine. Telemetry is
  # off, signing stays on, and an emulator left behind stops itself after 30 idle minutes.
  docker run -d --rm --name "$container" ${user[@]+"${user[@]}"} --memory=2g --memory-swap=2g \
    -p "127.0.0.1:$port:$port" -e HOME="$HOME" -e EMULATOR_TELEMETRY=off -v "$files:$files" \
    "$image" -p "$port" --telemetry off --idle-timeout 1800 >/dev/null

  for _ in $(seq 1 30); do
    if curl -sf --cacert "$files/$port/ca.pem" "https://127.0.0.1:$port/__admin/health" >/dev/null 2>&1; then
      echo "AWS Emulator is running on https://127.0.0.1:$port."
      return
    fi
    sleep 1
  done
  docker logs "$container" >&2 || true
  echo "AWS Emulator did not start within 30 seconds." >&2
  exit 1
}

stop() {
  docker stop "$container" >/dev/null 2>&1 || true
}

case "${1:-}" in
  start) start ;;
  stop) stop ;;
  *) echo "Usage: $0 start|stop" >&2; exit 2 ;;
esac
