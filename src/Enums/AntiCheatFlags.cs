namespace BetterAmongUs.Enums;

[Flags]
internal enum AntiCheatFlags
{
    None = 0,
    Low = 1 << 0,
    Medium = 1 << 1,
    High = 1 << 2,
    Absolute = 1 << 3,
    Cancel = 1 << 4,
}