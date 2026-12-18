using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.RepresentationModel;

namespace Content.ModuleSystem;

internal enum ResourceMapKind
{
    /// <c>/To: /From</c>: To serves From's files only (its own are dropped); From stays.
    Copy,

    /// <c>/To: !Move /From</c>: To serves From's files only (its own are dropped); From is gone.
    Move,

    /// <c>/To: !Merge /From</c>: To serves its own files plus From's, From's winning on the same path; From is gone.
    Merge,
}

/// <summary>Serves the resources at <see cref="From"/> at <see cref="To"/>. Either may be a file or a folder.</summary>
internal sealed record ResourceMapping(string From, string To, ResourceMapKind Kind);

/// <summary>
/// Resource rules of all present modules (each module's <see cref="ContentModule.RulesFile"/>).
/// Paths are normalized: rooted, '/' separators, no trailing slash.
/// No rule path is equal to or inside another one, so the order of rules never matters.
/// </summary>
internal sealed class ResourceRules
{
    public const string MoveTag = "!Move";
    public const string MergeTag = "!Merge";

    /// Excluded files or folders.
    public IReadOnlyList<string> Exclusions { get; }

    public IReadOnlyList<ResourceMapping> Mappings { get; }

    public bool IsEmpty => Exclusions.Count == 0 && Mappings.Count == 0;

    private ResourceRules(IReadOnlyList<string> exclusions, IReadOnlyList<ResourceMapping> mappings)
    {
        Exclusions = exclusions;
        Mappings = mappings;
    }

    /// <summary>
    /// Reads the rules of every enabled module from the checkout at <paramref name="repoRoot"/>.
    /// A required module must have a rules file; an optional one may leave it out.
    /// </summary>
    public static ResourceRules Load(string repoRoot)
    {
        var entries = new List<Entry>();

        foreach (var module in ContentModules.Enabled)
        {
            var path = Path.Combine(repoRoot, module.RulesFile);
            if (!File.Exists(path))
            {
                if (module.Optional)
                    continue;

                throw new FileNotFoundException($"Resource rules file {path} not found.");
            }

            entries.AddRange(Parse(File.ReadAllText(path), module.RulesFile));
        }

        CheckEngineResources(repoRoot, entries);
        return Create(entries);
    }

    /// <summary>
    /// The client ships engine resources with the engine, outside content packaging, so rules can't remove or
    /// replace them there. Dev runs would apply them anyway (the engine root is filtered too), so they are errors.
    /// </summary>
    private static void CheckEngineResources(string repoRoot, List<Entry> entries)
    {
        var engineRoot = Path.Combine(repoRoot, "RobustToolbox", "Resources");

        foreach (var entry in entries)
        {
            foreach (var path in entry.From == null ? [entry.Path] : new[] { entry.From, entry.Path })
            {
                var disk = Path.Combine(engineRoot, path[1..]);
                if (File.Exists(disk) || Directory.Exists(disk))
                {
                    throw new InvalidDataException(
                        $"{entry.Where}: '{path}' has engine resources (RobustToolbox/Resources); the client ships them with the engine, so resource rules can't remove or map them.");
                }
            }
        }
    }

    /// <summary>Parses rules files (YAML text and a name for errors) as if they were the modules' files.</summary>
    public static ResourceRules FromText(params (string Yaml, string Source)[] files)
    {
        return Create(files.SelectMany(file => Parse(file.Yaml, file.Source)).ToList());
    }

    /// <summary>
    /// The paths a file of one of the roots is served at: none (excluded, moved away or replaced), its own path,
    /// a mapped path, or both (copied). Accepts rooted or relative paths; returns rooted ones.
    /// <paramref name="exists"/> tells whether a rooted path is a file in any root, before rules; merges need it.
    /// </summary>
    public List<string> Targets(string path, Func<string, bool> exists)
    {
        path = Rooted(path);
        var result = new List<string>(1);

        foreach (var map in Mappings)
        {
            if (IsUnder(path, map.From))
            {
                if (map.Kind == ResourceMapKind.Copy)
                    result.Add(path);

                result.Add(map.To + path[map.From.Length..]);
                return result;
            }

            if (IsUnder(path, map.To))
            {
                // A merge keeps the target's own file unless the source has the same one.
                if (map.Kind == ResourceMapKind.Merge && !exists(map.From + path[map.To.Length..]))
                    result.Add(path);

                return result;
            }
        }

        if (!Exclusions.Any(prefix => IsUnder(path, prefix)))
            result.Add(path);

        return result;
    }

