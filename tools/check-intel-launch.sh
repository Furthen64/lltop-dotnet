#!/usr/bin/env bash
# Read-only check for the "Enter does nothing on a profile" issue after
# switching the hardware backend from NVIDIA to INTEL.
set -uo pipefail

root="${XDG_CONFIG_HOME:-$HOME/.config}/lltop"
config="$root/config.toml"
profiles_dir="$root/profiles"

value() { sed -n "s/^[[:space:]]*$1[[:space:]]*=[[:space:]]*\"\{0,1\}\([^\"]*\)\"\{0,1\}[[:space:]]*$/\1/p" "$2" 2>/dev/null; }
state() { [[ -n "$1" && -e "$1" ]] && echo "exists" || echo "MISSING"; }

echo "lltop launch diagnostics"
echo "config: $config"
[[ -f "$config" ]] || { echo "config not found"; exit 1; }

backend="$(value hardware_backend "$config")"
server="$(value llama_server "$config")"
script="$(value intel_environment_script "$config")"
echo
echo "hardware_backend      ${backend:-<missing>}"
echo "llama_server          ${server:-<missing>}  ($(state "$server"))"
echo "intel_environment_script ${script:-<missing>}  ($(state "$script"))"

echo
echo "Profiles with a llama_server path that does not exist on this machine:"
found=0
for p in "$profiles_dir"/*.toml; do
    [[ -e "$p" ]] || continue
    name="$(value name "$p")"
    pserver="$(value llama_server "$p")"
    if [[ -n "$pserver" && ! -e "$pserver" ]]; then
        echo "  ${name:-$(basename "$p")} -> $pserver  (MISSING)"
        found=1
    fi
done
[[ "$found" == 1 ]] || echo "  none"

if [[ -f "$profiles_dir/qwen4.toml" ]]; then
    echo
    echo "qwen4.toml:"
    echo "  llama_server $(value llama_server "$profiles_dir/qwen4.toml")  ($(state "$(value llama_server "$profiles_dir/qwen4.toml")"))"
    echo "  model        $(value model "$profiles_dir/qwen4.toml")  ($(state "$(value model "$profiles_dir/qwen4.toml")"))"
fi

echo
echo "Probe command used for INTEL backend (10s timeout):"
if [[ "$backend" == "intel" && -n "$script" && -n "$server" ]]; then
    timeout 10 /bin/bash -c 'lltop_script=$1; shift; lltop_source() { source "$lltop_script" >/dev/null; }; lltop_source && exec "$@" ' lltop "$script" "$server" --version 2>&1 | head -5
else
    echo "  skipped: backend is not intel, or paths are missing"
fi

echo
echo "If a profile's llama_server is MISSING, that is the bug: lltop now falls"
echo "back to the llama_server selected in Settings and shows a launch error popup."
