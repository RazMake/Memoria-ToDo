using Memoria.ToDo.Architecture;
using Xunit;

namespace Memoria.ToDo.Testing.Architecture;

/// <summary>
/// The architecture rules for the Android app's adapters for Sync, checked against made-up projects instead of the
/// repository, so they hold before and after the real project exists. The real repository is checked by
/// <see cref="ModuleMapChecks"/>, which uses the same rules.
/// </summary>
[Unit]
public sealed class ProjectRulesTests
{
    private const string Adapters = "Memoria.ToDo.Android.SyncAdapters";

    private static readonly ModuleMap Map = new(
    [
        new MapModule("Shared", "Tasks", []),
        new MapModule("Shared", "Sync", ["Tasks"]),
        new MapModule("Android", "Configure", ["Sync"]),
        new MapModule("Android", "Shell", ["Configure", "Sync"]),
        new MapModule("Desktop", "Shell", ["Sync"]),
    ]);

    /// <summary>A project named like the repository's, whose part and folder come from its name.</summary>
    private static SourceProject Project(string name, params string[] references)
    {
        var words = name.Split('.');
        return new SourceProject(name, words[2], words[^1], references, []);
    }

    private static IReadOnlyList<SourceProject> ProjectsWith(params SourceProject[] changed)
    {
        var all = new Dictionary<string, SourceProject>();
        foreach (var project in new[]
        {
            Project("Memoria.ToDo.Shared.Platform"),
            Project("Memoria.ToDo.Shared.Tasks", "Memoria.ToDo.Shared.Platform"),
            Project("Memoria.ToDo.Shared.Sync", "Memoria.ToDo.Shared.Platform", "Memoria.ToDo.Shared.Tasks"),
            Project("Memoria.ToDo.Android.Platform", "Memoria.ToDo.Shared.Platform"),
            Project("Memoria.ToDo.Android.Configure", "Memoria.ToDo.Android.Platform", "Memoria.ToDo.Shared.Sync"),
            Project("Memoria.ToDo.Android.Shell", "Memoria.ToDo.Android.Configure", "Memoria.ToDo.Shared.Sync"),
            Project(Adapters, "Memoria.ToDo.Shared.Sync", "Memoria.ToDo.Android.Platform", "Memoria.ToDo.Shared.Platform"),
            Project("Memoria.ToDo.Android.App", "Memoria.ToDo.Android.Shell", Adapters),
            Project("Memoria.ToDo.Desktop.Platform", "Memoria.ToDo.Shared.Platform"),
            Project("Memoria.ToDo.Desktop.Shell", "Memoria.ToDo.Desktop.Platform", "Memoria.ToDo.Shared.Sync"),
            Project("Memoria.ToDo.Desktop.App", "Memoria.ToDo.Desktop.Shell"),
        })
        {
            all[project.Name] = project;
        }

        foreach (var project in changed)
        {
            all[project.Name] = project;
        }

        return [.. all.Values];
    }

    [Fact]
    public void a_repository_with_the_adapters_beside_the_composition_root_has_no_violations()
    {
        Assert.Empty(ProjectRules.Violations(ProjectsWith(), Map));
    }

    [Fact]
    public void recognises_the_adapters_by_their_name_without_a_module_map_row()
    {
        Assert.DoesNotContain(Map.Modules, module => module.ProjectName == Adapters);

        Assert.True(ProjectRules.IsKnown(Project(Adapters), Map));
    }

    [Theory]
    [InlineData("Memoria.ToDo.Desktop.SyncAdapters")]
    [InlineData("Memoria.ToDo.Shared.SyncAdapters")]
    [InlineData("Memoria.ToDo.Android.SyncAdapter")]
    public void does_not_recognise_a_project_that_only_looks_like_the_adapters(string name)
    {
        Assert.False(ProjectRules.IsKnown(Project(name), Map));
    }

    [Fact]
    public void still_recognises_platforms_composition_roots_and_map_modules()
    {
        Assert.True(ProjectRules.IsKnown(Project("Memoria.ToDo.Android.Platform"), Map));
        Assert.True(ProjectRules.IsKnown(Project("Memoria.ToDo.Desktop.App"), Map));
        Assert.True(ProjectRules.IsKnown(Project("Memoria.ToDo.Android.Shell"), Map));
        Assert.False(ProjectRules.IsKnown(Project("Memoria.ToDo.Android.Unlisted"), Map));
    }

    [Fact]
    public void lets_the_adapters_reference_only_sync_and_the_platforms()
    {
        var adapters = Project(Adapters, "Memoria.ToDo.Shared.Sync", "Memoria.ToDo.Android.Platform", "Memoria.ToDo.Shared.Platform");

        Assert.Empty(ProjectRules.Violations(ProjectsWith(adapters), Map));
    }

