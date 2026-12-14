#!/usr/bin/env bash
# File claims for parallel OpenCode chats sharing one working tree.
#
# A chat claims every file it is about to edit, works on it, and releases the
# claim when done. If another chat owns a file, wait or leave it alone. This
# complements Tools/opencode/unity-lease.sh (which coordinates the shared
# Unity Editor); it does not replace it.
#
# Claims live under .opencode/claims/ (git-ignored) and record the OpenCode
# session id, purpose, start time and TTL. Default TTL is 30 minutes; run
# `heartbeat` while a long edit is still in progress.
#
# Usage:
#   Tools/opencode/file-claim.sh status [path ...]
#   Tools/opencode/file-claim.sh check <path ...>
#   Tools/opencode/file-claim.sh claim [--purpose "UI polish"] <path ...>
#   Tools/opencode/file-claim.sh release <path ...>
#   Tools/opencode/file-claim.sh release --all
#   Tools/opencode/file-claim.sh heartbeat [path ...]
#   Tools/opencode/file-claim.sh wait <path ...> --timeout 600
#   Tools/opencode/file-claim.sh clear --yes <path ...>
#   Tools/opencode/file-claim.sh log
#
# Exit codes: 0 = success/free/owned, 1 = held by another chat or timeout,
# 2 = usage/error.

set -u

ROOT="$(cd "$(dirname "$0")/../.." && pwd -P)"
CLAIM_ROOT="${FILE_CLAIM_ROOT:-$ROOT/.opencode/claims}"
HISTORY="$CLAIM_ROOT/history.log"
DEFAULT_TTL=1800
SESSION="${OPENCODE_SESSION_ID:-unknown-$$}"
PURPOSE="unspecified"
TTL=""
WAIT_TIMEOUT=0
FORCE=0
FORCE_STALE=0
ALL=0
PATHS=()

usage() {
    sed -n '2,29p' "$0" | sed 's/^# \{0,1\}//'
}

log_event() {
    local event=$1 path=$2 purpose=$3
    mkdir -p "$CLAIM_ROOT"
    printf '%s\t%s\t%s\t%s\t%s\n' \
        "$(date -u +%Y-%m-%dT%H:%M:%SZ)" \
        "$event" "$SESSION" "$path" "$purpose" >>"$HISTORY"
}

meta_value() {
    local dir=$1 key=$2
    [ -f "$dir/meta" ] || return 1
    sed -n "s/^$key=//p" "$dir/meta" | head -1
}

normalize_path() {
    local raw=$1 abs rel
    if [ "${raw#/}" != "$raw" ]; then
        abs="$(realpath -m -- "$raw" 2>/dev/null)" || return 2
    else
        abs="$(realpath -m -- "$ROOT/$raw" 2>/dev/null)" || return 2
    fi
    if [ "$abs" = "$ROOT" ]; then
        echo "Cannot claim the project root" >&2
        return 2
    fi
    case "$abs" in
        "$ROOT"/*) rel="${abs#"$ROOT"/}" ;;
        *)
            echo "Path is outside the project: $raw" >&2
            return 2
            ;;
    esac
    if [ -z "$rel" ]; then
        echo "Empty path" >&2
        return 2
    fi
    printf '%s\n' "$rel"
}

path_key() {
    printf '%s' "$1" | sha1sum | cut -d' ' -f1
}

claim_dir() {
    printf '%s/%s\n' "$CLAIM_ROOT" "$(path_key "$1")"
}

claim_age() {
    local dir=$1 mtime started now
    now="$(date +%s)"
    if [ -f "$dir/meta" ]; then
        mtime="$(stat -c %Y "$dir/meta" 2>/dev/null || echo 0)"
        echo $((now - mtime))
        return
    fi
    started="$(meta_value "$dir" started)"
    if [ -n "${started:-}" ]; then
        echo $((now - started))
    else
        echo 0
    fi
}

claim_ttl() {
    local dir=$1 stored
    stored="$(meta_value "$dir" ttl)"
    if [ -n "${stored:-}" ]; then
        echo "$stored"
    else
        echo "$DEFAULT_TTL"
    fi
}

claim_is_stale() {
    local dir=$1 age ttl
    if [ ! -f "$dir/meta" ]; then
        # A directory without metadata is corrupt; consider it stale after a minute.
        local dir_age
        dir_age=$(( $(date +%s) - $(stat -c %Y "$dir" 2>/dev/null || echo 0) ))
        [ "$dir_age" -ge 60 ]
        return
    fi
    age="$(claim_age "$dir")"
    ttl="$(claim_ttl "$dir")"
    [ "$age" -ge "$ttl" ]
}

print_claim() {
    local dir=$1 path session purpose age ttl
    path="$(meta_value "$dir" path)"
    session="$(meta_value "$dir" session)"
    purpose="$(meta_value "$dir" purpose)"
    age="$(claim_age "$dir")"
    ttl="$(claim_ttl "$dir")"
    echo "  path:    ${path:-<corrupt>}"
    echo "  session: ${session:-unknown}"
    echo "  purpose: ${purpose:-unspecified}"
    echo "  age:     ${age}s (stale after ${ttl}s)"
    if [ -z "${session:-}" ] || [ "$age" -ge "$ttl" ]; then
        echo "  state:   STALE — confirm the owner is not editing, then claim --force-stale or clear --yes"
    fi
}

iter_claim_dirs() {
    local dir
    for dir in "$CLAIM_ROOT"/*/; do
        [ -d "$dir" ] || continue
        printf '%s\n' "${dir%/}"
    done
}

