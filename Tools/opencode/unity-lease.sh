#!/usr/bin/env bash
# Shared Unity Editor lease for parallel OpenCode chats.
#
# One chat at a time may mutate the project's Unity Editor: recompile, run
# tests, enter/stop Play Mode, create or save scenes/prefabs/assets, or run
# mutating script eval. Read-only calls are allowed while nobody is compiling
# or playing, but a lease is still the safest default.
#
# The lease records the OpenCode session id, purpose and mode. It is a file
# under .opencode/leases/ (git-ignored), not part of the Unity project.
#
# Usage:
#   Tools/opencode/unity-lease.sh status
#   Tools/opencode/unity-lease.sh acquire --purpose "UI polish" --mode write
#   Tools/opencode/unity-lease.sh acquire --mode play --purpose "UI capture"
#   Tools/opencode/unity-lease.sh heartbeat
#   Tools/opencode/unity-lease.sh release
#   Tools/opencode/unity-lease.sh run --purpose "compile" -- unity recompile
#   Tools/opencode/unity-lease.sh wait --timeout 600
#   Tools/opencode/unity-lease.sh break --yes
#
# Exit codes: 0 = success/free, 1 = lease held, 2 = usage/error.

set -u

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
LEASE_ROOT="${UNITY_LEASE_ROOT:-$ROOT/.opencode/leases}"
LEASE_DIR="$LEASE_ROOT/unity-editor"
META="$LEASE_DIR/meta"
HISTORY="$LEASE_ROOT/history.log"
DEFAULT_TTL=1800
PLAY_TTL=21600
SESSION="${OPENCODE_SESSION_ID:-unknown-$$}"
MODE="write"
PURPOSE="unspecified"
TTL=""
WAIT_TIMEOUT=0
FORCE=0
FORCE_STALE=0
JSON=0
COMMAND=()

usage() {
    sed -n '2,28p' "$0" | sed 's/^# \{0,1\}//'
}

log_event() {
    local event=$1
    mkdir -p "$LEASE_ROOT"
    printf '%s\t%s\t%s\t%s\t%s\n' \
        "$(date -u +%Y-%m-%dT%H:%M:%SZ)" \
        "$event" "$SESSION" "$MODE" "$PURPOSE" >>"$HISTORY"
}

meta_value() {
    local key=$1
    [ -f "$META" ] || return 1
    sed -n "s/^$key=//p" "$META" | head -1
}

lock_age() {
    local started
    started="$(meta_value started)"
    if [ -z "$started" ]; then
        started="$(stat -c %Y "$META" 2>/dev/null || stat -c %Y "$LEASE_DIR" 2>/dev/null || echo 0)"
    fi
    echo $(( $(date +%s) - started ))
}

effective_ttl() {
    if [ -n "$TTL" ]; then
        echo "$TTL"
        return
    fi
    local stored mode
    stored="$(meta_value ttl)"
    if [ -n "$stored" ]; then
        echo "$stored"
        return
    fi
    mode="$(meta_value mode)"
    if [ "$mode" = "play" ]; then
        echo "$PLAY_TTL"
    else
        echo "$DEFAULT_TTL"
    fi
}

lease_is_stale() {
    local age ttl
    age="$(lock_age)"
    ttl="$(effective_ttl)"
    [ "$age" -ge "$ttl" ]
}

print_holder() {
    local session purpose mode started age ttl by
    session="$(meta_value session)"
    purpose="$(meta_value purpose)"
    mode="$(meta_value mode)"
    started="$(meta_value started)"
    age="$(lock_age)"
    ttl="$(effective_ttl)"
    by="$(meta_value hostname)"
    if [ "$JSON" -eq 1 ]; then
        printf '{"held":true,"session":"%s","mode":"%s","purpose":"%s","age_seconds":%s,"ttl_seconds":%s,"stale":%s,"host":"%s"}\n' \
            "$session" "$mode" "$purpose" "$age" "$ttl" \
            "$( [ "$age" -ge "$ttl" ] && echo true || echo false )" "$by"
        return
    fi
    echo "UNITY LEASE HELD"
    echo "  session: $session"
    echo "  mode:    $mode"
    echo "  purpose: $purpose"
    echo "  age:     ${age}s (stale after ${ttl}s)"
    echo "  host:    ${by:-unknown}"
    if [ "$age" -ge "$ttl" ]; then
        echo "  state:   STALE — confirm no Unity operation is running, then use --force-stale"
    fi
    if [ -n "${started:-}" ]; then
        echo "  since:   $(date -d "@$started" -u +%Y-%m-%dT%H:%M:%SZ 2>/dev/null || echo "$started")"
    fi
}

editor_status_raw() {
    if ! command -v unity >/dev/null 2>&1; then
        return 1
    fi
    if command -v timeout >/dev/null 2>&1; then
        timeout 5 unity command editor status 2>/dev/null || true
    else
        unity command editor status 2>/dev/null || true
    fi
}

