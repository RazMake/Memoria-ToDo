using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>What the model hands the views for a mention: Contacts' current text, or the stored text when Contacts has none.</summary>
[Unit]
public sealed class TaskViewModel_showing_mentions
{
    private readonly TaskViewTestServices _services = new();

    private TaskViewModel StartedModel()
    {
        var model = _services.Model();
        model.Start(action => action(), false);
        return model;
    }

    [Fact]
    public void shows_a_titles_mention_with_the_contacts_current_text()
    {
        _services.UseContacts(TaskViewTestServices.Ana());
        var task = _services.Add($"Call {TaskViewTestServices.OldAna} today");
        using var model = StartedModel();

        Assert.Equal("Call [Ana Pop](contact:ana \"{fullName}\") today", model.TitleOf(task));
    }

    [Fact]
    public void shows_a_titles_stored_text_when_the_contact_is_gone()
    {
        _services.UseContacts(TaskViewTestServices.Bob());
        var task = _services.Add($"Call {TaskViewTestServices.OldAna} today");
        using var model = StartedModel();

        Assert.Equal($"Call {TaskViewTestServices.OldAna} today", model.TitleOf(task));
    }

    [Fact]
    public void shows_a_title_without_mentions_as_it_is()
    {
        _services.UseContacts(TaskViewTestServices.Ana());
        var task = _services.Add("Call **now**");
        using var model = StartedModel();

        Assert.Equal("Call **now**", model.TitleOf(task));
    }

    [Fact]
    public void shows_a_descriptions_mention_with_the_contacts_current_text()
    {
        _services.UseContacts(TaskViewTestServices.Ana());
        var task = _services.Add("Plan", $"Ask {TaskViewTestServices.OldAna} first");
        using var model = StartedModel();

        model.Expand(task.Id);

        var page = Assert.Single(Assert.Single(_services.Views).Pages);
        Assert.Contains("Ana Pop", page);
        Assert.DoesNotContain("Old Name", page);
    }

    [Fact]
    public void shows_a_descriptions_stored_text_when_the_contact_is_gone()
    {
        var task = _services.Add("Plan", $"Ask {TaskViewTestServices.OldAna} first");
        using var model = StartedModel();

        model.Expand(task.Id);

        Assert.Contains("Old Name", Assert.Single(Assert.Single(_services.Views).Pages));
    }

    [Fact]
    public void shows_a_titles_mention_again_when_the_contacts_change()
    {
        _services.UseContacts(TaskViewTestServices.Ana());
        var task = _services.Add($"Call {TaskViewTestServices.OldAna} today");
        using var model = StartedModel();
        var changes = 0;
        model.Changed += (_, _) => changes++;

        _services.ChangeContacts(TaskViewTestServices.Ana("Ana Maria Pop"));

        Assert.True(changes > 0);
        Assert.Equal("Call [Ana Maria Pop](contact:ana \"{fullName}\") today", model.TitleOf(task));
    }

    [Fact]
    public void shows_a_descriptions_mention_again_when_the_contacts_change()
    {
        _services.UseContacts(TaskViewTestServices.Ana());
        var task = _services.Add("Plan", $"Ask {TaskViewTestServices.OldAna} first");
        using var model = StartedModel();
        model.Expand(task.Id);

        _services.ChangeContacts(TaskViewTestServices.Ana("Ana Maria Pop"));

        var pages = Assert.Single(_services.Views).Pages;
        Assert.Contains("Ana Maria Pop", pages[^1]);
    }

    [Fact]
    public void shows_the_stored_text_again_when_the_contact_is_removed()
    {
        _services.UseContacts(TaskViewTestServices.Ana());
        var task = _services.Add($"Call {TaskViewTestServices.OldAna} today");
        using var model = StartedModel();

        _services.ChangeContacts(TaskViewTestServices.Bob());

        Assert.Equal($"Call {TaskViewTestServices.OldAna} today", model.TitleOf(task));
    }
}
