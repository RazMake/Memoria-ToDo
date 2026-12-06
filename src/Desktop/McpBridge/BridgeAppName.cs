using System.Reflection;

namespace Memoria.ToDo.Desktop.McpBridge;

/// <summary>The app's name, read from the build's <c>Product</c> property so it has one home.</summary>
internal static class BridgeAppName
{
    public static string Value { get; } = Read();

    private static string Read()
    {
        var name = typeof(BridgeAppName).Assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
        return string.IsNullOrWhiteSpace(name)
            ? throw new InvalidOperationException("The build didn't set the Product property.")
            : name;
    }
}
