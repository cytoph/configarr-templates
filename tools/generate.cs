#:package YamlDotNet@18.1.1
#:property TargetFramework=net10.0
#:property PublishAot=false

using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;

const string SourceRelativePath = "source/profiles.json";
const string OutputRelativePath = "build";

string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(SourceFile())!, ".."));

if (args.Length > 1)
{
    throw new ArgumentException("Usage: dotnet run tools/generate.cs -- [output-directory]");
}

string output = args.Length == 1 ? Path.GetFullPath(args[0]) : Path.Combine(root, OutputRelativePath);
using JsonDocument document = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, SourceRelativePath)));
JsonElement data = document.RootElement;

ISerializer serializer = new SerializerBuilder().DisableAliases().WithNewLine("\n").Build();
Directory.CreateDirectory(output);

foreach (JsonProperty application in data.GetProperty("applications").EnumerateObject())
{
    string path = Path.Combine(output, application.Name + ".yml");
    string yaml = serializer.Serialize(Build(data, application.Value));
    YamlStream validation = new();
    validation.Load(new StringReader(yaml));

    using FileStream stream = new(path, FileMode.Create, FileAccess.Write);
    using StreamWriter writer = new(stream, new UTF8Encoding(false));

    writer.Write(yaml);

    Console.WriteLine(path);
}

static string SourceFile([CallerFilePath] string path = "") => path;

