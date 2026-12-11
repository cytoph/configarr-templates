#!/usr/bin/env bash
set -euo pipefail

current=$(gh api "repos/$GITHUB_REPOSITORY/git/ref/heads/main" --jq .object.sha)

if [ "$current" != "$GITHUB_SHA" ]; then
    printf 'Skipping superseded revision\n'
    exit 0
fi

tag="templates-$GITHUB_RUN_NUMBER-$GITHUB_RUN_ATTEMPT-$GITHUB_SHA"
gh release create "$tag" build/radarr.yml build/sonarr.yml \
    --target "$GITHUB_SHA" \
    --draft \
    --latest=false \
    --prerelease=false \
    --title "Templates $GITHUB_SHA" \
    --notes "Generated from $GITHUB_SHA."
current=$(gh api "repos/$GITHUB_REPOSITORY/git/ref/heads/main" --jq .object.sha)

if [ "$current" != "$GITHUB_SHA" ]; then
    printf 'Revision superseded; leaving draft unpublished\n'
    exit 0
fi

gh release edit "$tag" --draft=false --prerelease=false --latest
gh release view "$tag" --json isDraft,assets
