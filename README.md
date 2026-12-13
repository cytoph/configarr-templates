# Configarr templates

Quality profiles and size/scoring policies for Sonarr and Radarr, loaded through
[Configarr](https://configarr.de/).

## Profiles

Both Radarr and Sonarr offer these audio requirements:

- `[German + Original]` requires German and the title's original audio (the default choice).
- `[German]` requires German audio; `[English]` requires English audio for exceptions.

Additional audio is welcome in every family; subtitles and player audio selection
are outside this policy. Requirements use detected release languages and original-language
metadata, not a guarantee of actual tracks. Unknown original language cannot satisfy
Original; German audio satisfies both requirements when the original language is German.

| Profile | Accepted qualities |
| --- | --- |
| Compact | 720p and 1080p Bluray, WEBDL, WEBRip in one group |
| 1080p | 1080p Bluray, WEBDL, WEBRip |
| 2160p | 2160p Bluray, WEBDL, WEBRip |
| SD | 480p/576p Bluray, 480p WEBDL/WEBRip, DVD, SDTV in one group |

Compact places accepted 720p and 1080p releases in one quality group without
a resolution or codec bonus.

No profile automatically falls back outside its accepted qualities. Choose
lower-resolution exceptions through interactive search, using manual import if
needed. Keep the target profile assigned for later eligible upgrades, or select
SD explicitly when SD is the intended target.

## Usage

Include one complete release asset per application with `source: RECYCLARR`.
Keep the profile names unchanged so score assignments match. Replace the
whole-value placeholders below with your instance settings; API keys can also
use Configarr's `!secret` syntax.

```yaml
radarr:
  movies:
    base_url: "<RADARR_URL>"
    api_key: "<API_KEY>"
    include:
      - template: https://github.com/cytoph/configarr-templates/releases/latest/download/radarr.yml
        source: RECYCLARR
sonarr:
  series:
    base_url: "<SONARR_URL>"
    api_key: "<API_KEY>"
    include:
      - template: https://github.com/cytoph/configarr-templates/releases/latest/download/sonarr.yml
        source: RECYCLARR
```

These URLs track the latest published release, not unbuilt source on `main`.
Each asset contains the profiles, size policy and score assignments without nested includes.
Publish a release before consuming these URLs. Published changes take effect on the next Configarr run.
The consumer must trigger or schedule that run; publishing alone does not run
Configarr. Check sync logs for failed URL includes.

See [Configarr's template documentation](https://configarr.de/docs/configuration/config-file/#templates)
for the supported formats and configuration options.

## Policy

| Application | Resolution | Minimum | Preferred | Maximum |
| --- | --- | ---: | ---: | ---: |
| Radarr | SD | 1 | 10 | 60 |
| Radarr | 720p | 4 | 15 | 120 |
| Radarr | 1080p | 5 | 25 | 200 |
| Radarr | 2160p | 15 | 90 | 600 |
| Sonarr | SD | 1 | 8 | 60 |
| Sonarr | 720p | 2 | 10 | 120 |
| Sonarr | 1080p | 3 | 20 | 200 |
| Sonarr | 2160p | 8 | 60 | 600 |

Values are MB/min, applied to the accepted qualities listed above. In Sonarr
and Radarr these definitions are global per quality, not per profile. Minimum
and maximum are rejection limits. Preferred size is a ranking target, not a hard
cap or a guarantee that the smallest release wins. Maxima are safety ceilings,
not everyday size budgets; acceptable larger releases can still be selected.

TRaSH supplies custom-format detection rules; this repository supplies every score.
Formats remain assigned even at `0`, so their matches remain visible. Updates to
TRaSH detection rules still apply, but its recommended scores are not inherited.

| Custom formats | Score |
| --- | ---: |
| Required audio for the profile's family | +100000 |
| Repack/Proper, second revision, third revision | +5 / +6 / +7 |
| x265 (HD), release-group tiers, German Scene, German Microsized, additional language and resolution preferences | 0 |
| LQ, LQ (Release Title), BR-DISK, Extras, AV1 | -35000 in German families; -10000 in English |
| German LQ, German LQ (release title), Not German or English | -35000 in German families |
| Line/Mic Dubbed and 3D (Radarr), Upscaled (Sonarr) | -35000 in German families; -10000 in English |
| Generated Dynamic HDR (Radarr) | 0 in German families; -10000 in English |

The minimum score is `100000`. Required audio supplies that score; correction
bonuses cannot admit a release missing required audio or compensate for an exclusion.
All profiles allow upgrades with a minimum score improvement of `1` and a cutoff
of `100007`, the required-audio score plus the highest correction bonus. A smaller
release with the same score is not a custom-format upgrade.

Repack/Proper detection uses release-title markers, not a comparison proving that
one release repairs another candidate. Codec and group neutrality removes those
score preferences, but does not guarantee smallest-file-first selection: native
ranking considers other criteria before proximity to preferred size.

## Build and validate

[source/profiles.json](source/profiles.json) stores shared quality groups,
variants, audio requirements and eligibility settings, profile defaults and per-application custom-format groups,
match-based format selections, score rules and size settings. An empty `match`
applies to every profile; `language` and `variant` select source keys with a string
or an array. Language keys also provide profile display prefixes; custom-format
names, IDs and shared requirement values live in the source data.
Configarr's YAML profiles are matched by name. `profile_defaults.format_score`
sets the explicit score for selected formats; matching `score_rules` override it.
The shared upgrade cutoff is relative to the required-audio score. The generator
does not fetch TRaSH data or emit an inherited `score_set`.

Run the file-based generator with the .NET 10 SDK:

```sh
dotnet run tools/generate.cs
```

Output is `build/radarr.yml` and `build/sonarr.yml`, ignored by Git and overwritten
on each run. Select another directory with `dotnet run tools/generate.cs -- <OUTPUT_DIRECTORY>`.

The generator parses each serialized template with YamlDotNet before writing it.
The [workflow](.github/workflows/templates.yml) builds and runs the same generator.
Validation checks YAML syntax only, not Configarr semantics, upstream schemas or
live Sonarr/Radarr behavior.

## Releases

Pull requests build and validate only. Pushes to `main` also publish validated
assets through GitHub CLI. Publication is serialized and skips superseded
revisions. Both assets upload to a draft before it becomes the latest release.
A failed build or validation leaves the previous release available.
