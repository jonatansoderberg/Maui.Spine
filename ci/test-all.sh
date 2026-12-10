#!/usr/bin/env bash
# Runs every test project under tests/ and prints one line per project: the set a release must pass
# (.github/workflows/release.yml runs this file) and the set to run before merging.
#
#   ci/test-all.sh [--no-build] [-c Release|Debug] [--list] [name ...]
#
#   --no-build   the projects are already built (the workflows build Spine.Packages.slnf first)
#   -c           configuration, Release unless given
#   --list       print the projects and run nothing
#   name         run only the projects whose name contains one of these (Core, Voice.Tests, ...)
#
# A test project is found by its folder: nothing here or in a workflow is edited when one is added, but it
# must be in Spine.Packages.slnf, which is what a release builds. DOTNET picks another dotnet than the one
# on the path, for a machine whose first dotnet lacks the MAUI workloads (DOTNET=/usr/local/share/dotnet/dotnet).
# Bash 3 (macOS) and Git Bash (the Windows runner) both run this.
set -uo pipefail

# Not run: these call the real speech services and need keys (docs/wiki/voice.md).
EXCLUDED=("Plugin.Maui.Spine.Voice.LiveTests")

DOTNET="${DOTNET:-dotnet}"
case "$DOTNET" in */*) export DOTNET_ROOT="$(cd "$(dirname "$DOTNET")" && pwd)" ;; esac
CONFIGURATION="Release"
NO_BUILD=""
LIST=0
ONLY=()

while [ $# -gt 0 ]; do
    case "$1" in
        --no-build) NO_BUILD="--no-build" ;;
        -c|--configuration) shift; CONFIGURATION="${1:?-c needs a configuration}" ;;
        --list) LIST=1 ;;
        -h|--help) sed -n '2,14p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
        -*) echo "error: unknown option $1" >&2; exit 2 ;;
        *) ONLY+=("$1") ;;
    esac
    shift
done

cd "$(dirname "$0")/.."

contains() {
    local wanted="$1"; shift
    local item
    for item in "$@"; do [ "$item" = "$wanted" ] && return 0; done
    return 1
}

matches_only() {
    [ ${#ONLY[@]} -eq 0 ] && return 0
    local part
    for part in "${ONLY[@]}"; do
        case "$1" in *"$part"*) return 0 ;; esac
    done
    return 1
}

PROJECTS=()
for project in tests/*/*.csproj; do
    name="$(basename "$project" .csproj)"
    contains "$name" "${EXCLUDED[@]}" && continue
    matches_only "$name" || continue
    PROJECTS+=("$project")
done

