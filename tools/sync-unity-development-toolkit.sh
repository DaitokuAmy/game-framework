#!/bin/sh
set -eu

if [ "$#" -ne 1 ] || [ -z "$1" ] || [ ! -f "$1/tools/deploy.sh" ]; then
    printf 'Usage: %s <toolkit-path>\n' "${0##*/}" >&2
    exit 2
fi

exec sh "$1/tools/deploy.sh" "$(dirname "$0")/.."
