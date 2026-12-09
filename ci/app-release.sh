#!/bin/zsh
# Builds a .NET MAUI app in Release and puts it in front of its testers: iOS to TestFlight, Android to Google
# Play's testing tracks. One script for every app; the app's own settings are in its ci/release.conf, the Mac's in
# ~/.config/spine/release.conf (docs/wiki/app-release.md). Run by the reusable workflow
# .github/workflows/app-release.yml on a self-hosted runner on a Mac, or by hand from the app's repository:
#
#   app-release.sh ios|android [--upload-only] [--dry-run]
#
#   --upload-only   Android: upload the AAB that is already built
#   --dry-run       check the settings, the tools and the key files and say what would run; builds and uploads nothing
#
# Nothing secret is in this file or in either settings file: the keys stay on the Mac (a keys folder, the macOS
# keychain, the App Store Connect API key) and are read here, never printed.
set -euo pipefail

step() { print -P "%B==> $*%b" }
fail() { print -u2 "error: $*"; exit 1 }
# A setting that must be there: the app's (ci/release.conf), or the Mac's (which the app's may give instead).
app_setting() { [[ -n ${(P)1:-} ]] || fail "$1${2:+ ($2)} is not set in $CONF" }
mac_setting() { [[ -n ${(P)1:-} ]] || fail "$1${2:+ ($2)} is not set in $MACHINE_CONF or $CONF" }

PLATFORM=""
UPLOAD_ONLY=0
DRY_RUN=0
for arg in "$@"; do
    case $arg in
        ios|android) PLATFORM=$arg ;;
        --upload-only) UPLOAD_ONLY=1 ;;
        --dry-run) DRY_RUN=1 ;;
        *) fail "unknown argument $arg (ios|android [--upload-only] [--dry-run])" ;;
    esac
done
[[ -n $PLATFORM ]] || fail "say ios or android"

# The app is the repository the script is run in; RELEASE_APP_ROOT names another.
ROOT=${RELEASE_APP_ROOT:-$PWD}
cd $ROOT
CONF=${RELEASE_CONF:-ci/release.conf}
[[ -f $CONF ]] || fail "no $CONF in $ROOT: run this from the app's repository"

# The Mac's settings first (the Apple team, the App Store Connect key, where the keys are), then the app's, which
# may override them.
MACHINE_CONF=${SPINE_RELEASE_CONF:-$HOME/.config/spine/release.conf}
[[ -f $MACHINE_CONF ]] && source $MACHINE_CONF
source $CONF

app_setting APP
app_setting PROJECT
app_setting BUNDLE_ID
app_setting PLATFORMS
FRAMEWORK=${FRAMEWORK:-net11.0}
PUSH=${PUSH:-none}

if [[ -n ${DOTNET_DIR:-} ]]; then
    export PATH="$DOTNET_DIR:$PATH" DOTNET_ROOT="$DOTNET_DIR"
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
# Several apps' runners are one user on one Mac. MSBuild's reused worker nodes and its build server outlive a job, so
# the runner's clean-up at the end of one app's job killed them while the next app's job was using them, and that
# build stopped silently in restore. Each job keeps its own MSBuild processes.
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0

KEYS=${APP_KEYS:-$HOME/Documents/AppKeys}
XCODE=${RELEASE_XCODE:-$(xcode-select -p)}
OUT=$ROOT/artifacts/release

# What a dry run found missing; a real run stops at the first.
PROBLEMS=()
need() { # message: a problem in a dry run, the end of a real one
    if (( DRY_RUN )); then PROBLEMS+=("$*"); else fail "$*"; fi
}
need_tool() { command -v $1 >/dev/null || need "$1 is not on the PATH" }
would() { print -r -- "would run: ${(j: :)${(q-)@}}" }

