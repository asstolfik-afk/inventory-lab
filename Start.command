#!/bin/bash
set -euo pipefail

cd -- "$(dirname -- "$0")"
project_dir="$PWD"
api_url='http://127.0.0.1:5179'
front_url='http://127.0.0.1:5180'

if command -v dotnet >/dev/null 2>&1; then
    dotnet_bin=$(command -v dotnet)
elif [[ -x /usr/local/share/dotnet/dotnet ]]; then
    dotnet_bin=/usr/local/share/dotnet/dotnet
else
    printf '%s\n' 'Установите .NET 10 SDK.' >&2
    exit 1
fi

api_pid=''
front_pid=''
cleanup() {
    if [[ -n "$front_pid" ]]; then kill "$front_pid" 2>/dev/null || true; fi
    if [[ -n "$api_pid" ]]; then kill "$api_pid" 2>/dev/null || true; fi
    if [[ -n "$front_pid" ]]; then wait "$front_pid" 2>/dev/null || true; fi
    if [[ -n "$api_pid" ]]; then wait "$api_pid" 2>/dev/null || true; fi
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
trap 'exit 129' HUP

wait_for_http() {
    local url=$1 pid=$2 attempt
    for ((attempt=0; attempt<80; attempt++)); do
        if ! kill -0 "$pid" 2>/dev/null; then break; fi
        if curl --noproxy '*' -fs --max-time 1 -o /dev/null "$url"; then return; fi
        sleep 0.25
    done
    printf 'Сервис не запустился по адресу %s\n' "$url" >&2
    return 1
}

"$dotnet_bin" build "$project_dir/Inventory.slnx" --nologo -m:1
(
    cd Api03
    exec "$dotnet_bin" bin/Debug/net10.0/Api03.dll --urls "$api_url"
) &
api_pid=$!
wait_for_http "$api_url/api/ingredients" "$api_pid"

(
    cd Front04
    exec "$dotnet_bin" bin/Debug/net10.0/Front04.dll --urls "$front_url"
) &
front_pid=$!
wait_for_http "$front_url/_framework/blazor.web.js" "$front_pid"

printf 'Интерфейс  %s\nAPI        %s\nОстановка  Ctrl+C\n' "$front_url" "$api_url"
if [[ "${1:-}" != --no-browser ]]; then
    if [[ $(uname -s) == Darwin ]]; then
        open "$front_url" || true
    elif command -v xdg-open >/dev/null 2>&1; then
        xdg-open "$front_url" >/dev/null 2>&1 || true
    fi
fi

while kill -0 "$api_pid" 2>/dev/null && kill -0 "$front_pid" 2>/dev/null; do
    sleep 1
done
printf '%s\n' 'Один из сервисов завершился. Проверьте сообщения выше.' >&2
exit 1