editor_play_state() {
    editor_status_raw | sed -n 's/^playMode: //p' | head -1
}

editor_is_busy() {
    editor_status_raw | grep -Eq '^playMode: (playing|paused)$|^compiling: true$|^domainReloadInProgress: true$'
}

is_playing() {
    local state
    state="$(editor_play_state || true)"
    [ "$state" = "playing" ] || [ "$state" = "paused" ]
}

cmd_status() {
    if [ ! -d "$LEASE_DIR" ]; then
        if editor_is_busy; then
            if [ "$JSON" -eq 1 ]; then
                echo '{"held":false,"editor_busy":true}'
            else
                echo "UNITY LEASE FREE — but the Unity Editor is active without a lease"
                echo "(Play Mode, compiling, or reloading). Another chat may be using it unmanaged."
                echo "Treat it as busy; do not recompile or enter Play Mode."
            fi
            return 1
        fi
        if [ "$JSON" -eq 1 ]; then
            echo '{"held":false,"editor_busy":false}'
        else
            echo "UNITY LEASE FREE"
        fi
        return 0
    fi
    print_holder
    return 1
}

cmd_acquire() {
    local tries=0
    local spins=0
    mkdir -p "$LEASE_ROOT"
    while :; do
        if [ -d "$LEASE_DIR" ]; then
            local holder
            holder="$(meta_value session)"
            if [ -n "$holder" ] && [ "$holder" = "$SESSION" ]; then
                MODE="$(meta_value mode)"
                [ "$MODE" != "play" ] && MODE="${REQUESTED_MODE:-$MODE}"
                local keep_ttl
                keep_ttl="$(meta_value ttl)"
                [ -z "$keep_ttl" ] && keep_ttl="$DEFAULT_TTL"
                printf 'purpose=%s\nmode=%s\nstarted=%s\nsession=%s\nhostname=%s\npid=%s\nrequested_at=%s\nttl=%s\n' \
                    "$PURPOSE" "$MODE" "$(meta_value started)" "$SESSION" \
                    "$(hostname 2>/dev/null || echo unknown)" "$$" \
                    "$(date -u +%Y-%m-%dT%H:%M:%SZ)" "$keep_ttl" >"$META.tmp"
                mv "$META.tmp" "$META"
                echo "UNITY LEASE already held by this session ($SESSION). Updated purpose: $PURPOSE"
                return 0
            fi

            if lease_is_stale; then
                if [ "$FORCE_STALE" -eq 1 ]; then
                    echo "Removing stale lease:"
                    print_holder
                    rm -rf "$LEASE_DIR"
                    log_event "force-stale"
                else
                    echo "Stale lease found. Confirm no Unity operation is running, then rerun with --force-stale."
                    print_holder
                    return 1
                fi
            else
                if [ "$WAIT_TIMEOUT" -gt 0 ] && [ "$tries" -lt "$WAIT_TIMEOUT" ]; then
                    if [ "$tries" -eq 0 ]; then
                        echo "Waiting for Unity lease (owner: $(meta_value session), purpose: $(meta_value purpose))..."
                    fi
                    sleep 2
                    tries=$((tries + 2))
                    continue
                fi
                print_holder
                echo "Another chat is using the Unity Editor. Wait, or work on files only."
                return 1
            fi
        fi

        if editor_is_busy && [ "$FORCE" -ne 1 ]; then
            echo "Unity Editor is busy without a lease (Play Mode / compiling / reloading)."
            echo "Another chat may be using it unmanaged. Wait, or pass --force only after confirming it is safe."
            return 1
        fi

        if mkdir "$LEASE_DIR" 2>/dev/null; then
            local started lease_ttl
            started="$(date +%s)"
            lease_ttl="$TTL"
            if [ -z "$lease_ttl" ]; then
                if [ "$MODE" = "play" ]; then lease_ttl="$PLAY_TTL"; else lease_ttl="$DEFAULT_TTL"; fi
            fi
            printf 'session=%s\npurpose=%s\nmode=%s\nstarted=%s\nhostname=%s\npid=%s\nttl=%s\n' \
                "$SESSION" "$PURPOSE" "$MODE" "$started" \
                "$(hostname 2>/dev/null || echo unknown)" "$$" "$lease_ttl" >"$META"
            log_event "acquire"
            echo "UNITY LEASE ACQUIRED"
            echo "  session: $SESSION"
            echo "  mode:    $MODE"
            echo "  purpose: $PURPOSE"
            echo "  release: Tools/opencode/unity-lease.sh release"
            return 0
        fi

        # Lost a race with another process; loop and inspect the new holder.
        spins=$((spins + 1))
        if [ "$spins" -gt 10 ]; then
            echo "Could not create lease directory: $LEASE_DIR" >&2
            return 2
        fi
        sleep 1
    done
}

