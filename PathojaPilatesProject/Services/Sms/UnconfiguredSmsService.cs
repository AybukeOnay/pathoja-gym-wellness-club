using CoreLayer.Utilities.Sms;

namespace PathojaPilatesProject.Services.Sms;

// Replace this registration with the chosen provider adapter when an account is available.
public class UnconfiguredSmsService : ISmsService
{
    public bool IsConfigured => false;
    public Task SendAsync(string recipient, string message, Guid messageId, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("SMS sağlayıcısı henüz tanımlanmadı.");
}
