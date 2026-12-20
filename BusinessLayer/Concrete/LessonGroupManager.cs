using BusinessLayer.Abstract;
using BusinessLayer.DTOs.LessonGroup.Admin;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using FluentValidation;
using FluentValidation.Results;

namespace BusinessLayer.Concrete;

public class LessonGroupManager : ILessonGroupService
{
    private readonly ILessonGroupDal _dal;
    private readonly IValidator<LessonGroupUpdateDto> _validator;
    public LessonGroupManager(ILessonGroupDal dal, IValidator<LessonGroupUpdateDto> validator)
    { _dal = dal; _validator = validator; }

    public async Task<LessonGroupPageDto> GetPageAsync(int branchId, string? search, int page, bool? active = null)
    {
        var result = await _dal.GetPageAsync(branchId, search?.Trim(), page, active);
        return new LessonGroupPageDto
        {
            PageNumber = result.Page, TotalCount = result.TotalCount,
            Items = result.Items.Select(group => new LessonGroupListDto
            {
                Active=group.Active,HasLessonHistory=group.HasLessonHistory,
                OccupiedCount=group.Active?group.Members.Count(m=>m.Active):group.Members.Count(m=>m.LeftAt.HasValue && m.LeftAt==group.Members.Max(x=>x.LeftAt)),
                Id = group.Id, Revision = group.Revision, Name = group.Name, Capacity = group.ParticipantCount,
                CategoryName = group.Category.Category_L.FirstOrDefault(x => x.Language.Code == "TR")?.Name ?? "Branş",
                ProductName = group.Product.Product_L.FirstOrDefault(x => x.Language.Code == "TR")?.Name ?? "Paket",
                DurationMinutes = group.LessonDurationMinutes, IsCancellable = group.IsCancellable,
                Members = group.Members.Where(x => x.Active || !group.Active).GroupBy(x=>x.MemberPackageId).Select(g=>g.OrderByDescending(m=>m.JoinedAt).ThenByDescending(m=>m.Id).First()).Select(x => new LessonGroupPersonDto
                {
                    PreviousMembership=!group.Active && x.LeftAt!=group.Members.Max(m=>m.LeftAt),
                    Name = $"{x.MemberPackage.Member.Name} {x.MemberPackage.Member.LastName}",
                    Remaining = Math.Max(0, x.MemberPackage.RemainingLessonCount)
                }).ToList()
            }).Concat(result.Unmatched.Select(p=>new LessonGroupListDto{Id=-p.Id,IsUnmatched=true,Name=p.MemberPackageGroup.ProductName,ProductName=p.MemberPackageGroup.ProductName,CategoryName=p.MemberPackageGroup.CategoryName,Capacity=p.MemberPackageGroup.ParticipantCount,OccupiedCount=1,IsCancellable=p.MemberPackageGroup.IsCancellable,Members=new(){new(){Name=p.Member.Name+" "+p.Member.LastName,Remaining=p.RemainingLessonCount}}})).OrderBy(x=>x.Name).ThenBy(x=>x.IsUnmatched).ThenBy(x=>Math.Abs(x.Id)).ToList()
        };
    }
    public async Task<LessonGroupUpdateDto?> GetForEditAsync(int id)
    {
        var group = await _dal.GetForEditAsync(id);
        if(group?.HasLessonHistory==true)EnsureSaved(LessonGroupSaveResult.HasLessonHistory);
        return group == null ? null : new LessonGroupUpdateDto
        {
            Id = group.Id, Revision = group.Revision, BranchId = group.BranchId, Name = group.Name,
            MemberPackageIds = group.Members.Where(x => x.Active).OrderBy(x => x.Id).Select(x => x.MemberPackageId).ToList()
        };
    }
    private static LessonGroupPackageDto Option(MemberPackage p) => new()
    {
        Id = p.Id, Capacity = p.MemberPackageGroup.ParticipantCount,
        Text = $"{p.MemberPackageGroup.ProductName} · {p.TotalLessonCount} ders · " +
               $"{(p.MemberPackageGroup.IsCancellable ? "İptalli" : "İptalsiz")} · {p.Member.Name} {p.Member.LastName}"
    };
    public async Task<List<LessonGroupPackageDto>> GetSelectedPackagesAsync(int id)
    {
        var group = await _dal.GetForEditAsync(id);
        return group?.Members.Where(x => x.Active).OrderBy(x => x.Id).Select(x => Option(x.MemberPackage)).ToList() ?? new();
    }
    public async Task<List<LessonGroupPackageDto>> SearchPackagesAsync(int branchId, int? anchorId, int groupId, string? term, int page)
        => (await _dal.SearchPackagesAsync(branchId, anchorId, groupId, term?.Trim(), page)).Select(Option).ToList();
    public async Task SaveAsync(LessonGroupUpdateDto dto, int actorId)
    {
        await _validator.ValidateAndThrowAsync(dto);
        EnsureSaved(await _dal.SaveAsync(dto.Id, dto.Revision, dto.BranchId, dto.Name?.Trim(), dto.MemberPackageIds, actorId));
    }
    public async Task DeactivateAsync(int id, int revision, int actorId)
        => EnsureSaved(await _dal.DeactivateAsync(id, revision, actorId));
    private static void EnsureSaved(LessonGroupSaveResult result)
    {
        if (result == LessonGroupSaveResult.Saved) return;
        var message = result switch
        {
            LessonGroupSaveResult.HasLessonHistory => "Ders geçmişi bulunan grup düzenlenemez. Grubu pasife alıp yeni bir grup oluşturunuz.",
            LessonGroupSaveResult.NotFound => "Grup bulunamadı veya pasif.",
            LessonGroupSaveResult.Changed => "Grup başka bir işlemde değişti. Sayfayı yenileyiniz.",
            LessonGroupSaveResult.AlreadyGrouped => "Seçilen paketlerden biri başka bir gruba bağlanmış. Listeyi yenileyiniz.",
            _ => "Aynı şube, paket, kişi kapasitesi, ders süresi ve iptal koşuluna sahip, ders hakkı bulunan farklı üyeleri seçiniz."
        };
        throw new ValidationException(new[] { new ValidationFailure(string.Empty, message) });
    }
}
