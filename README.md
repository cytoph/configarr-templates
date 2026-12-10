# Configarr templates

Quality profiles and size/scoring policies for Sonarr and Radarr, loaded through
[Configarr](https://configarr.de/).

## Profiles

Both [Radarr](radarr/) and [Sonarr](sonarr/) have German and English variants of
these profiles:

| Profile | Accepted qualities |
| --- | --- |
| Compact | 720p and 1080p Bluray, WEBDL, WEBRip in one group |
| 1080p | 1080p Bluray, WEBDL, WEBRip |
| 2160p | 2160p Bluray, WEBDL, WEBRip |
| SD | 480p/576p Bluray, 480p WEBDL/WEBRip, DVD, SDTV in one group |

Compact lets accepted 720p and 1080p releases compete on custom-format scores,
including the x265 preference, without a separate resolution rank.

No profile automatically falls back outside its accepted qualities. Choose
lower-resolution exceptions through interactive search, using manual import if
needed. Keep the target profile assigned for later eligible upgrades, or select
SD explicitly when SD is the intended target.

## Usage

Include the profile JSON URLs with `source: TRASH`, then the application's policy
URL with `source: RECYCLARR`. Later policy scores override the profile defaults.
The policies target the profile names used here; keep those names when using the
policies unchanged.

This abbreviated example shows the include order for Radarr. Replace the
placeholders with your instance settings; the API key can also use Configarr's
`!secret` syntax.

```yaml
radarr:
  movies:
    base_url: "<RADARR_URL>"
    api_key: "<API_KEY>"
    include:
      - template: https://raw.githubusercontent.com/cytoph/configarr-templates/refs/heads/main/radarr/german-compact.json
        source: TRASH
      - ... # Add the remaining profile includes here, before the policy.
      - template: https://raw.githubusercontent.com/cytoph/configarr-templates/refs/heads/main/radarr/policy.yml
        source: RECYCLARR
```

Include all profiles referenced by the policy.
For Sonarr, use the same structure under `sonarr`, with Sonarr's
service URL, secret and template URLs, followed by [sonarr/policy.yml](sonarr/policy.yml).
List all includes in the consuming configuration; Configarr does not load
nested includes from templates.

The URLs track `main`, so published changes take effect on the next Configarr run.
The consumer must trigger or schedule that run; publishing alone does not run
Configarr. Publish new templates before referencing them, and check sync logs
for failed URL includes.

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

- x265 (HD) scores `1500` in the German and English profiles.
- German Microsized scores `0` in the German profiles, with no penalty for this group classification.
- Compact neutralizes the German 1080p Booster, 1080p and 720p scores so resolution bonuses do not bias its shared group.
- Other custom formats use the profile defaults, including language preferences and low-quality exclusions.

The size limits and score assignments are defined in [radarr/policy.yml](radarr/policy.yml)
and [sonarr/policy.yml](sonarr/policy.yml).
