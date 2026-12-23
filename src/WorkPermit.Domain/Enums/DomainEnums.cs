namespace WorkPermit.Domain.Enums;

public enum AuthenticationMode
{
    Local = 0,
    ActiveDirectory = 1,
    Hybrid = 2
}

public enum AuthenticationSource
{
    Local = 0,
    ActiveDirectory = 1
}

public enum EmailOutboxStatus
{
    Pending = 0,
    Processing = 1,
    Sent = 2,
    Failed = 3,
    Cancelled = 4
}

public enum NotificationCategory
{
    Info = 0,
    Success = 1,
    Warning = 2,
    Error = 3
}

public enum ThemeMode
{
    System = 0,
    Light = 1,
    Dark = 2,
    CorporateBlue = 3,
    EmeraldSlate = 4,
    Claude = 5,
    Sap = 6
}
