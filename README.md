# Configarr templates

Quality profiles and size/scoring policies for Sonarr and Radarr, loaded through
[Configarr](https://configarr.de/).

## Profiles

Both [Radarr](radarr/) and [Sonarr](sonarr/) have German and English variants of
these profiles:

| Profile | Preferred resolution | Lower-ranked fallback |
| --- | --- | --- |
| 720p | 720p | 1080p |
| 1080p | 1080p | 720p |
| 2160p | 2160p | 1080p |
| 720p + SD (Sonarr only) | 720p | 1080p, then SD |

Each HD resolution groups Bluray, WEBDL and WEBRip together. The 720p profiles
rank 720p above 1080p; they do not let the two resolutions compete on codec or
file size alone. The target resolution is the quality upgrade cutoff.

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
      - template: https://raw.githubusercontent.com/cytoph/configarr-templates/refs/heads/main/radarr/german-720p.json
        source: TRASH
      - ... # Add the remaining profile includes here, before the policy.
      - template: https://raw.githubusercontent.com/cytoph/configarr-templates/refs/heads/main/radarr/policy.yml
        source: RECYCLARR
```

For Sonarr, use the same structure under `sonarr`, with Sonarr's service URL,
secret and template URLs. Include its additional German and English
`720p-sd.json` profiles before [sonarr/policy.yml](sonarr/policy.yml).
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
| Radarr | 720p | 4 | 15 | 40 |
| Radarr | 1080p | 5 | 25 | 85 |
| Radarr | 2160p | 15 | 90 | 300 |
| Sonarr | 720p | 2 | 10 | 40 |
| Sonarr | 1080p | 3 | 20 | 85 |
| Sonarr | 2160p | 8 | 60 | 300 |

Values are MB/min, applied to Bluray, WEBDL and WEBRip at each resolution. On Sonarr
v4 and Radarr these definitions are global per quality, not per profile. Minimum
and maximum are rejection limits. Preferred size is a ranking target, not a hard
cap or a guarantee that the smallest release wins.

- x265 (HD) scores `1500` in the German and English profiles.
- German Microsized scores `0` in the German profiles, with no penalty for this group classification.
- Other custom formats use the profile defaults, including language preferences and low-quality exclusions.

The size limits and score assignments are defined in [radarr/policy.yml](radarr/policy.yml)
and [sonarr/policy.yml](sonarr/policy.yml).
