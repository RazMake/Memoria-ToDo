using Memoria.ToDo.Desktop.Configure;

namespace Memoria.ToDo.Desktop.Fakes;

/// <summary>
/// The shared fake of <see cref="ISharedRepositories"/>, as Configure sees the desktop's shared repository list. It answers
/// with <see cref="Unlinked"/> (none by default), or throws <see cref="Failure"/>, and counts every read.
/// </summary>
public sealed class FakeSharedRepositories : ISharedRepositories
{
    /// <summary>What each read returns; changing it between reads changes the next answer.</summary>
    public IReadOnlyList<SharedRepository> Unlinked { get; set; } = [];

    /// <summary>Thrown by each read, after it is counted, instead of returning. Null when not set.</summary>
    public Exception? Failure { get; set; }

    /// <summary>How many times the list was read.</summary>
    public int Reads { get; private set; }

    /// <inheritdoc />
    public IReadOnlyList<SharedRepository> ReadUnlinked()
    {
        Reads++;
        return Failure is null ? Unlinked : throw Failure;
    }
}
