using CoreLayer.Utilities.Mail;
using CoreLayer.Utilities.Sms;
using EntityLayer.Concrete;
using Microsoft.Extensions.Options;

namespace PathojaPilatesProject.Services.Notifications;

public class LessonNotificationDelivery
{
    private readonly IMailService _mail; private readonly ISmsService _sms; private readonly MailSettings _settings;
    public LessonNotificationDelivery(IMailService mail, ISmsService sms, IOptions<MailSettings> settings) { _mail = mail; _sms = sms; _settings = settings.Value; }
    public bool EmailAvailable => !string.IsNullOrWhiteSpace(_settings.Host) && !string.IsNullOrWhiteSpace(_settings.From);
    public bool SmsAvailable => _sms.IsConfigured;
    public bool Available(LessonNotificationChannel channel) => channel == LessonNotificationChannel.Email ? EmailAvailable : channel == LessonNotificationChannel.Sms && SmsAvailable;
    public Task SendAsync(LowLessonNotification message, CancellationToken token) => message.Channel switch
    {
        LessonNotificationChannel.Email => _mail.SendMailAsync(new MailRequest { To = message.Recipient, Subject = message.Subject, Body = message.Body, IsHtml = false }, token),
        LessonNotificationChannel.Sms => _sms.SendAsync(message.Recipient, message.Body, new Guid(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{message.BatchId}:{message.MemberId}:{message.Channel}")).AsSpan(0, 16)), token),
        _ => throw new InvalidOperationException("Geçersiz gönderim kanalı.")
    };
}
