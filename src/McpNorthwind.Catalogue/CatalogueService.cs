// Catalogue service — paper Chapter 13 §13.1.
//
// Loads and validates the YAML server-catalogue manifest. A real catalogue
// lives in a registry (git-backed, signed) and is fetched at host startup.

using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace McpNorthwind.Catalogue;

public sealed class CatalogueService
{
    private readonly IDeserializer _yaml = new DeserializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    public CatalogueEntry Load(string yaml)
    {
        var entry = _yaml.Deserialize<CatalogueEntry>(yaml)
            ?? throw new InvalidOperationException("Catalogue YAML deserialised to null.");

        Validate(entry);
        return entry;
    }

    private static void Validate(CatalogueEntry e)
    {
        if (string.IsNullOrWhiteSpace(e.Id))           throw new InvalidOperationException("catalogue.id is required");
        if (string.IsNullOrWhiteSpace(e.Version))      throw new InvalidOperationException("catalogue.version is required");
        if (string.IsNullOrWhiteSpace(e.Owner?.Team))  throw new InvalidOperationException("catalogue.owner.team is required");
        if (e.Tools.Count == 0)                        throw new InvalidOperationException("catalogue.tools must contain at least one tool");

        foreach (var t in e.Tools)
        {
            if (string.IsNullOrWhiteSpace(t.Name))             throw new InvalidOperationException("tool.name is required");
            if (string.IsNullOrWhiteSpace(t.Description))      throw new InvalidOperationException($"tool {t.Name} has no description");
            if (t.Authorization?.Scopes is null || t.Authorization.Scopes.Count == 0)
                throw new InvalidOperationException($"tool {t.Name} has no required scopes");
        }
    }
}

public sealed class CatalogueEntry
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Version { get; set; } = "";
    public string Description { get; set; } = "";
    public CatalogueOwner? Owner { get; set; }
    public CatalogueClassification? Classification { get; set; }
    public CatalogueEndpoint? Endpoint { get; set; }
    public List<CatalogueTool> Tools { get; set; } = new();
}

public sealed class CatalogueOwner
{
    public string Team { get; set; } = "";
    public string Email { get; set; } = "";
}

public sealed class CatalogueClassification
{
    public string Sensitivity { get; set; } = "internal";
    public List<string> ComplianceTags { get; set; } = new();
}

public sealed class CatalogueEndpoint
{
    public string Url { get; set; } = "";
    public string Transport { get; set; } = "http";
    public string Audience { get; set; } = "";
}

public sealed class CatalogueTool
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public CatalogueAuthorization? Authorization { get; set; }
    public string SideEffects { get; set; } = "none";
    public string Idempotency { get; set; } = "idempotent";
}

public sealed class CatalogueAuthorization
{
    public List<string> Scopes { get; set; } = new();
    public bool TransactionalConsent { get; set; }
}
