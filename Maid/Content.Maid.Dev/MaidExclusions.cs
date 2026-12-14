using System;
using System.Collections.Generic;
using System.IO;
using YamlDotNet.RepresentationModel;

namespace Content.Maid.Dev;

public sealed class MaidExclusions
{
    public static readonly string[] ListFiles = ["Maid/exclusion.yaml"];

    /// Normalized prefixes: rooted, no trailing slash.
    public IReadOnlyList<string> Prefixes { get; }

    public bool IsEmpty => Prefixes.Count == 0;

    public MaidExclusions(IReadOnlyList<string> prefixes)
    {
        Prefixes = prefixes;
    }

    /// <summary>Reads every list that exists under <paramref name="repoRoot"/>.</summary>
    public static MaidExclusions Load(string repoRoot)
    {
        var prefixes = new List<string>();

        foreach (var file in ListFiles)
        {
            var path = Path.Combine(repoRoot, file);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Exclusion file {path} is defined, but not found");
            prefixes.AddRange(Parse(File.ReadAllText(path), file));
        }

        return new MaidExclusions(prefixes);
    }

    /// <summary>Parses one list: a YAML sequence of paths. A file with only comments is an empty list.</summary>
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

    /// <summary>Whether a resource path is excluded. Accepts rooted (<c>/Textures/x.png</c>) or relative (<c>Textures/x.png</c>) paths.</summary>
    public bool IsExcluded(string path)
    {
        if (Prefixes.Count == 0)
            return false;

        if (!path.StartsWith('/'))
            path = "/" + path;

        foreach (var prefix in Prefixes)
        {
            if (path.StartsWith(prefix, StringComparison.Ordinal) &&
                (path.Length == prefix.Length || path[prefix.Length] == '/'))
            {
                return true;
            }
        }

        return false;
    }
}
