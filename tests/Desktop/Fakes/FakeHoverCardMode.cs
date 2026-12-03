using Memoria.ToDo.Desktop.Platform;

namespace Memoria.ToDo.Desktop.Fakes;

public sealed class FakeHoverCardMode : IHoverCardMode
{
    public bool OpensOnHover { get; set; } = true;
}
