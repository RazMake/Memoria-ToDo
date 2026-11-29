using Memoria.ToDo.Desktop.Configure;

namespace Memoria.ToDo.Desktop.Fakes;

/// <summary>
/// The shared fake of <see cref="IRepositoryExamples"/>, as Configure sees the desktop's example writer. It answers with
/// <see cref="Added"/> (an empty clone by default), or throws <see cref="Failure"/>, and keeps the folder and token of
/// every call. A test can run a check inside a call to see what Configure had done by then.
/// </summary>
public sealed class FakeRepositoryExamples : IRepositoryExamples
{
    private readonly List<(string Folder, CancellationToken Token)> calls = [];

    /// <summary>What each call returns: true when the clone counted as empty and examples were added.</summary>
    public bool Added { get; set; } = true;

    /// <summary>Thrown by each call, after it is recorded, instead of returning. Null when not set.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Runs inside each call with its folder, after it is recorded and before it returns or throws. Null when not set.</summary>
    public Action<string>? OnCall { get; set; }

    /// <summary>The folders every call was given, in order.</summary>
    public IReadOnlyList<string> Folders => [.. calls.Select(call => call.Folder)];

    /// <summary>The cancellation token every call was given, in order.</summary>
    public IReadOnlyList<CancellationToken> Tokens => [.. calls.Select(call => call.Token)];

    /// <inheritdoc />
    public Task<bool> AddIfEmptyAsync(string folder, CancellationToken cancellationToken)
    {
        calls.Add((folder, cancellationToken));
        OnCall?.Invoke(folder);
        return Failure is null ? Task.FromResult(Added) : Task.FromException<bool>(Failure);
    }
}
