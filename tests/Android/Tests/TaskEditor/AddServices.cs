namespace Memoria.ToDo.Android.TaskEditor.Tests;

/// <summary>
/// What an Add test builds on: a real Tasks module over fake files, with the fake tag colors and the log the code under test writes to.
/// Shared test setup, not a fake of a port.
/// </summary>
internal sealed class AddServices : TasksOverFakeFiles
{
    public AddServices() : base("android-add-tests") => Time.UseLocalTimeZone(TimeZoneInfo.Utc);

    public FakeTagColors TagColors { get; } = new();

    /// <summary>The entries the code under test logged.</summary>
    public InMemoryLogSink Log { get; } = new();

    /// <summary>Makes tags t1 … t6 used 6, 5, 4, 3, 2, and 1 times, so t1 … t5 are the five most used. Needs <see cref="TasksOverFakeFiles.UseRepository"/> first.</summary>
    public void UseSixTags()
    {
        for (var i = 1; i <= 6; i++)
        {
            UseTag($"t{i}", 7 - i);
        }
    }
}
