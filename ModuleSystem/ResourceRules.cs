using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.RepresentationModel;

namespace Content.ModuleSystem;

/// <summary>
/// Serves the files at <see cref="From"/> at <see cref="To"/> instead. Nothing is served at <see cref="From"/> any more,
/// and whatever any root had at <see cref="To"/> is dropped. Either may be a file or a folder.
/// </summary>
internal sealed record ResourceMove(string From, string To);

/// <summary>
/// Resource rules of all present modules (each module's <see cref="ContentModule.RulesFile"/>).
/// Paths are normalized: rooted, '/' separators, no trailing slash.
/// No rule path is equal to or inside another one, so the order of rules never matters.
/// </summary>
internal sealed class ResourceRules
{
    public const string MoveTag = "!Move";

    /// Excluded files or folders.
    public IReadOnlyList<string> Exclusions { get; }

    public IReadOnlyList<ResourceMove> Moves { get; }

    public bool IsEmpty => Exclusions.Count == 0 && Moves.Count == 0;

    private ResourceRules(IReadOnlyList<string> exclusions, IReadOnlyList<ResourceMove> moves)
    {
        Exclusions = exclusions;
        Moves = moves;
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

        return Create(entries);
    }

    /// <summary>Parses rules files (YAML text and a name for errors) as if they were the modules' files.</summary>
    public static ResourceRules FromText(params (string Yaml, string Source)[] files)
    {
        return Create(files.SelectMany(file => Parse(file.Yaml, file.Source)).ToList());
    }

    /// <summary>
    /// Where a resource of one of the roots is served: its own path, a new path if it is moved,
    /// or null if it is excluded, moved away or replaced. Accepts rooted or relative paths; returns a rooted one.
    /// </summary>
    public string? Map(string path)
    {
        path = Rooted(path);

        foreach (var move in Moves)
        {
            if (IsUnder(path, move.From))
                return move.To + path[move.From.Length..];
        }

        return Hides(path) ? null : path;
    }

    /// <summary>
    /// Inverse of <see cref="Map"/>: the path in the roots that is served at <paramref name="path"/>, or null if nothing is.
    /// Accepts rooted or relative paths; returns a rooted one.
    /// </summary>
    public string? Source(string path)
    {
        path = Rooted(path);

        foreach (var move in Moves)
        {
            if (IsUnder(path, move.To))
                return move.From + path[move.To.Length..];
        }

        return Hides(path) ? null : path;
    }

    /// <summary>Whether <paramref name="path"/> is <paramref name="prefix"/> or inside it.</summary>
    public static bool IsUnder(string path, string prefix)
    {
        return path.StartsWith(prefix, StringComparison.Ordinal) &&
               (path.Length == prefix.Length || path[prefix.Length] == '/');
    }

    // Excluded, a move source or a move target. Not used for paths under a move source.
    private bool Hides(string path)
    {
        return Exclusions.Any(prefix => IsUnder(path, prefix)) ||
               Moves.Any(move => IsUnder(path, move.From) || IsUnder(path, move.To));
    }

    private static string Rooted(string path)
    {
        return path.StartsWith('/') ? path : "/" + path;
    }

    private sealed record Entry(string Path, string? MoveFrom, string Where);

    private static ResourceRules Create(List<Entry> entries)
    {
        // A path inside another rule's path would make the result depend on which rule is applied first.
        var paths = entries
            .SelectMany(e => e.MoveFrom == null
                ? [(e.Path, e.Where)]
                : new[] { (e.MoveFrom, e.Where), (e.Path, e.Where) })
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
            entries.Where(e => e.MoveFrom == null).Select(e => e.Path).ToList(),
            entries.Where(e => e.MoveFrom != null).Select(e => new ResourceMove(e.MoveFrom!, e.Path)).ToList());
    }

    /// <summary>
    /// Parses one rules file: a YAML sequence whose items are a path to exclude or a one-entry mapping
    /// <c>/To: !Move /From</c>. A file with only comments is empty.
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
                    result.Add(new Entry(Normalize(value, where), null, where));
                    break;

                case YamlMappingNode { Children.Count: 1 } mapping
                    when mapping.Children.First() is (YamlScalarNode { Value: { } to } key, YamlScalarNode { Value: { } from } value)
                         && key.Tag.IsEmpty && !value.Tag.IsEmpty && value.Tag.Value == MoveTag:
                    result.Add(new Entry(Normalize(to, where), Normalize(from, where), where));
                    break;

                default:
                    throw new InvalidDataException(
                        $"{where}: expected a resource path (`- /Textures/Foo`) or a move (`- /Textures/Foo: {MoveTag} /Textures/_Maid/Foo`).");
            }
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
}
