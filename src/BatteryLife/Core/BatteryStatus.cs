namespace BatteryLife.Core;

public enum PowerLineState : byte
{
    Unknown = 0,
    Offline = 1,
    Online = 2
}

public readonly record struct BatteryStatus(byte Percent, PowerLineState PowerLine, bool HasBattery);
