using Memoria.ToDo.Android.Platform;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>Task View, shown by asking the opener for its activity.</summary>
internal sealed class OpeningTaskViewScreen(IScreenOpener screens, TaskViewModel model) : ITaskViewScreen
{
    public bool ResolveSwipesLeft { get => model.ResolveSwipesLeft; set => model.ResolveSwipesLeft = value; }
    public void Show() => screens.Open(TaskViewActivityName.Value);

    public void Show(string taskId)
    {
        if (string.IsNullOrEmpty(taskId))
        {
            throw new ArgumentException("The task ID is null or empty.", nameof(taskId));
        }

        model.Reveal(taskId);
        Show();
    }

    public void ShowBanner(TaskViewBanner? banner) => model.ShowBanner(banner);
}