cmd_status() {
    mkdir -p "$CLAIM_ROOT"
    if [ "${#PATHS[@]}" -eq 0 ]; then
        local count=0 dir
        while IFS= read -r dir; do
            [ -n "$dir" ] || continue
            count=$((count + 1))
            echo "FILE CLAIM"
            print_claim "$dir"
        done < <(iter_claim_dirs)
        if [ "$count" -eq 0 ]; then
            echo "NO FILE CLAIMS"
        fi
        return 0
    fi

    local raw path dir
    for raw in "${PATHS[@]}"; do
        path="$(normalize_path "$raw")" || return 2
        dir="$(claim_dir "$path")"
        if [ ! -d "$dir" ]; then
            echo "FREE $path"
            continue
        fi
        echo "FILE CLAIM $path"
        print_claim "$dir"
    done
    return 0
}

cmd_check() {
    if [ "${#PATHS[@]}" -eq 0 ]; then
        echo "check needs at least one path" >&2
        return 2
    fi
    local failed=0 raw path dir holder
    for raw in "${PATHS[@]}"; do
        path="$(normalize_path "$raw")" || return 2
        dir="$(claim_dir "$path")"
        if [ ! -d "$dir" ]; then
            echo "FREE $path"
            continue
        fi
        holder="$(meta_value "$dir" session)"
        if [ "$holder" = "$SESSION" ]; then
            echo "OWNED $path (by $SESSION)"
        else
            failed=1
            echo "BUSY $path"
            print_claim "$dir"
        fi
    done
    return "$failed"
}

# claim_one sets LAST_CLAIM_NEW=1 when it created a new claim, 0 when the
# current session already owned it.
LAST_CLAIM_NEW=0

claim_one() {
    local path=$1 dir elapsed=0 spins=0 announced=0 holder
    dir="$(claim_dir "$path")"
    mkdir -p "$CLAIM_ROOT"
    while :; do
        if [ -d "$dir" ]; then
            if [ ! -f "$dir/meta" ]; then
                if claim_is_stale "$dir" && [ "$FORCE_STALE" -eq 1 ]; then
                    rm -rf "$dir"
                    log_event "force-stale" "$path" "$PURPOSE"
                    continue
                fi
                if claim_is_stale "$dir"; then
                    echo "Corrupt/stale claim for $path. Confirm the owner is not editing, then rerun with --force-stale."
                    return 1
                fi
                echo "Claim directory without metadata for $path: $dir" >&2
                return 1
            fi

            holder="$(meta_value "$dir" session)"
            if [ "$holder" = "$SESSION" ]; then
                # Reentrant claim: refresh purpose/TTL without moving started.
                local started keep_ttl
                started="$(meta_value "$dir" started)"
                keep_ttl="$(meta_value "$dir" ttl)"
                [ -n "$TTL" ] && keep_ttl="$TTL"
                [ -z "$keep_ttl" ] && keep_ttl="$DEFAULT_TTL"
                printf 'path=%s\nsession=%s\npurpose=%s\nstarted=%s\nttl=%s\nhostname=%s\npid=%s\n' \
                    "$path" "$SESSION" "$PURPOSE" "${started:-$(date +%s)}" \
                    "$keep_ttl" "$(hostname 2>/dev/null || echo unknown)" "$$" >"$dir/meta.tmp"
                mv "$dir/meta.tmp" "$dir/meta"
                LAST_CLAIM_NEW=0
                echo "ALREADY CLAIMED $path (this session)"
                return 0
            fi

            if claim_is_stale "$dir"; then
                if [ "$FORCE_STALE" -eq 1 ]; then
                    echo "Removing stale claim:"
                    print_claim "$dir"
                    rm -rf "$dir"
                    log_event "force-stale" "$path" "$PURPOSE"
                    continue
                fi
                echo "Stale claim for $path. Confirm the owner is not editing, then rerun with --force-stale."
                print_claim "$dir"
                return 1
            fi

            if [ "$WAIT_TIMEOUT" -gt 0 ] && [ "$elapsed" -lt "$WAIT_TIMEOUT" ]; then
                if [ "$announced" -eq 0 ]; then
                    echo "Waiting for claim on $path (owner: $holder, purpose: $(meta_value "$dir" purpose))..."
                    announced=1
                fi
                sleep 2
                elapsed=$((elapsed + 2))
                continue
            fi
            echo "FILE CLAIM HELD $path"
            print_claim "$dir"
            echo "Another chat is editing this file. Wait, or leave it alone."
            return 1
        fi

        if mkdir "$dir" 2>/dev/null; then
            local started lease_ttl
            started="$(date +%s)"
            lease_ttl="$TTL"
            [ -z "$lease_ttl" ] && lease_ttl="$DEFAULT_TTL"
            printf 'path=%s\nsession=%s\npurpose=%s\nstarted=%s\nttl=%s\nhostname=%s\npid=%s\n' \
                "$path" "$SESSION" "$PURPOSE" "$started" "$lease_ttl" \
                "$(hostname 2>/dev/null || echo unknown)" "$$" >"$dir/meta"
            log_event "claim" "$path" "$PURPOSE"
            LAST_CLAIM_NEW=1
            echo "CLAIMED $path"
            return 0
        fi

        spins=$((spins + 1))
        if [ "$spins" -gt 10 ]; then
            echo "Could not create claim directory for $path: $dir" >&2
            return 2
        fi
        sleep 1
    done
}