    [Theory]
    [InlineData("Memoria.ToDo.Shared.Tasks")]
    [InlineData("Memoria.ToDo.Android.Configure")]
    [InlineData("Memoria.ToDo.Android.Shell")]
    [InlineData("Memoria.ToDo.Android.App")]
    [InlineData("Memoria.ToDo.Desktop.Platform")]
    public void reports_an_adapters_reference_to_anything_else(string other)
    {
        var adapters = Project(Adapters, "Memoria.ToDo.Shared.Sync", other);

        var violations = ProjectRules.Violations(ProjectsWith(adapters), Map);

        Assert.Contains($"{Adapters} references {other}", violations);
    }

    [Fact]
    public void lets_the_android_composition_root_reference_the_adapters()
    {
        var app = Project("Memoria.ToDo.Android.App", "Memoria.ToDo.Android.Shell", Adapters, "Memoria.ToDo.Android.Platform");

        Assert.Empty(ProjectRules.Violations(ProjectsWith(app), Map));
    }

    [Theory]
    [InlineData("Memoria.ToDo.Android.Shell")]
    [InlineData("Memoria.ToDo.Android.Configure")]
    [InlineData("Memoria.ToDo.Shared.Sync")]
    [InlineData("Memoria.ToDo.Android.Platform")]
    [InlineData("Memoria.ToDo.Shared.Platform")]
    [InlineData("Memoria.ToDo.Desktop.App")]
    [InlineData("Memoria.ToDo.Desktop.Shell")]
    public void reports_any_other_project_that_references_the_adapters(string user)
    {
        var references = ProjectsWith().Single(project => project.Name == user).ProjectReferences;
        var referencing = Project(user, [.. references, Adapters]);

        var violations = ProjectRules.Violations(ProjectsWith(referencing), Map);

        Assert.Contains($"{user} references {Adapters}", violations);
    }

    private const string Bridge = "Memoria.ToDo.Desktop.McpBridge";

    [Fact]
    public void recognises_the_desktop_mcp_bridge_by_its_name_without_a_module_map_row()
    {
        Assert.DoesNotContain(Map.Modules, module => module.ProjectName == Bridge);

        Assert.True(ProjectRules.IsKnown(Project(Bridge), Map));
    }

    [Theory]
    [InlineData("Memoria.ToDo.Android.McpBridge")]
    [InlineData("Memoria.ToDo.Shared.McpBridge")]
    [InlineData("Memoria.ToDo.Desktop.McpBridges")]
    public void does_not_recognise_a_project_that_only_looks_like_the_desktop_mcp_bridge(string name)
    {
        Assert.False(ProjectRules.IsKnown(Project(name), Map));
    }

    [Fact]
    public void a_repository_with_the_desktop_mcp_bridge_referenced_by_the_desktop_composition_root_has_no_violations()
    {
        var app = Project("Memoria.ToDo.Desktop.App", "Memoria.ToDo.Desktop.Shell", Bridge);

        Assert.Empty(ProjectRules.Violations(ProjectsWith(Project(Bridge), app), Map));
    }

    [Theory]
    [InlineData("Memoria.ToDo.Shared.Platform")]
    [InlineData("Memoria.ToDo.Desktop.Platform")]
    [InlineData("Memoria.ToDo.Desktop.Shell")]
    [InlineData("Memoria.ToDo.Desktop.App")]
    [InlineData("Memoria.ToDo.Android.Platform")]
    public void reports_a_desktop_mcp_bridge_reference_to_any_project(string other)
    {
        var bridge = Project(Bridge, other);

        var violations = ProjectRules.Violations(ProjectsWith(bridge), Map);

        Assert.Contains($"{Bridge} references {other}", violations);
    }

    [Theory]
    [InlineData("Memoria.ToDo.Desktop.Shell")]
    [InlineData("Memoria.ToDo.Desktop.Platform")]
    [InlineData("Memoria.ToDo.Shared.Platform")]
    [InlineData("Memoria.ToDo.Shared.Sync")]
    [InlineData("Memoria.ToDo.Android.App")]
    [InlineData("Memoria.ToDo.Android.Shell")]
    [InlineData("Memoria.ToDo.Android.SyncAdapters")]
    public void reports_any_other_project_that_references_the_desktop_mcp_bridge(string user)
    {
        var references = ProjectsWith().Single(project => project.Name == user).ProjectReferences;
        var referencing = Project(user, [.. references, Bridge]);

        var violations = ProjectRules.Violations(ProjectsWith(Project(Bridge), referencing), Map);

        Assert.Contains($"{user} references {Bridge}", violations);
    }

    [Fact]
    public void reports_nothing_else_when_a_module_references_the_adapters()
    {
        var shell = Project("Memoria.ToDo.Android.Shell", "Memoria.ToDo.Android.Configure", "Memoria.ToDo.Shared.Sync", Adapters);

        var violations = ProjectRules.Violations(ProjectsWith(shell), Map);

        Assert.Equal([$"Memoria.ToDo.Android.Shell references {Adapters}"], violations);
    }
}
