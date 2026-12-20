namespace CoreLayer.Utilities.Sms;

public interface ISmsService
{
    bool IsConfigured { get; }
    Task SendAsync(string recipient, string message, Guid messageId, CancellationToken cancellationToken = default);
}