cmd_claim() {
    if [ "${#PATHS[@]}" -eq 0 ]; then
        echo "claim needs at least one path" >&2
        return 2
    fi

    local -a normalized=()
    local raw path existing dup
    for raw in "${PATHS[@]}"; do
        path="$(normalize_path "$raw")" || return 2
        dup=0
        for existing in "${normalized[@]}"; do
            if [ "$existing" = "$path" ]; then
                dup=1
                break
            fi
        done
        [ "$dup" -eq 0 ] && normalized+=("$path")
    done

    local -a acquired=()
    local failed=0
    for path in "${normalized[@]}"; do
        if ! claim_one "$path"; then
            failed=1
            break
        fi
        if [ "$LAST_CLAIM_NEW" -eq 1 ]; then
            acquired+=("$path")
        fi
    done

    if [ "$failed" -ne 0 ]; then
        # Roll back claims created by this invocation so a multi-file claim
        # never half-succeeds.
        local dir
        for path in "${acquired[@]}"; do
            dir="$(claim_dir "$path")"
            rm -rf "$dir"
            log_event "rollback" "$path" "$PURPOSE"
            echo "Released $path (rollback)"
        done
        return 1
    fi
    return 0
}

release_one() {
    local path=$1 dir holder purpose
    dir="$(claim_dir "$path")"
    if [ ! -d "$dir" ]; then
        echo "FREE $path (nothing to release)"
        return 0
    fi
    holder="$(meta_value "$dir" session)"
    if [ "$holder" != "$SESSION" ] && [ "$FORCE" -ne 1 ]; then
        echo "File $path is claimed by another session ($holder)."
        print_claim "$dir"
        return 1
    fi
    purpose="$(meta_value "$dir" purpose)"
    rm -rf "$dir"
    log_event "release" "$path" "${purpose:-unspecified}"
    echo "RELEASED $path"
    return 0
}

cmd_release() {
    if [ "$ALL" -eq 1 ]; then
        local dir session path failed=0
        while IFS= read -r dir; do
            [ -n "$dir" ] || continue
            session="$(meta_value "$dir" session)"
            path="$(meta_value "$dir" path)"
            if [ "$session" = "$SESSION" ] || [ "$FORCE" -eq 1 ]; then
                release_one "${path:-.}" || failed=1
            fi
        done < <(iter_claim_dirs)
        return "$failed"
    fi

    if [ "${#PATHS[@]}" -eq 0 ]; then
        echo "release needs path(s) or --all" >&2
        return 2
    fi
    local failed=0 raw path
    for raw in "${PATHS[@]}"; do
        path="$(normalize_path "$raw")" || return 2
        release_one "$path" || failed=1
    done
    return "$failed"
}