static Dictionary<string, object> Build(JsonElement data, JsonElement settings)
{
    JsonElement groups = data.GetProperty("quality_groups");
    JsonElement defaults = data.GetProperty("profile_defaults");
    JsonElement policy = data.GetProperty("language_policy");
    JsonElement specificationDefaults = policy.GetProperty("specification_defaults");
    int languageScore = policy.GetProperty("score").GetInt32();
    Dictionary<string, string> formatIds = settings.GetProperty("format_groups").EnumerateObject()
        .SelectMany(g => g.Value.EnumerateObject()).ToDictionary(p => p.Name, p => p.Value.GetString()!);
    List<Dictionary<string, object>> profiles = [];
    List<(string Language, string Variant, string Name)> selections = [];
    List<object> formats = [];
    List<object> definitions = [];

    foreach (JsonProperty language in data.GetProperty("languages").EnumerateObject())
    {
        List<object> specifications = [];

        foreach (string requirement in Strings(language.Value.GetProperty("required_languages")))
        {
            specifications.Add(new Dictionary<string, object>
            {
                ["name"] = requirement,
                ["implementation"] = specificationDefaults.GetProperty("implementation").GetString()!,
                ["required"] = specificationDefaults.GetProperty("required").GetBoolean(),
                ["negate"] = specificationDefaults.GetProperty("negate").GetBoolean(),
                ["fields"] = new Dictionary<string, object>
                {
                    ["value"] = policy.GetProperty("requirements").GetProperty(requirement).GetProperty("value").GetInt32(),
                    ["exceptLanguage"] = specificationDefaults.GetProperty("exceptLanguage").GetBoolean(),
                },
            });
        }

        definitions.Add(new Dictionary<string, object>
        {
            ["trash_id"] = language.Value.GetProperty("format_id").GetString()!,
            ["name"] = language.Value.GetProperty("format_name").GetString()!,
            ["trash_scores"] = new Dictionary<string, object> { ["default"] = languageScore },
            ["includeCustomFormatWhenRenaming"] = policy.GetProperty("includeCustomFormatWhenRenaming").GetBoolean(),
            ["specifications"] = specifications,
        });

        foreach (JsonProperty variant in data.GetProperty("variants").EnumerateObject())
        {
            string name = $"[{language.Name}] {variant.Name}";
            Dictionary<string, object> profile = new()
            {
                ["name"] = name,
                ["min_format_score"] = languageScore + defaults.GetProperty("min_format_score").GetInt32(),
                ["upgrade"] = new Dictionary<string, object>
                {
                    ["allowed"] = defaults.GetProperty("upgrade").GetProperty("allowed").GetBoolean(),
                    ["until_quality"] = "Merged " + variant.Name,
                    ["until_score"] = languageScore + language.Value.GetProperty("upgrade_score").GetInt32(),
                    ["min_format_score"] = defaults.GetProperty("upgrade").GetProperty("min_format_score").GetInt32(),
                },
                ["qualities"] = (Dictionary<string, object>[])[new()
                {
                    ["name"] = "Merged " + variant.Name,
                    ["qualities"] = Strings(variant.Value).SelectMany(group => Strings(groups.GetProperty(group))).ToArray(),
                }],
                ["quality_sort"] = defaults.GetProperty("quality_sort").GetString()!,
            };

            if (language.Value.TryGetProperty("score_set", out JsonElement scoreSet))
            {
                profile["score_set"] = scoreSet.GetString()!;
            }

            foreach (JsonProperty property in settings.GetProperty("profile_defaults").EnumerateObject())
            {
                profile[property.Name] = property.Value.GetString()!;
            }

            profiles.Add(profile);
            selections.Add((language.Name, variant.Name, name));
            Dictionary<string, string> identifiers = new();

            foreach (JsonElement selection in settings.GetProperty("format_selections").EnumerateArray())
            {
                if (!Matches(selection.GetProperty("match"), language.Name, variant.Name))
                {
                    continue;
                }

                foreach (string group in Strings(selection.GetProperty("groups")))
                {
                    foreach (JsonProperty property in settings.GetProperty("format_groups").GetProperty(group).EnumerateObject())
                    {
                        identifiers[property.Name] = property.Value.GetString()!;
                    }
                }
            }

            formats.Add(new Dictionary<string, object>
            {
                ["trash_ids"] = identifiers.Values.ToArray(),
                ["assign_scores_to"] = (Dictionary<string, object>[])[new() { ["name"] = name }],
            });
        }

        formats.Add(new Dictionary<string, object>
        {
            ["trash_ids"] = (string[])[language.Value.GetProperty("format_id").GetString()!],
            ["assign_scores_to"] = selections.Where(s => s.Language == language.Name).Select(s => new Dictionary<string, object>
            {
                ["name"] = s.Name,
                ["score"] = languageScore,
            }).ToArray(),
        });
    }

    foreach (JsonElement rule in settings.GetProperty("score_rules").EnumerateArray())
    {
        Dictionary<string, object>[] assignments = selections
            .Where(profile => Matches(rule.GetProperty("match"), profile.Language, profile.Variant))
            .Select(p => new Dictionary<string, object>
            {
                ["name"] = p.Name,
                ["score"] = rule.GetProperty("score").GetInt32(),
            }).ToArray();

        formats.Add(new Dictionary<string, object>
        {
            ["trash_ids"] = Strings(rule.GetProperty("formats")).Select(f => formatIds[f]).ToArray(),
            ["assign_scores_to"] = assignments,
        });
    }

    List<object> sizes = [];

    foreach (JsonProperty sizeGroup in settings.GetProperty("sizes").EnumerateObject())
    {
        foreach (string name in Strings(groups.GetProperty(sizeGroup.Name)))
        {
            Dictionary<string, object> size = new() { ["quality"] = name };

            foreach (JsonProperty property in sizeGroup.Value.EnumerateObject())
            {
                size[property.Name] = property.Value.GetInt32();
            }

            sizes.Add(size);
        }
    }

    return new Dictionary<string, object>
    {
        ["quality_profiles"] = profiles,
        ["customFormatDefinitions"] = definitions,
        ["custom_formats"] = formats,
        ["quality_definition"] = new Dictionary<string, object> { ["qualities"] = sizes },
    };
}

static string[] Strings(JsonElement element) => element.EnumerateArray().Select(e => e.GetString()!).ToArray();

static bool Matches(JsonElement match, string language, string variant)
{
    return (!match.TryGetProperty("language", out JsonElement selectedLanguage) || Contains(selectedLanguage, language))
        && (!match.TryGetProperty("variant", out JsonElement selectedVariant) || Contains(selectedVariant, variant));
}

static bool Contains(JsonElement selector, string value)
{
    return selector.ValueKind == JsonValueKind.Array ? Strings(selector).Contains(value) : selector.GetString() == value;
}