cmd_release() {
    if [ ! -d "$LEASE_DIR" ]; then
        echo "UNITY LEASE FREE"
        return 0
    fi

    local holder mode
    holder="$(meta_value session)"
    mode="$(meta_value mode)"
    if [ "$holder" != "$SESSION" ] && [ "$FORCE" -ne 1 ]; then
        echo "Lease belongs to another session ($holder), not $SESSION."
        print_holder
        return 1
    fi

    if [ "$mode" = "play" ] && [ "$FORCE" -ne 1 ]; then
        if is_playing; then
            echo "Play Mode is still running. Stop it before releasing the play lease (or use --force)."
            return 1
        fi
    fi

    MODE="$mode"
    PURPOSE="$(meta_value purpose)"
    rm -rf "$LEASE_DIR"
    log_event "release"
    echo "UNITY LEASE RELEASED"
    return 0
}

cmd_heartbeat() {
    if [ ! -d "$LEASE_DIR" ]; then
        echo "UNITY LEASE FREE"
        return 0
    fi
    if [ "$(meta_value session)" != "$SESSION" ]; then
        print_holder
        return 1
    fi
    touch "$META"
    echo "UNITY LEASE heartbeat: $(date -u +%Y-%m-%dT%H:%M:%SZ)"
    return 0
}

cmd_wait() {
    local elapsed=0
    while :; do
        if [ ! -d "$LEASE_DIR" ] && ! editor_is_busy; then
            echo "UNITY LEASE FREE"
            return 0
        fi
        if [ -d "$LEASE_DIR" ] && lease_is_stale; then
            echo "UNITY LEASE STALE"
            print_holder
            return 1
        fi
        if [ "$WAIT_TIMEOUT" -gt 0 ] && [ "$elapsed" -ge "$WAIT_TIMEOUT" ]; then
            echo "Timed out waiting for the Unity lease."
            print_holder
            return 1
        fi
        if [ "$elapsed" -eq 0 ]; then
            echo "Waiting for Unity lease (owner: $(meta_value session), purpose: $(meta_value purpose))..."
        fi
        sleep 2
        elapsed=$((elapsed + 2))
    done
}

cmd_run() {
    if [ "${#COMMAND[@]}" -eq 0 ]; then
        echo "run needs a command after --" >&2
        return 2
    fi
    cmd_acquire || return 1
    trap 'cmd_release >/dev/null 2>&1 || true' EXIT INT TERM
    "${COMMAND[@]}"
    local rc=$?
    cmd_release >/dev/null 2>&1 || true
    trap - EXIT INT TERM
    return "$rc"
}

cmd_break() {
    if [ ! -d "$LEASE_DIR" ]; then
        echo "UNITY LEASE FREE"
        return 0
    fi
    if [ "$FORCE" -ne 1 ]; then
        echo "Refusing to break a lease without --yes."
        print_holder
        return 1
    fi
    print_holder
    rm -rf "$LEASE_DIR"
    log_event "break"
    echo "UNITY LEASE BROKEN"
    return 0
}

# --- argument parsing -------------------------------------------------------

ACTION="${1:-}"
[ -n "$ACTION" ] || { usage; exit 2; }
shift || true

case "$ACTION" in
    -h|--help|help)
        usage
        exit 0
        ;;
esac

while [ "$#" -gt 0 ]; do
    case "$1" in
        --session) SESSION="${2:-}"; shift 2 ;;
        --mode) REQUESTED_MODE="${2:-}"; MODE="$REQUESTED_MODE"; shift 2 ;;
        --purpose) PURPOSE="${2:-}"; shift 2 ;;
        --ttl) TTL="${2:-}"; shift 2 ;;
        --wait) WAIT_TIMEOUT="${2:-0}"; shift 2 ;;
        --timeout) WAIT_TIMEOUT="${2:-0}"; shift 2 ;;
        --force) FORCE=1; shift ;;
        --yes) FORCE=1; shift ;;
        --force-stale) FORCE_STALE=1; shift ;;
        --json) JSON=1; shift ;;
        --) shift; COMMAND=("$@"); break ;;
        *) echo "Unknown option: $1" >&2; usage; exit 2 ;;
    esac
done

case "$MODE" in
    read|write|play) ;;
    *) echo "Invalid mode: $MODE (expected read, write or play)" >&2; exit 2 ;;
esac

case "$ACTION" in
    status) cmd_status ;;
    acquire) cmd_acquire ;;
    release) cmd_release ;;
    heartbeat) cmd_heartbeat ;;
    wait) cmd_wait ;;
    run) cmd_run ;;
    break) cmd_break ;;
    log)
        if [ -f "$HISTORY" ]; then tail -n "${TAIL:-20}" "$HISTORY"; else echo "no lease history"; fi
        ;;
    *)
        echo "Unknown command: $ACTION" >&2
        usage
        exit 2
        ;;
esac
