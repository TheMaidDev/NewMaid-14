using System.Collections.Generic;
using System.Linq;

namespace Content.ModuleSystem;

/// A content module: a folder with its own projects, resource root and resource rules.
/// <remarks>
/// Should be sandboxed!
/// </remarks>
internal sealed class ContentModule(
    string directory,
    string assemblyPrefix,
    bool optional,
    bool enabled,
    bool common,
    bool shared,
    bool client,
    bool server)
{
    /// Folder name, relative to the repository root.
    public string Directory { get; } = directory;

    /// Assembly name prefix of its projects, e.g. <c>Content.Maid.</c>
    public string AssemblyPrefix { get; } = assemblyPrefix;

    /// Optional modules (git submodules) may be absent; everything must work without them.
    public bool Optional { get; } = optional;

    /// Present and not disabled when this assembly was built; only enabled modules are built, mounted and packaged.
    public bool Enabled { get; } = enabled;

    /// Resource root, relative to the repository root.
    public string ResourcesDirectory => Directory + "/Resources";

    /// Subfolder holding this module's files inside each resource category, e.g. <c>/Textures/_Maid/</c>.
    public string ResourceFolder => "_" + Directory;

    /// Resource rules (exclusions), relative to the repository root.
    public string RulesFile => Directory + "/resources.yaml";

    /// Whether the module has a project for this side.
    public bool HasSide(string side) => side switch
    {
        "Common" => common,
        "Shared" => shared,
        "Client" => client,
        "Server" => server,
        _ => false,
    };

    /// Assembly names of the given sides, without the sides this module doesn't have.
    public IEnumerable<string> Assemblies(params string[] sides) => sides.Where(HasSide).Select(Assembly);

    /// <param name="side">
    /// <c>Common</c>, <c>Shared</c>, <c>Client</c> or <c>Server</c>.
    /// </param>
    public string Assembly(string side) => AssemblyPrefix + side;

    /// Project file of one side, relative to the repository root.
    public string ProjectPath(string side) => $"{Directory}/{Assembly(side)}/{Assembly(side)}.csproj";
}

/// Every content module, in load order: later modules build on earlier ones.
/// The modules themselves (fields and <c>All</c>) are generated from ModuleSystem/Modules.props.
internal static partial class ContentModules
{
    /// Modules built into this assembly's build, in load order.
    /// A property: static fields of a partial class have no defined initialization order across files.
    public static ContentModule[] Enabled => All.Where(module => module.Enabled).ToArray();

    /// The enabled module whose projects sit on top of all others: the one to build and to read deps from.
    public static ContentModule Top => Enabled[^1];
}
