namespace Javna.Domain.ValueObjects;

public enum MessageStatus
{
    Received = 0,
    Queued = 1,
    Processing = 2,
    Dispatched = 3,
    Failed = 4
}

public enum MessageChannel
{
    Sms = 0,
    WhatsApp = 1,
    Viber = 2
}
