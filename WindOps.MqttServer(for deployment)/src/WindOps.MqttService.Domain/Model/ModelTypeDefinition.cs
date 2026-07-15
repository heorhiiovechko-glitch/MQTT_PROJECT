namespace WindOps.MqttService.Domain.Model;

/// <summary>
/// One tag layout for a model type. Most types have a single variant; a few
/// (e.g. Type 2) have hardware variants that differ by a tag or two.
/// </summary>
public sealed class ModelTypeVariant
{
    public ModelTypeVariant(string name, IReadOnlyList<TagDefinition> tags)
    {
        Name = name;
        Tags = tags;
        TagsByName = tags.ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);
        RequiredTags = tags.Where(t => !t.Optional).ToArray();
    }

    public string Name { get; }
    public IReadOnlyList<TagDefinition> Tags { get; }
    public IReadOnlyDictionary<string, TagDefinition> TagsByName { get; }

    /// <summary>Tags that must be present in every telemetry message (all non-optional tags).</summary>
    public IReadOnlyList<TagDefinition> RequiredTags { get; }
}

/// <summary>
/// A turbine model type (1..11): its identifying <c>project_version</c> codes and
/// one or more tag variants (Embedded spec Section 6).
/// </summary>
public sealed class ModelTypeDefinition
{
    public ModelTypeDefinition(
        int modelType,
        IReadOnlyList<string> projectVersions,
        IReadOnlyList<ModelTypeVariant> variants)
    {
        ModelType = modelType;
        ProjectVersions = projectVersions;
        Variants = variants;
    }

    public int ModelType { get; }
    public IReadOnlyList<string> ProjectVersions { get; }
    public IReadOnlyList<ModelTypeVariant> Variants { get; }

    /// <summary>The canonical (first) variant — used when generating sample data.</summary>
    public ModelTypeVariant PrimaryVariant => Variants[0];

    public bool AcceptsProjectVersion(string projectVersion) =>
        ProjectVersions.Any(v => string.Equals(v, projectVersion, StringComparison.OrdinalIgnoreCase));
}
