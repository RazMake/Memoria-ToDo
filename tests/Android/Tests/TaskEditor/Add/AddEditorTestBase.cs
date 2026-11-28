using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Tasks;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// What every Add editor test shares: a real Tasks over fake files, with a repository folder unless a test says otherwise,
/// and the plain class behind Add. The tests drive it as the Add activity would: text changes, taps, and the lifecycle.
/// </summary>
public abstract class AddEditorTestBase
{
    protected const string UnreadableMessage = "The kept draft couldn't be loaded, so Add opened empty.";

    private protected AddServices Services { get; } = new();

    private protected AddEditor Editor { get; private set; }

    protected AddEditorTestBase(bool useRepository = true)
    {
        if (useRepository)
        {
            Services.UseRepository();
        }

        Editor = NewEditor();
    }

    /// <summary>A new editor over the same Tasks, as the next Add screen is.</summary>
    private protected AddEditor NewEditor() =>
        new(Services.Tasks, Services.TagColors, Services.Time, Services.Log.CreateLogger());

    /// <summary>The user typed this title, leaving the cursor at its end.</summary>
    private protected void TypeTitle(string title) => Editor.Edit(EditorField.Title, AtEnd(title));

    /// <summary>The user typed this description, leaving the cursor at its end.</summary>
    private protected void TypeDescription(string description) => Editor.Edit(EditorField.Description, AtEnd(description));

    private protected static TextAndSelection AtEnd(string text) => new(text, text.Length, 0);

    /// <summary>The kept draft, which Tasks owns.</summary>
    private protected TaskDraft? KeptDraft => Services.Tasks.LoadDraft();

    /// <summary>The one task the editor added.</summary>
    private protected TaskItem AddedTask => Assert.Single(Services.Tasks.All);

    /// <summary>The tags the task will get, in the order they were checked.</summary>
    private protected IReadOnlyList<string> CheckedTags => Editor.Tags;

    private protected IReadOnlyList<string> ChipTags => [.. Editor.Chips.Select(chip => chip.Tag)];
}
