using System.Text;
using System.Text.RegularExpressions;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;
using static Memoria.ToDo.Desktop.App.Tests.ExamplesRig;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// What the bundled examples hold, read through the bundle reader and the writer: one of every kind of file the app keeps in the
/// repository, except settings.json, and web addresses only on the domains reserved for examples.
/// </summary>
[Unit]
public sealed partial class RepositoryExamplesBundleTests
{
    private static async Task<(ExamplesRig Rig, SortedDictionary<string, string> Written)> AddTheRealBundleAsync()
    {
        var rig = new ExamplesRig(ExampleBundle.Read());
        Assert.True(await rig.AddAsync(TestContext.Current.CancellationToken));
        return (rig, rig.State());
    }

    [Fact]
    public async Task The_bundle_holds_task_files_and_an_image_and_tags_json_that_Tasks_rules_recognize()
    {
        var (rig, written) = await AddTheRealBundleAsync();

        var kinds = written.Keys.Select(rig.TaskRules.Classify).ToList();

        Assert.Contains(RepositoryFileKind.Task, kinds);
        Assert.Contains(RepositoryFileKind.Image, kinds);
        Assert.Contains(RepositoryFileKind.TagColors, kinds);
    }

    [Fact]
    public async Task The_bundle_holds_the_team_group_the_own_contact_both_data_type_files_and_the_mention_templates_file()
    {
        var (_, written) = await AddTheRealBundleAsync();

        Assert.Contains(".autocomplete/contacts/team.json", written.Keys);
        Assert.Contains(".autocomplete/contacts/me.json", written.Keys);
        Assert.Contains(".autocomplete/dataTypes/pronouns.json", written.Keys);
        Assert.Contains(".autocomplete/dataTypes/careerPaths.json", written.Keys);
        Assert.Contains(".autocomplete/dataTypes/mentionTemplates.json", written.Keys);
    }

    [Fact]
    public async Task The_bundle_has_no_file_in_the_old_autocomplete_folder()
    {
        var (_, written) = await AddTheRealBundleAsync();

        Assert.DoesNotContain(written.Keys, path => path.StartsWith("autocomplete/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Every_bundled_file_is_one_the_app_recognizes_so_none_is_a_stray_file()
    {
        var (rig, written) = await AddTheRealBundleAsync();

        Assert.All(written.Keys, path =>
            Assert.True(
                rig.TaskRules.Classify(path) != RepositoryFileKind.Unmanaged || rig.ContactRules.Holds(path),
                $"{path} is in the bundle but neither Tasks nor Contacts recognizes it."));
    }

    [Fact]
    public async Task The_bundle_has_no_settings_file_because_the_first_sync_creates_it()
    {
        var (rig, written) = await AddTheRealBundleAsync();

        Assert.DoesNotContain(written.Keys, path => rig.TaskRules.Classify(path) == RepositoryFileKind.Settings);
    }

    [Fact]
    public void Every_bundle_file_has_content()
    {
        var bundle = ExampleBundle.Read();

        Assert.NotEmpty(bundle);
        Assert.All(bundle, file => Assert.NotEmpty(file.Value));
    }

    [Fact]
    public void Every_web_address_in_every_example_uses_a_domain_reserved_for_examples()
    {
        var addresses = ExampleBundle.Read()
            .SelectMany(file => WebAddress().Matches(Encoding.UTF8.GetString(file.Value)).Select(match => (file.Key, Address: match.Value.Replace("\\", ""))))
            .ToList();

        Assert.All(addresses, found =>
        {
            var host = new Uri(found.Address).Host;
            Assert.True(
                Reserved.Any(domain => host == domain || host.EndsWith("." + domain, StringComparison.Ordinal)),
                $"{found.Key} links to {found.Address}, which isn't on example.com, example.org, or example.net.");
        });
    }

    private static readonly string[] Reserved = ["example.com", "example.org", "example.net"];

    // Also finds an address whose slashes a JSON file escaped.
    [GeneratedRegex(@"https?:(?:\\?/){2}[^\s""'<>)\]]+", RegexOptions.IgnoreCase)]
    private static partial Regex WebAddress();
}