# Files the build needs that git does not have (APP_FILES in release.conf: "repo path=key file").
put_files() {
    local pair
    for pair in ${APP_FILES[@]:-}; do
        local target=${pair%%=*} source=$KEYS/${pair#*=}
        [[ -f $source ]] || { need "missing $source for $target"; continue }
        if (( DRY_RUN )); then print "would copy a key file to $target"; else cp $source $target; fi
    done
}

ios() {
    mac_setting TEAM_ID "the Apple team"
    mac_setting ASC_KEY_ID "the id of the App Store Connect API key"
    mac_setting ASC_ISSUER "the App Store Connect issuer id"
    local asc_key=${ASC_KEY:-$KEYS/AuthKey_$ASC_KEY_ID.p8}
    [[ -f $asc_key ]] || need "no App Store Connect API key at $asc_key"
    [[ -x $XCODE/usr/bin/xcodebuild ]] || need "no Xcode at $XCODE (RELEASE_XCODE)"
    need_tool dotnet

    # The push environment: Spine tells the server which APNs host a token belongs to from Info.plist. A store
    # build must say production; "property" sets it at build time, "plist" (the development profile only allows a
    # development archive) sets it in the archive before the export, which signs it for the App Store.
    local push=()
    case $PUSH in
        property) push=(-p:SpinePushNotificationsEnvironment=production) ;;
        plist) push=(-p:SpinePushNotificationsEnvironment=development) ;;
        none) ;;
        *) need "PUSH is $PUSH; it is none, property or plist" ;;
    esac

    local publish=(dotnet publish $PROJECT -f $FRAMEWORK-ios -c Release -r ios-arm64 -p:ArchiveOnBuild=true $push)
    if (( DRY_RUN )); then
        would $publish
        print "would export the newest archive of $BUNDLE_ID for App Store Connect (team $TEAM_ID, automatic signing) with xcodebuild from $XCODE"
        print "would upload the .ipa to App Store Connect (TestFlight) with altool"
        return
    fi

    mkdir -p $OUT
    local stamp=$OUT/ios.stamp
    touch $stamp

    step "Archive $APP for iOS"
    $publish

    local archive="" candidate
    for candidate in ~/Library/Developer/Xcode/Archives/*/*.xcarchive(N/om); do
        [[ $candidate -nt $stamp ]] || continue
        [[ $(/usr/libexec/PlistBuddy -c "Print :ApplicationProperties:CFBundleIdentifier" $candidate/Info.plist 2>/dev/null) == $BUNDLE_ID ]] || continue
        archive=$candidate
        break
    done
    [[ -n $archive ]] || fail "no new archive for $BUNDLE_ID"
    local app=$archive/Products/$(/usr/libexec/PlistBuddy -c "Print :ApplicationProperties:ApplicationPath" $archive/Info.plist)
    [[ $PUSH == plist ]] && plutil -replace SpinePushNotificationsEnvironment -string production $app/Info.plist
    print "$archive: $(/usr/libexec/PlistBuddy -c "Print :CFBundleShortVersionString" $app/Info.plist) ($(/usr/libexec/PlistBuddy -c "Print :CFBundleVersion" $app/Info.plist))"

    step "Export for App Store Connect"
    cat > $OUT/ExportOptions.plist <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>method</key><string>app-store-connect</string>
<key>teamID</key><string>$TEAM_ID</string>
<key>signingStyle</key><string>automatic</string>
<key>destination</key><string>export</string>
<key>uploadSymbols</key><true/>
<key>manageAppVersionAndBuildNumber</key><false/>
</dict></plist>
EOF
    rm -rf $OUT/export-ios
    DEVELOPER_DIR=$XCODE xcodebuild -exportArchive -archivePath $archive -exportPath $OUT/export-ios \
        -exportOptionsPlist $OUT/ExportOptions.plist -allowProvisioningUpdates \
        -authenticationKeyPath $asc_key -authenticationKeyID $ASC_KEY_ID -authenticationKeyIssuerID $ASC_ISSUER
    local ipa=($OUT/export-ios/*.ipa(N))
    (( ${#ipa} )) || fail "the export made no .ipa"

    step "Upload to App Store Connect (TestFlight)"
    DEVELOPER_DIR=$XCODE API_PRIVATE_KEYS_DIR=${asc_key:h} xcrun altool --upload-app -f $ipa[1] -t ios \
        --apiKey $ASC_KEY_ID --apiIssuer $ASC_ISSUER
}

android() {
    app_setting PLAY_TRACKS
    local play_key=${PLAY_PUBLISHER_KEY:-}
    [[ -n $play_key ]] || need "PLAY_PUBLISHER_KEY (the Play service account's key file) is not set in $MACHINE_CONF or $CONF"
    local aab=$ROOT/${PROJECT:h}/bin/Release/$FRAMEWORK-android/publish/$BUNDLE_ID-Signed.aab
    local publish=()

    if (( ! UPLOAD_ONLY )); then
        app_setting KEYSTORE
        app_setting KEY_ALIAS
        app_setting KEYCHAIN_SERVICE
        app_setting KEYCHAIN_ACCOUNT
        local keystore=$KEYS/$KEYSTORE
        [[ -f $keystore ]] || need "no upload keystore at $keystore"
        need_tool dotnet
        publish=(dotnet publish $PROJECT -f $FRAMEWORK-android -c Release
            -p:AndroidPackageFormat=aab -p:AndroidKeyStore=true
            -p:AndroidSigningKeyStore=$keystore -p:AndroidSigningKeyAlias=$KEY_ALIAS
            -p:AndroidSigningStorePass=env:RELEASE_KEYSTORE_PASS -p:AndroidSigningKeyPass=env:RELEASE_KEYSTORE_PASS)
        if (( DRY_RUN )); then
            # The item's attributes, not its password.
            security find-generic-password -s $KEYCHAIN_SERVICE -a $KEYCHAIN_ACCOUNT >/dev/null 2>&1 ||
                need "the keychain has no item $KEYCHAIN_SERVICE for $KEYCHAIN_ACCOUNT"
        else
            local pass
            pass=$(security find-generic-password -s $KEYCHAIN_SERVICE -a $KEYCHAIN_ACCOUNT -w 2>/dev/null) ||
                fail "the keychain gave no password for $KEYCHAIN_SERVICE (is the login keychain unlocked for the runner?)"
            export RELEASE_KEYSTORE_PASS=$pass
            step "Build the signed AAB for $APP"
            $publish
        fi
    fi
    [[ -n $play_key && ! -f $play_key ]] && need "no Play service-account key at $play_key"
    need_tool gcloud
    need_tool curl
    need_tool python3

    if (( DRY_RUN )); then
        (( ${#publish} )) && would $publish
        (( UPLOAD_ONLY )) && [[ ! -f $aab ]] && need "no AAB at $aab"
        print "would upload ${aab#$ROOT/} to Google Play and release it on: $PLAY_TRACKS"
        return
    fi
    [[ -f $aab ]] || fail "no AAB at $aab"

    step "Upload to Google Play ($PLAY_TRACKS)"
    # The service account signs in to a gcloud configuration of its own, so the user's gcloud login is left alone.
    export CLOUDSDK_CONFIG=$(mktemp -d)
    trap 'rm -rf "$CLOUDSDK_CONFIG"' EXIT
    gcloud auth activate-service-account --key-file=$play_key --quiet 2>/dev/null
    local token=$(gcloud auth print-access-token --scopes=https://www.googleapis.com/auth/androidpublisher)
    local api=https://androidpublisher.googleapis.com/androidpublisher/v3/applications/$BUNDLE_ID

    call() { # method url [curl args…]: fails with Play's own message
        local out
        out=$(curl -sS -X $1 -H "Authorization: Bearer $token" "${@:3}" -w '\n%{http_code}' $2)
        [[ ${out##*$'\n'} == 2* ]] || fail "${out%$'\n'*}"
        print -r -- "${out%$'\n'*}"
    }
    field() { python3 -c "import sys, json; print(json.load(sys.stdin)$1)" }

    local edit=$(call POST $api/edits -H 'Content-Type: application/json' -d '{}' | field "['id']")
    print "Uploading ${aab:t} ($(du -h $aab | cut -f1))…"
    local code=$(call POST "https://androidpublisher.googleapis.com/upload/androidpublisher/v3/applications/$BUNDLE_ID/edits/$edit/bundles?uploadType=media" \
        -H 'Content-Type: application/octet-stream' --data-binary @$aab | field "['versionCode']")
    local name=$(python3 -c 'import re, sys; print(re.search(r"versionName=\"([^\"]+)\"", open(sys.argv[1]).read()).group(1))' \
        $ROOT/${PROJECT:h}/obj/Release/$FRAMEWORK-android/android/AndroidManifest.xml 2>/dev/null || true)
    # One edit puts the bundle on every track; a closed track's release goes to Google's review on commit.
    local track
    for track in ${=PLAY_TRACKS}; do
        local body=$(TRACK=$track CODE=$code NAME=$name python3 -c '
import json, os
code, name = os.environ["CODE"], os.environ["NAME"]
release = {"name": "%s (%s)" % (code, name) if name else code, "versionCodes": [code], "status": "completed"}
print(json.dumps({"track": os.environ["TRACK"], "releases": [release]}))')
        call PUT "$api/edits/${edit}/tracks/${track}" -H 'Content-Type: application/json' -d $body >/dev/null
    done
    call POST "$api/edits/${edit}:commit" >/dev/null
    print "Released $code${name:+ ($name)} on: $PLAY_TRACKS."
}

[[ $PLATFORMS == *$PLATFORM* ]] || fail "$APP is not released for $PLATFORM here (PLATFORMS=$PLATFORMS)"
[[ -e $PROJECT ]] || need "no project at $PROJECT"
(( DRY_RUN )) && step "Dry run for $APP ($PLATFORM): nothing is built or uploaded"
put_files
case $PLATFORM in
    ios) ios ;;
    android) android ;;
esac

if (( DRY_RUN )); then
    if (( ${#PROBLEMS} )); then
        print -u2 "\n${#PROBLEMS} thing(s) a real run would stop at:"
        print -u2 -l -- "  - "${^PROBLEMS}
        exit 1
    fi
    print "\nNothing missing."
fi
