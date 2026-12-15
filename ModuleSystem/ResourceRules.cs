using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.RepresentationModel;

namespace Content.ModuleSystem;

/// <summary>
/// Resource rules of all present modules (each module's <see cref="ContentModule.RulesFile"/>).
/// Paths are normalized: rooted, '/' separators, no trailing slash.
/// </summary>
internal sealed class ResourceRules
{
    /// Excluded files or folders.
    public IReadOnlyList<string> Exclusions { get; }

    public bool IsEmpty => Exclusions.Count == 0;

    public ResourceRules(IReadOnlyList<string> exclusions)
    {
        Exclusions = exclusions;
    }

    /// <summary>
    /// Reads the rules of every enabled module from the checkout at <paramref name="repoRoot"/>.
    /// A required module must have a rules file; an optional one may leave it out.
    /// </summary>
    public static ResourceRules Load(string repoRoot)
    {
        var exclusions = new List<string>();

        foreach (var module in ContentModules.Enabled)
        {
            var path = Path.Combine(repoRoot, module.RulesFile);
            if (!File.Exists(path))
            {
                if (module.Optional)
                    continue;

                throw new FileNotFoundException($"Resource rules file {path} not found.");
            }

            exclusions.AddRange(Parse(File.ReadAllText(path), module.RulesFile));
        }

        return new ResourceRules(exclusions);
    }

    /// <summary>Parses one rules file: a YAML sequence of paths. A file with only comments is empty.</summary>
    public static List<string> Parse(string yaml, string source)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(yaml));

        var result = new List<string>();
        if (stream.Documents.Count == 0)
            return result;

        if (stream.Documents[0].RootNode is not YamlSequenceNode sequence)
            throw new InvalidDataException($"{source}: expected a list of resource paths.");

        foreach (var node in sequence)
        {
            if (node is not YamlScalarNode { Value: { } value })
                throw new InvalidDataException($"{source}: line {node.Start.Line}: expected a resource path.");

            result.Add(Normalize(value, $"{source}: line {node.Start.Line}"));
        }

        return result;
    }

    private static string Normalize(string path, string where)
    {
        path = path.Trim().TrimEnd('/');

        if (!path.StartsWith('/') || path.Length < 2)
            throw new InvalidDataException($"{where}: '{path}' must be a rooted resource path below / (`/Textures/Foo` instead of `Textures/Foo`).");

        if (path.Contains('\\') || path.Contains("//") || Array.Exists(path.Split('/'), s => s is "." or ".."))
            throw new InvalidDataException($"{where}: '{path}' must be a plain path with '/' separators.");

        return path;
    }

    /// <summary>Whether <paramref name="path"/> is <paramref name="prefix"/> or inside it.</summary>
    public static bool IsUnder(string path, string prefix)
    {
        return path.StartsWith(prefix, StringComparison.Ordinal) &&
               (path.Length == prefix.Length || path[prefix.Length] == '/');
    }

    /// <summary>Whether a resource path is excluded. Accepts rooted (<c>/Textures/x.png</c>) or relative (<c>Textures/x.png</c>) paths.</summary>
    public bool IsExcluded(string path)
    {
        if (!path.StartsWith('/'))
            path = "/" + path;

        return Exclusions.Any(prefix => IsUnder(path, prefix));
    }
}
