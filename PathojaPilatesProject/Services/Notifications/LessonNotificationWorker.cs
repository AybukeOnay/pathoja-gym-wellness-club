using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;

namespace PathojaPilatesProject.Services.Notifications;

public class LessonNotificationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes; private readonly ILogger<LessonNotificationWorker> _logger;
    public LessonNotificationWorker(IServiceScopeFactory scopes, ILogger<LessonNotificationWorker> logger) { _scopes = scopes; _logger = logger; }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope(); var dal = scope.ServiceProvider.GetRequiredService<ILowLessonDal>();
                var message = await dal.ClaimAsync(stoppingToken);
                if (message != null)
                {
                    var delivery = scope.ServiceProvider.GetRequiredService<LessonNotificationDelivery>();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var contactCurrent = await db.Member.AnyAsync(m => m.Id == message.MemberId && m.Active &&
                        (message.Channel == LessonNotificationChannel.Email ? m.Mail!.Trim() == message.Recipient : m.PhoneNumber!.Trim() == message.Recipient), stoppingToken);
                    if (!contactCurrent || message.PackageStateHash != await dal.CurrentStateHashAsync(message.MemberId, message.BranchId, message.Threshold))
                        await dal.FinishAsync(message.Id, LessonNotificationStatus.Skipped, "Paket veya iletişim bilgileri değişti; yeniden önizleme yapılmalıdır.", stoppingToken);
                    else if (!delivery.Available(message.Channel))
                        await dal.FinishAsync(message.Id, LessonNotificationStatus.Failed, "Gönderim kanalı yapılandırılmamış.", stoppingToken);
                    else
                    {
                        try
                        {
                            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken); timeout.CancelAfter(TimeSpan.FromSeconds(30));
                            await delivery.SendAsync(message, timeout.Token);
                            await dal.FinishAsync(message.Id, LessonNotificationStatus.Sent, "Sağlayıcı gönderimi kabul etti.", stoppingToken);
                        }
                        catch (Exception e)
                        {
                            _logger.LogError(e, "Bildirim sonucu doğrulanamadı. Bildirim: {Id}", message.Id);
                            await dal.FinishAsync(message.Id, LessonNotificationStatus.Unknown, "Sağlayıcı sonucu doğrulanamadı. Tekrar göndermeden önce kontrol ediniz; otomatik tekrar yapılmadı.", CancellationToken.None);
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e) { _logger.LogError(e, "Ders hakkı bildirim kuyruğu kontrol edilemedi."); }
            try { await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken); } catch (OperationCanceledException) { break; }
        }
    }
}
