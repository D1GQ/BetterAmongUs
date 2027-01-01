using BetterAmongUs.Enums;

namespace BetterAmongUs.Utilities.Extension;

/// <summary>
/// Provides extension methods for <see cref="AntiCheatFlags"/>.
/// </summary>
internal static class AntiCheatExtensions
{
    /// <summary>
    /// A mask representing all severity-related flags.
    /// </summary>
    private const AntiCheatFlags SeverityMask =
        AntiCheatFlags.Low | AntiCheatFlags.Medium |
        AntiCheatFlags.High | AntiCheatFlags.Absolute;

    /// <summary>
    /// Determines whether the specified <paramref name="flags"/> are at least the given <paramref name="level"/>.
    /// </summary>
    /// <param name="flags">The flags to evaluate.</param>
    /// <param name="level">The minimum severity level to compare against.</param>
    /// <returns>
    /// <see langword="true"/> if the severity of <paramref name="flags"/> is greater than or equal to
    /// <paramref name="level"/>; otherwise, <see langword="false"/>.
    /// </returns>
    internal static bool IsAtLeast(this AntiCheatFlags flags, AntiCheatFlags level)
        => (flags & SeverityMask) >= level;
}