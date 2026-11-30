using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>The first open tasks in rank order, read from Tasks' only read, <see cref="ITasks.Search(string)"/>, when asked.</summary>
internal sealed class OpenTopTasks : ITopTasks
{
    private readonly ITasks _tasks;
    private readonly IContacts _contacts;
    private readonly ILogger _logger;

    public OpenTopTasks(ITasks tasks, IContacts contacts, ILogger logger)
    {
        _tasks = tasks;
        _contacts = contacts;
        _logger = logger;
        tasks.Changed += (_, _) => Raise("tasks");
        contacts.Changed += (_, _) => Raise("contacts");
    }

    public event EventHandler? Changed;

    public IReadOnlyList<TopTask> First(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        var top = _tasks.Search("")
            .Where(task => task.Resolved is null)
            .Take(count)
            .Select(task => new TopTask(
                task.Id, StyledSpans.PlainText(LiveMentions.Of(_contacts, task.Title, title: true), MarkdownField.Title)))
            .ToArray();
        _logger.Debug("Top tasks gave {Count} of the {Asked} open tasks asked for", top.Length, count);
        return top;
    }

    private void Raise(string source)
    {
        _logger.Debug("Top tasks changed after the {Source} changed", source);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
