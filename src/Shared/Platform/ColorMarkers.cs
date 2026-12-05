namespace Memoria.ToDo.Shared.Platform;

/// <summary>The characters of colored text: <c>:name(text)</c> and the older <c>:name[text]</c>.</summary>
public static class ColorMarkers
{
    public const char Colon = ':';
    public const char Open = '(';
    public const char Close = ')';
    public const char OldOpen = '[';
    public const char OldClose = ']';

    /// <summary>True when <paramref name="c"/> is a lowercase ASCII letter, the only characters allowed in a color name.</summary>
    public static bool IsNameCharacter(char c) => c is >= 'a' and <= 'z';

    /// <summary>The opening marker for a color name, such as <c>:red(</c>.</summary>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or holds a character that isn't a lowercase ASCII letter.</exception>
    public static string OpenFor(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Length == 0)
        {
            throw new ArgumentException("A color name can't be empty.", nameof(name));
        }

        foreach (var c in name)
        {
            if (!IsNameCharacter(c))
            {
                throw new ArgumentException($"'{name}' isn't a valid color name.", nameof(name));
            }
        }

        return $"{Colon}{name}{Open}";
    }
}
