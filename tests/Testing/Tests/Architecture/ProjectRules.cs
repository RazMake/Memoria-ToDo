namespace Memoria.ToDo.Architecture;

/// <summary>
/// The architecture rules for source projects: which projects the rules know, and what each may reference. They come from
/// the naming rules, the module map, and docs/architecture/modules.md, "The Android app's adapters for Sync have their own project".
/// </summary>
internal static class ProjectRules
{
    /// <summary>The Android app's Sync adapters. They have a project of their own and no row in the module map.</summary>
    public const string SyncAdapters = "Memoria.ToDo.Android.SyncAdapters";

    /// <summary>The desktop app's MCP bridge. It has a project of its own, no row in the module map, and references no project.</summary>
    public const string McpBridge = "Memoria.ToDo.Desktop.McpBridge";

    public static string PlatformOf(string part) => $"Memoria.ToDo.{part}.Platform";
    public static string AppOf(string part) => $"Memoria.ToDo.{part}.App";

    private static bool IsApp(SourceProject p) => p.Name == AppOf(p.Part);
    private static bool IsPlatform(SourceProject p) => p.Name == PlatformOf(p.Part);

    /// <summary>Whether the rules know the project: a platform, a composition root, the Sync adapters, or a module in the map.</summary>
    public static bool IsKnown(SourceProject project, ModuleMap map) =>
        IsApp(project) || IsPlatform(project) ||         project.Name == SyncAdapters || project.Name == McpBridge
        || map.Modules.Any(module => module.ProjectName == project.Name);

    /// <summary>Every reference between <paramref name="projects"/> the rules forbid, as "X references Y". Projects the rules don't know are skipped.</summary>
    public static IReadOnlyList<string> Violations(IReadOnlyList<SourceProject> projects, ModuleMap map)
    {
        var violations = new List<string>();
        foreach (var project in projects)
        {
            var allowed = AllowedReferences(project, projects, map);
            if (allowed is null)
            {
                continue;
            }

            violations.AddRange(project.ProjectReferences
                .Where(reference => !allowed.Contains(reference))
                .Select(reference => $"{project.Name} references {reference}"));
        }

        return violations;
    }

    /// <summary>What a project may reference. Null when the project isn't one the rules know.</summary>
    private static HashSet<string>? AllowedReferences(SourceProject project, IReadOnlyList<SourceProject> projects, ModuleMap map)
    {
        if (IsApp(project))
        {
            return projects.Where(p => p.Part == project.Part || p.Part == "Shared").Select(p => p.Name).ToHashSet();
        }

        if (IsPlatform(project))
        {
            return project.Part == "Shared" ? [] : [PlatformOf("Shared")];
        }

        if (project.Name == SyncAdapters)
        {
            return [map.Resolve("Android", "Sync").ProjectName, PlatformOf("Android"), PlatformOf("Shared")];
        }

        if (project.Name == McpBridge)
        {
            return [];
        }

        var module = map.Modules.FirstOrDefault(m => m.ProjectName == project.Name);
        if (module is null)
        {
            return null;
        }

        var allowed = module.MayUse.Select(use => map.Resolve(module.Part, use).ProjectName).ToHashSet();
        if (module.Part != "Api")
        {
            // The Api part has no platform: its modules use only what the map lists.
            allowed.Add(PlatformOf(module.Part));
            allowed.Add(PlatformOf("Shared"));
        }

        return allowed;
    }
}
