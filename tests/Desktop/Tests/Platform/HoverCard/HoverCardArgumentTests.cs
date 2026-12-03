using System.Windows;
using Memoria.ToDo.Desktop.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.Platform.Tests.HoverCard;

using HoverCard = Memoria.ToDo.Desktop.Platform.HoverCard;

[Unit]
public class HoverCardArgumentTests
{
    private static Task<HoverPart?> NoPart(Point at) => Task.FromResult<HoverPart?>(null);

    [WpfFact]
    public void Rejects_a_null_owner()
    {
        Assert.Throws<ArgumentNullException>(() => new HoverCard(null!, NoPart, new FakeDragPointer(), new FakeHoverCardMode(), Serilog.Core.Logger.None));
    }

    [WpfFact]
    public void Rejects_a_null_part_finder()
    {
        Assert.Throws<ArgumentNullException>(() => new HoverCard(new FrameworkElement(), null!, new FakeDragPointer(), new FakeHoverCardMode(), Serilog.Core.Logger.None));
    }

    [WpfFact]
    public void Rejects_a_null_pointer()
    {
        var error = Assert.Throws<ArgumentNullException>(() => new HoverCard(new FrameworkElement(), NoPart, null!, new FakeHoverCardMode(), Serilog.Core.Logger.None));

        Assert.Equal("pointer", error.ParamName);
    }

    [WpfFact]
    public void Rejects_a_null_mode()
    {
        var error = Assert.Throws<ArgumentNullException>(() => new HoverCard(new FrameworkElement(), NoPart, new FakeDragPointer(), null!, Serilog.Core.Logger.None));
        Assert.Equal("mode", error.ParamName);
    }

    [WpfFact]
    public void Rejects_a_null_logger()
    {
        var error = Assert.Throws<ArgumentNullException>(() => new HoverCard(new FrameworkElement(), NoPart, new FakeDragPointer(), new FakeHoverCardMode(), null!));

        Assert.Equal("logger", error.ParamName);
    }
}
