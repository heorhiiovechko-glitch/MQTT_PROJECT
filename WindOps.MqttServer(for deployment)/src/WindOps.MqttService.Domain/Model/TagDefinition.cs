namespace WindOps.MqttService.Domain.Model;

/// <summary>
/// A single tag within a model type: its exact JSON key, expected value kind,
/// and whether it may be omitted (server-side stamps only).
/// </summary>
public sealed record TagDefinition(string Name, TagKind Kind, bool Optional = false);
