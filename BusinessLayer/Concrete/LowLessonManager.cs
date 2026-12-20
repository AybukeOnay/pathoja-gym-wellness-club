using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Member.Admin;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using EntityLayer.Rules;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BusinessLayer.Concrete;

public class LowLessonManager : ILowLessonService
{
    private readonly ILowLessonDal _dal;
    public LowLessonManager(ILowLessonDal dal) => _dal = dal;
    public async Task<LowLessonPageDto> GetPageAsync(int? branchId, int threshold, string? search, int page)
    {
        var result = await _dal.GetPageAsync(branchId, threshold, search, page);
        return new() { Page = result.Page, TotalCount = result.Count, Items = result.Members.Select(m => new LowLessonMemberDto
        {
            Id = m.Id, Name = m.Name + " " + m.LastName, Email = m.Mail, Phone = m.PhoneNumber,
            Packages = result.Packages.Where(p => p.MemberId == m.Id).Select(p => $"{p.MemberPackageGroup.ProductName} · {p.RemainingLessonCount} ders · {p.MemberPackageGroup.BranchName}").ToList(),
            LastStatus = result.Recent.FirstOrDefault(n => n.MemberId == m.Id) is { } last ? LowLessonState.StatusText(last.Status) : null,
            LastNotificationAt = result.Recent.FirstOrDefault(n => n.MemberId == m.Id)?.CreatedAt
        }).ToList() };
    }
    public async Task<LowLessonPreviewDto> PreviewAsync(LowLessonSendDto dto)
    {
        if (dto.MemberIds == null || dto.Subject == null || dto.Note == null || dto.MemberIds.Any(id => id <= 0) || dto.RequestId == Guid.Empty || dto.Threshold is < 0 or > 10 || dto.BranchId is <= 0 || dto.MemberIds.Count > 200 || (!dto.AllFiltered && dto.MemberIds.Count == 0) ||
            dto.Subject.Length > 120 || string.IsNullOrWhiteSpace(dto.Subject) || dto.Subject.Contains('\r') || dto.Subject.Contains('\n') || dto.Note.Length > 500 || dto.Search?.Length > 100 ||
            dto.Channel is not (LessonNotificationChannel.Email or LessonNotificationChannel.Sms)) throw new InvalidOperationException("Üye seçimini, mesajı ve filtreleri kontrol ediniz.");
        var data = await _dal.GetRecipientsAsync(dto.BranchId, dto.Threshold, dto.Search, dto.MemberIds.Distinct().ToList(), dto.AllFiltered);
        var preview = new LowLessonPreviewDto();
        foreach (var member in data.Members)
        {
            var recipient = (dto.Channel == LessonNotificationChannel.Email ? member.Mail : member.PhoneNumber)?.Trim();
            var valid = dto.Channel == LessonNotificationChannel.Email ? MailAddress.TryCreate(recipient, out var mail) && mail.Address == recipient : !string.IsNullOrWhiteSpace(recipient) && recipient.Count(char.IsDigit) >= 10;
            if (!valid) { preview.Skipped.Add(member.Name + " " + member.LastName + " — iletişim bilgisi eksik/geçersiz"); continue; }
            var packages = data.Packages.Where(p => p.MemberId == member.Id).OrderBy(p => p.Id).ToList();
            var text = $"Merhaba {member.Name},\n" + string.Join("\n", packages.Select(p => $"{p.MemberPackageGroup.ProductName}: {p.RemainingLessonCount} ders hakkınız kaldı.")) + "\n\n" + dto.Note.Trim() + "\nPathoja";
            preview.Recipients.Add(new() { MemberId = member.Id, Name = member.Name + " " + member.LastName, Recipient = recipient!, Body = text, StateHash = LowLessonState.Hash(packages) });
        }
        preview.Hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { dto.Channel, dto.Subject, dto.Note, Recipients = preview.Recipients }))));
        return preview;
    }
    public async Task<int> QueueAsync(LowLessonSendDto dto, int actor)
    {
        var preview = await PreviewAsync(dto);
        if (preview.Hash != dto.PreviewHash) throw new InvalidOperationException("Paket veya iletişim bilgileri değişti. Önizlemeyi yeniden oluşturunuz.");
        if (preview.Recipients.Count == 0) throw new InvalidOperationException("Gönderime uygun üye bulunamadı.");
        var messages = preview.Recipients.Select(r => new LowLessonNotification
        {
            BatchId = dto.RequestId, BatchHash = preview.Hash, MemberId = r.MemberId, MemberName = r.Name, Recipient = r.Recipient,
            Channel = dto.Channel, Subject = dto.Subject, Body = r.Body, PackageStateHash = r.StateHash, BranchId = dto.BranchId,
            Threshold = dto.Threshold, CreatedByUserId = actor, CreatedAt = DateTime.UtcNow
        }).ToList();
        return await _dal.QueueAsync(dto.RequestId, preview.Hash, messages, actor);
    }
}
