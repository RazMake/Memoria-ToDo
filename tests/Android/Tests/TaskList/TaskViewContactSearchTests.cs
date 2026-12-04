using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>Search words that start with "@" and name a contact. Which words name one, and which tasks mention one, are Contacts' tests.</summary>
[Unit]
public sealed class TaskViewModel_searching_for_contacts
{
    private readonly TaskViewTestServices _services = new();

    public TaskViewModel_searching_for_contacts() => _services.UseContacts(TaskViewTestServices.Ana(), TaskViewTestServices.Bob());

    private TaskViewModel StartedModel()
    {
        var model = _services.Model();
        model.Start(action => action(), false);
        return model;
    }

    private static string[] Ids(TaskViewModel model) => [.. model.OpenTasks.Select(task => task.Id)];

    [Fact]
    public void keeps_only_the_tasks_that_mention_the_contact_a_word_names()
    {
        var inTitle = _services.Add($"Call {TaskViewTestServices.OldAna}");
        var inDescription = _services.Add("Plan", $"Ask {TaskViewTestServices.OldAna}");
        _services.Add($"Call {TaskViewTestServices.OldBob}");
        _services.Add("Call @anap");
        _services.Add("Call Ana Pop");
        using var model = StartedModel();

        model.SetSearch("@anap");

        Assert.Equal(new[] { inTitle.Id, inDescription.Id }.Order(), Ids(model).Order());
    }

    [Fact]
    public void keeps_only_the_tasks_that_mention_every_contact_the_words_name()
    {
        var both = _services.Add($"Meet {TaskViewTestServices.OldAna}", $"and {TaskViewTestServices.OldBob}");
        _services.Add($"Meet {TaskViewTestServices.OldAna}");
        _services.Add($"Meet {TaskViewTestServices.OldBob}");
        using var model = StartedModel();

        model.SetSearch("@anap @bobby");

        Assert.Equal([both.Id], Ids(model));
    }

    [Fact]
    public void combines_the_contact_words_with_the_other_words()
    {
        var found = _services.Add($"Budget {TaskViewTestServices.OldAna}", "", "work");
        _services.Add($"Lunch {TaskViewTestServices.OldAna}", "", "work");
        _services.Add($"Budget {TaskViewTestServices.OldAna}", "", "home");
        _services.Add("Budget with nobody", "", "work");
        using var model = StartedModel();

        model.SetSearch("budget @anap work");

        Assert.Equal([found.Id], Ids(model));
    }

    [Fact]
    public void matches_a_word_whose_rest_finds_no_contact_as_a_plain_word()
    {
        var typed = _services.Add("Email @nobody");
        _services.Add($"Call {TaskViewTestServices.OldAna}");
        using var model = StartedModel();

        model.SetSearch("@nobody");

        Assert.Equal([typed.Id], Ids(model));
    }

    [Fact]
    public void matches_again_when_the_contacts_change()
    {
        var task = _services.Add("Call [New Bie](contact:newbie \"{fullName}\")");
        _services.Add($"Call {TaskViewTestServices.OldBob}");
        using var model = StartedModel();
        model.SetSearch("@newbie");
        Assert.Empty(model.OpenTasks);

        _services.ChangeContacts(TaskViewTestServices.Ana(), TaskViewTestServices.Bob(), ContactFiles.Person("newbie", "New Bie"));

        Assert.Equal([task.Id], Ids(model));
    }

    [Fact]
    public void matches_a_word_as_a_plain_word_again_when_its_contact_goes_away()
    {
        var typed = _services.Add("Email @anap");
        _services.Add($"Call {TaskViewTestServices.OldAna}");
        using var model = StartedModel();
        model.SetSearch("@anap");
        Assert.DoesNotContain(model.OpenTasks, task => task.Id == typed.Id);

        _services.ChangeContacts(TaskViewTestServices.Bob());

        Assert.Equal([typed.Id], Ids(model));
    }
}
