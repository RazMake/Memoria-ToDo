using System.Numerics;
using System.Text.RegularExpressions;

namespace Memoria.ToDo.Shared.Platform;

/// <summary>A release's version: three whole numbers, compared in order.</summary>
public readonly record struct ReleaseVersion(BigInteger Major, BigInteger Minor, BigInteger Patch) : IComparable<ReleaseVersion>
{
    private static readonly Lazy<Regex> Pattern = new(() =>
        new Regex($"\\A{ReleaseMetadata.VersionPattern}\\z", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking));

    /// <summary>
    /// The version in text such as "1.4.0", or null when it isn't one: anything but three parts of ASCII
    /// digits without leading zeros, as the metadata's version pattern says. Throws ArgumentNullException
    /// when text is null.
    /// </summary>
    public static ReleaseVersion? Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var match = Pattern.Value.Match(text);
        return match.Success
            ? new ReleaseVersion(
                BigInteger.Parse(match.Groups[1].ValueSpan),
                BigInteger.Parse(match.Groups[2].ValueSpan),
                BigInteger.Parse(match.Groups[3].ValueSpan))
            : null;
    }

    public int CompareTo(ReleaseVersion other)
    {
        var major = Major.CompareTo(other.Major);
        if (major != 0) return major;
        var minor = Minor.CompareTo(other.Minor);
        return minor != 0 ? minor : Patch.CompareTo(other.Patch);
    }
}