    /// <summary>
    /// Inverse of <see cref="Targets"/>: the path in the roots whose file is served at <paramref name="path"/>,
    /// or null if nothing is. Accepts rooted or relative paths; returns a rooted one.
    /// </summary>
    public string? Source(string path, Func<string, bool> exists)
    {
        path = Rooted(path);

        foreach (var map in Mappings)
        {
            if (IsUnder(path, map.To))
            {
                var source = map.From + path[map.To.Length..];
                return map.Kind == ResourceMapKind.Merge && !exists(source) ? path : source;
            }

            if (IsUnder(path, map.From))
                return map.Kind == ResourceMapKind.Copy ? path : null;
        }

        return Exclusions.Any(prefix => IsUnder(path, prefix)) ? null : path;
    }

    /// <summary>Whether <paramref name="path"/> is <paramref name="prefix"/> or inside it.</summary>
    public static bool IsUnder(string path, string prefix)
    {
        return path.StartsWith(prefix, StringComparison.Ordinal) &&
               (path.Length == prefix.Length || path[prefix.Length] == '/');
    }

    private static string Rooted(string path)
    {
        return path.StartsWith('/') ? path : "/" + path;
    }

    private sealed record Entry(string Path, string? From, ResourceMapKind Kind, string Where);

    private static ResourceRules Create(List<Entry> entries)
    {
        // A path inside another rule's path would make the result depend on which rule is applied first.
        var paths = entries
            .SelectMany(e => e.From == null
                ? [(e.Path, e.Where)]
                : new[] { (e.From, e.Where), (e.Path, e.Where) })
            .ToList();

        for (var i = 0; i < paths.Count; i++)
        {
            for (var j = i + 1; j < paths.Count; j++)
            {
                var (a, aWhere) = paths[i];
                var (b, bWhere) = paths[j];
                if (IsUnder(a, b) || IsUnder(b, a))
                {
                    throw new InvalidDataException(
                        $"{bWhere}: '{b}' overlaps '{a}' ({aWhere}); rule paths must not be equal to or inside each other.");
                }
            }
        }

        return new ResourceRules(
            entries.Where(e => e.From == null).Select(e => e.Path).ToList(),
            entries.Where(e => e.From != null).Select(e => new ResourceMapping(e.From!, e.Path, e.Kind)).ToList());
    }

    /// <summary>
    /// Parses one rules file: a YAML sequence whose items are a path to exclude or a one-entry mapping
    /// <c>/To: /From</c>, <c>/To: !Move /From</c> or <c>/To: !Merge /From</c>. A file with only comments is empty.
    /// </summary>
    private static List<Entry> Parse(string yaml, string source)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(yaml));

        var result = new List<Entry>();
        if (stream.Documents.Count == 0)
            return result;

        if (stream.Documents[0].RootNode is not YamlSequenceNode sequence)
            throw new InvalidDataException($"{source}: expected a list of resource rules.");

        foreach (var node in sequence)
        {
            var where = $"{source}: line {node.Start.Line}";

            switch (node)
            {
                case YamlScalarNode { Value: { } value } when node.Tag.IsEmpty:
                    result.Add(new Entry(Normalize(value, where), null, default, where));
                    break;

                case YamlMappingNode { Children.Count: 1 } mapping
                    when mapping.Children.First() is (YamlScalarNode { Value: { } to } key, YamlScalarNode { Value: { } from } value)
                         && key.Tag.IsEmpty && KindOf(value) is { } kind:
                    result.Add(new Entry(Normalize(to, where), Normalize(from, where), kind, where));
                    break;

                default:
                    throw new InvalidDataException(
                        $"{where}: expected a resource path (`- /Textures/Foo`) or a mapping " +
                        $"(`- /Textures/Foo: /Textures/_Maid/Foo`, with an optional {MoveTag} or {MergeTag} before the source).");
            }
        }

        return result;
    }

    private static ResourceMapKind? KindOf(YamlNode value)
    {
        if (value.Tag.IsEmpty)
            return ResourceMapKind.Copy;

        return value.Tag.Value switch
        {
            MoveTag => ResourceMapKind.Move,
            MergeTag => ResourceMapKind.Merge,
            _ => null,
        };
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
}