cmd_heartbeat() {
    mkdir -p "$CLAIM_ROOT"
    local raw path dir holder touched=0 failed=0
    if [ "${#PATHS[@]}" -eq 0 ]; then
        local now
        now="$(date +%s)"
        while IFS= read -r dir; do
            [ -n "$dir" ] || continue
            [ -f "$dir/meta" ] || continue
            holder="$(meta_value "$dir" session)"
            if [ "$holder" = "$SESSION" ]; then
                touch "$dir/meta"
                touched=$((touched + 1))
            fi
        done < <(iter_claim_dirs)
        if [ "$touched" -eq 0 ]; then
            echo "No file claims owned by $SESSION"
            return 0
        fi
        echo "Heartbeat refreshed $touched claim(s) for $SESSION"
        return 0
    fi

    for raw in "${PATHS[@]}"; do
        path="$(normalize_path "$raw")" || return 2
        dir="$(claim_dir "$path")"
        if [ ! -d "$dir" ] || [ ! -f "$dir/meta" ]; then
            echo "Not claimed: $path"
            failed=1
            continue
        fi
        holder="$(meta_value "$dir" session)"
        if [ "$holder" != "$SESSION" ]; then
            echo "Claim on $path belongs to $holder, not $SESSION."
            failed=1
            continue
        fi
        touch "$dir/meta"
        echo "HEARTBEAT $path"
    done
    return "$failed"
}

cmd_wait() {
    if [ "${#PATHS[@]}" -eq 0 ]; then
        echo "wait needs at least one path" >&2
        return 2
    fi
    local elapsed=0 announced=0 raw path dir holder
    local -a normalized=()
    for raw in "${PATHS[@]}"; do
        path="$(normalize_path "$raw")" || return 2
        normalized+=("$path")
    done
    while :; do
        local busy=0 stale=0
        for path in "${normalized[@]}"; do
            dir="$(claim_dir "$path")"
            [ -d "$dir" ] || continue
            holder="$(meta_value "$dir" session)"
            [ "$holder" = "$SESSION" ] && continue
            if claim_is_stale "$dir"; then
                echo "STALE claim on $path:"
                print_claim "$dir"
                return 1
            fi
            busy=1
        done
        if [ "$busy" -eq 0 ]; then
            echo "FILE CLAIMS FREE"
            return 0
        fi
        if [ "$WAIT_TIMEOUT" -gt 0 ] && [ "$elapsed" -ge "$WAIT_TIMEOUT" ]; then
            echo "Timed out waiting for file claims."
            cmd_status "${normalized[@]}" >/dev/null 2>&1 || true
            for path in "${normalized[@]}"; do
                dir="$(claim_dir "$path")"
                [ -d "$dir" ] || continue
                holder="$(meta_value "$dir" session)"
                [ "$holder" = "$SESSION" ] && continue
                echo "BUSY $path"
                print_claim "$dir"
            done
            return 1
        fi
        if [ "$announced" -eq 0 ]; then
            echo "Waiting for file claims..."
            announced=1
        fi
        sleep 2
        elapsed=$((elapsed + 2))
    done
}

cmd_clear() {
    if [ "$FORCE" -ne 1 ]; then
        echo "clear needs --yes" >&2
        return 2
    fi
    if [ "${#PATHS[@]}" -eq 0 ]; then
        echo "clear needs at least one path" >&2
        return 2
    fi
    local raw path dir
    for raw in "${PATHS[@]}"; do
        path="$(normalize_path "$raw")" || return 2
        dir="$(claim_dir "$path")"
        if [ ! -d "$dir" ]; then
            echo "FREE $path"
            continue
        fi
        print_claim "$dir"
        rm -rf "$dir"
        log_event "clear" "$path" "$PURPOSE"
        echo "CLEARED $path"
    done
    return 0
}

cmd_log() {
    if [ -f "$HISTORY" ]; then
        tail -n "${TAIL:-30}" "$HISTORY"
    else
        echo "no claim history"
    fi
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
        --purpose) PURPOSE="${2:-}"; shift 2 ;;
        --ttl) TTL="${2:-}"; shift 2 ;;
        --wait) WAIT_TIMEOUT="${2:-0}"; shift 2 ;;
        --timeout) WAIT_TIMEOUT="${2:-0}"; shift 2 ;;
        --force) FORCE=1; shift ;;
        --yes) FORCE=1; shift ;;
        --force-stale) FORCE_STALE=1; shift ;;
        --all) ALL=1; shift ;;
        --) shift; PATHS+=("$@"); break ;;
        -*) echo "Unknown option: $1" >&2; usage; exit 2 ;;
        *) PATHS+=("$1"); shift ;;
    esac
done

PURPOSE="$(printf '%s' "$PURPOSE" | tr '\n\r\t' '   ')"

case "$ACTION" in
    status) cmd_status ;;
    check) cmd_check ;;
    claim) cmd_claim ;;
    release) cmd_release ;;
    heartbeat) cmd_heartbeat ;;
    wait) cmd_wait ;;
    clear) cmd_clear ;;
    log) cmd_log ;;
    *)
        echo "Unknown command: $ACTION" >&2
        usage
        exit 2
        ;;
esac