if [ ${#PROJECTS[@]} -eq 0 ]; then
    echo "error: no test project matches" >&2
    exit 2
fi

if [ $LIST -eq 1 ]; then
    printf '%s\n' "${PROJECTS[@]}"
    exit 0
fi

# A release builds the solution filter and then tests without building, so a test project outside the
# filter would stop the release at its own turn with an error about a missing file.
MISSING=0
for project in "${PROJECTS[@]}"; do
    if ! tr '\\' '/' < Spine.Packages.slnf | tr -s '/' | grep -q "\"$project\""; then
        echo "error: $project is not in Spine.Packages.slnf" >&2
        [ -n "${GITHUB_ACTIONS:-}" ] && echo "::error title=Test project outside the solution filter::$project is not in Spine.Packages.slnf"
        MISSING=1
    fi
done
[ $MISSING -eq 1 ] && exit 1

RESULTS="artifacts/test-results"
rm -rf "$RESULTS"
mkdir -p "$RESULTS"

# The package tables in the docs are written from the project files; one that is out of date fails here as it
# does in a release (ci/package-tables.py). Not when only some projects were asked for.
check_package_tables() {
    local python
    python="$(command -v python || command -v python3 || true)"
    [ -n "$python" ] || return 0
    echo "==> package tables"
    if "$python" ci/package-tables.py --check > "$RESULTS/package-tables.log" 2>&1; then
        ROWS+=("Package tables (docs)|passed||||")
    else
        cat "$RESULTS/package-tables.log"
        [ -n "${GITHUB_ACTIONS:-}" ] && echo "::error title=Package tables out of date::run python3 ci/package-tables.py and commit the result"
        FAILED+=("package-tables")
        ROWS+=("Package tables (docs)|FAILED||||")
    fi
}

# The wiki's links and anchors lead somewhere, and a feature page has the template's sections in order
# (ci/wiki-check.py, docs/wiki/page-template.md).
check_wiki() {
    local python
    python="$(command -v python || command -v python3 || true)"
    [ -n "$python" ] || return 0
    echo "==> wiki"
    if "$python" ci/wiki-check.py > "$RESULTS/wiki.log" 2>&1; then
        ROWS+=("Wiki links and page shape (docs)|passed||||")
    else
        cat "$RESULTS/wiki.log"
        [ -n "${GITHUB_ACTIONS:-}" ] && echo "::error title=Wiki check failed::run python3 ci/wiki-check.py and fix what it lists"
        FAILED+=("wiki")
        ROWS+=("Wiki links and page shape (docs)|FAILED||||")
    fi
}

counter() {
    sed -n 's/.*<Counters[^>]*[[:space:]]'"$2"'="\([0-9]*\)".*/\1/p' "$1" | head -1
}

ROWS=()
FAILED=()
TOTAL_PASSED=0
TOTAL_FAILED=0
TOTAL_SKIPPED=0

[ ${#ONLY[@]} -eq 0 ] && check_package_tables
[ ${#ONLY[@]} -eq 0 ] && check_wiki

for project in "${PROJECTS[@]}"; do
    name="$(basename "$project" .csproj)"
    short="${name#Plugin.Maui.Spine.}"
    log="$RESULTS/$name.log"
    trx="$RESULTS/$name.trx"
    started=$SECONDS

    echo "==> $name"
    # shellcheck disable=SC2086
    "$DOTNET" test "$project" -c "$CONFIGURATION" $NO_BUILD --nologo \
        --logger "trx;LogFileName=$name.trx" --results-directory "$RESULTS" > "$log" 2>&1
    code=$?
    seconds=$((SECONDS - started))

    passed=0; failed=0; skipped=0
    if [ -f "$trx" ]; then
        total="$(counter "$trx" total)"; executed="$(counter "$trx" executed)"
        passed="$(counter "$trx" passed)"; failed="$(counter "$trx" failed)"
        skipped=$(( ${total:-0} - ${executed:-0} ))
        passed="${passed:-0}"; failed="${failed:-0}"
    fi

    if [ $code -eq 0 ] && [ -f "$trx" ]; then
        outcome="passed"
    elif [ -f "$trx" ] && [ "$failed" -gt 0 ]; then
        outcome="FAILED"
    else
        # No result file, or one without a failed test: the build or the test host broke.
        outcome="BROKEN"
    fi

    if [ "$outcome" != "passed" ]; then
        FAILED+=("$name")
        echo "---- $name: $outcome (dotnet test exited with $code)"
        grep -E '\[FAIL\]|error [A-Z]+[0-9]+' "$log" | sort -u | head -40
        echo "---- last lines of $log"
        tail -60 "$log"
        [ -n "${GITHUB_ACTIONS:-}" ] && echo "::error title=Tests $outcome::$name ($failed failed); the log is in this step's output"
    fi

    TOTAL_PASSED=$((TOTAL_PASSED + passed))
    TOTAL_FAILED=$((TOTAL_FAILED + failed))
    TOTAL_SKIPPED=$((TOTAL_SKIPPED + skipped))
    ROWS+=("$short|$outcome|$passed|$failed|$skipped|${seconds}s")
done

echo
printf '%-28s %-7s %7s %7s %8s %6s\n' "Project" "Result" "Passed" "Failed" "Skipped" "Time"
for row in "${ROWS[@]}"; do
    IFS='|' read -r short outcome passed failed skipped seconds <<< "$row"
    printf '%-28s %-7s %7s %7s %8s %6s\n' "$short" "$outcome" "$passed" "$failed" "$skipped" "$seconds"
done
printf '%-28s %-7s %7s %7s %8s\n' "${#PROJECTS[@]} projects" "" "$TOTAL_PASSED" "$TOTAL_FAILED" "$TOTAL_SKIPPED"

if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
    {
        echo "| Project | Result | Passed | Failed | Skipped | Time |"
        echo "|---|---|---:|---:|---:|---:|"
        for row in "${ROWS[@]}"; do echo "| ${row//|/ | } |"; done
        echo "| **${#PROJECTS[@]} projects** | | $TOTAL_PASSED | $TOTAL_FAILED | $TOTAL_SKIPPED | |"
    } >> "$GITHUB_STEP_SUMMARY"
fi

if [ ${#FAILED[@]} -gt 0 ]; then
    echo
    echo "error: ${#FAILED[@]} of ${#PROJECTS[@]} test projects did not pass: ${FAILED[*]}" >&2
    exit 1
fi
