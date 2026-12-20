using EntityLayer.Concrete;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EntityLayer.Rules;

public static class LowLessonState
{
    public static string Hash(IEnumerable<MemberPackage> packages) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        JsonSerializer.Serialize(packages.OrderBy(p => p.Id).Select(p => new { p.Id, p.TotalLessonCount, p.UsedLessonCount, p.Revision, p.EndDate })))));
    public static string StatusText(LessonNotificationStatus status) => status switch
    { LessonNotificationStatus.Pending => "Sırada", LessonNotificationStatus.Processing => "Gönderiliyor", LessonNotificationStatus.Sent => "Gönderildi", LessonNotificationStatus.Skipped => "Atlandı", LessonNotificationStatus.Unknown => "Sonuç belirsiz — kontrol edilmeli", _ => "Gönderilemedi" };
}
