using DataAccessLayer.Concrete.Context;
using EntityLayer.Concrete;
using EntityLayer.Rules;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer.Concrete.EntityFramework;

public class LessonPackageWorkflow
{
    private readonly AppDbContext _db;
    public LessonPackageWorkflow(AppDbContext db) => _db = db;
    public static bool SameTerms(MemberPackageGroup a, MemberPackageGroup b) =>
        a.CurrencyId == b.CurrencyId && a.BranchId == b.BranchId && a.ProductId == b.ProductId && a.ParticipantCount == b.ParticipantCount &&
        a.IsCancellable == b.IsCancellable;
    public static string Key(MemberPackageGroup p) => $"{p.CurrencyId}:{p.BranchId}:{p.ProductId}:{p.ParticipantCount}:{p.IsCancellable}";
    private IQueryable<CategoryBranch> Assignments(int teacherId) => _db.CategoryBranch.Where(a => a.Active && a.Branch.Active && a.Category.Active && !a.Category.SubCategories.Any() &&
        a.TeacherCategoryBranches.Any(t => t.TeacherId == teacherId && t.Active) &&
        _db.TeacherBranch.Any(t => t.TeacherId == teacherId && t.BranchId == a.BranchId && t.Active) &&
        _db.CategoryTeacher.Any(t => t.TeacherId == teacherId && t.CategoryId == a.CategoryId && t.Active));
    private IQueryable<MemberPackageMovement> CurrentDebits(int lessonId) => _db.MemberPackageMovement.Where(m =>
        m.LessonSessionId == lessonId && m.Type == MemberPackageMovementType.LessonDebit &&
        !_db.MemberPackageMovement.Any(r => r.ReversesMovementId == m.Id));
    public async Task<List<MemberPackage>> EligiblePackagesAsync(int teacherId, int? creditedLessonId = null)
    {
        var assignments = Assignments(teacherId);
        var credits = CurrentDebits(creditedLessonId ?? 0).Select(x => x.MemberPackageId);
        return await _db.MemberPackage.AsNoTracking().Where(p => p.State==0 && p.Member.Active &&
            (p.TotalLessonCount > p.UsedLessonCount || credits.Contains(p.Id)) &&
            assignments.Any(a => a.BranchId == p.MemberPackageGroup.BranchId && a.CategoryId == p.MemberPackageGroup.Product.CategoryId) )
            .Include(p => p.Member).Include(p => p.MemberPackageGroup).ThenInclude(g => g.Product)
            .OrderBy(p => p.Member.Name).ThenBy(p => p.Id).ToListAsync();
    }
    public async Task<List<LessonGroup>> GroupsAsync(int teacherId, int? creditedLessonId = null)
    {
        var eligible = (await EligiblePackagesAsync(teacherId, creditedLessonId)).Select(p => p.Id).ToArray();
        var assignments = Assignments(teacherId);
        return await _db.LessonGroup.AsNoTracking().Where(g => g.Active && g.Members.Count(m => m.Active) == g.ParticipantCount &&
                assignments.Any(a => a.BranchId == g.BranchId && a.CategoryId == g.CategoryId) &&
                g.Members.Where(m => m.Active).All(m => eligible.Contains(m.MemberPackageId)))
            .Include(g => g.Members).ThenInclude(m => m.MemberPackage).ThenInclude(p => p.MemberPackageGroup)
            .Include(g => g.Members).ThenInclude(m => m.MemberPackage).ThenInclude(p => p.Member)
            .Include(g => g.Product).ThenInclude(p => p.Product_L).ThenInclude(l => l.Language).AsSplitQuery().ToListAsync();
    }
    private async Task<List<LessonParticipant>> ResolveLegacyAsync(LessonSession lesson, List<int> attendedPackageIds, int? creditedLessonId = null)
    {
        if (lesson.PackageSnapshotId is null or <= 0) throw new InvalidOperationException("Branşa ait ders paketini seçiniz.");
        if (attendedPackageIds.Any(id => id <= 0) || attendedPackageIds.Distinct().Count() != attendedPackageIds.Count)
            throw new InvalidOperationException("Aynı paket bir derste tekrar seçilemez.");
        if (lesson.LessonGroupId.HasValue)
            await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"LessonGroup\" WHERE \"Id\" = {lesson.LessonGroupId.Value} FOR SHARE");
        var source = await _db.MemberPackageGroup.AsNoTracking().Include(g => g.Product).FirstOrDefaultAsync(g => g.Id == lesson.PackageSnapshotId);
        if (source == null || !await Assignments(lesson.TeacherId).AnyAsync(a => a.Id == lesson.CategoryBranchId && a.BranchId == source.BranchId && a.CategoryId == source.Product.CategoryId))
            throw new InvalidOperationException("Paket seçilen şube ve branşa ait değil veya eğitmen bu branşta görevli değil.");
        var pool = (await EligiblePackagesAsync(lesson.TeacherId, creditedLessonId)).Where(p => SameTerms(p.MemberPackageGroup, source)).ToDictionary(p => p.Id);
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(lesson.StartTime, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
        List<int> charged;
        if (source.ParticipantCount == 1)
        {
            if (lesson.LessonGroupId.HasValue || lesson.IsException || attendedPackageIds.Count != 1)
                throw new InvalidOperationException("Bireysel/PT dersi için tek kişinin PT paketini seçiniz.");
            charged = attendedPackageIds;
        }
        else
        {
            var group = (await GroupsAsync(lesson.TeacherId, creditedLessonId)).FirstOrDefault(g => g.Id == lesson.LessonGroupId);
            if (group == null || group.ProductId != source.ProductId || group.BranchId != source.BranchId || group.ParticipantCount != source.ParticipantCount ||
                group.IsCancellable != source.IsCancellable || group.LessonDurationMinutes != source.LessonDurationMinutes)
                throw new InvalidOperationException("Bu paket için tamamlanmış aktif bir grup seçiniz.");
            var defaults = group.Members.Where(m => m.Active).Select(m => m.MemberPackageId).ToList();
            if (lesson.IsException)
            {
                if (string.IsNullOrWhiteSpace(lesson.ExceptionReason) || lesson.ExceptionReason.Trim().Length < 5)
                    throw new InvalidOperationException("Farklı katılımcılar için en az 5 karakterlik istisna açıklaması giriniz.");
                if (attendedPackageIds.Count < 1 || attendedPackageIds.Count > source.ParticipantCount)
                    throw new InvalidOperationException("İstisna dersinde en az bir, en fazla paket kapasitesi kadar kişi seçiniz.");
                charged = attendedPackageIds;
            }
            else
            {
                if (attendedPackageIds.Except(defaults).Any()) throw new InvalidOperationException("Grup dışından kişi eklemek için istisna seçeneğini açıp açıklama giriniz.");
                if (attendedPackageIds.Count == 0 && source.IsCancellable)
                    throw new InvalidOperationException("İptalli grubun tamamı gelmediyse ders hakkı düşülmez; gerçekleşmeyen ders için kayıt göndermeyiniz.");
                charged = defaults;
            }
        }
        if (charged.Any(id => !pool.ContainsKey(id))) throw new InvalidOperationException("Seçilen paketlerden biri ders için uygun değil veya ders hakkı kalmamış.");
        if (charged.Select(id => pool[id].MemberId).Distinct().Count() != charged.Count) throw new InvalidOperationException("Aynı öğrenci bir derste iki paketten işlenemez.");
        if (charged.Any(id => pool[id].StartDate > date || pool[id].EndDate.HasValue && pool[id].EndDate.Value < date))
            throw new InvalidOperationException("Seçilen paketlerden biri ders tarihinde geçerli değil.");
        return charged.Select(id => new LessonParticipant
        { MemberPackageId = id, MemberId = pool[id].MemberId, Attended = attendedPackageIds.Contains(id) }).ToList();
    }
    private async Task<bool> ValidateStoredLegacyAsync(LessonSession lesson, int? creditedLessonId = null)
    {
        if (lesson.PackageSnapshotId == null || lesson.Participants.Any(p => p.MemberPackageId == null)) return false;
        if(lesson.LessonGroupId.HasValue)await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"LessonGroup\" WHERE \"Id\"={lesson.LessonGroupId.Value} FOR SHARE");
        if(lesson.Id>0 && lesson.LessonGroupId.HasValue && await _db.LessonGroup.AnyAsync(g=>g.Id==lesson.LessonGroupId && !g.Active))
            return await ValidateClosedStoredLessonAsync(lesson,creditedLessonId);
        try
        {
            var expected = await ResolveLegacyAsync(lesson, lesson.Participants.Where(p => p.Attended).Select(p => p.MemberPackageId!.Value).ToList(), creditedLessonId);
            return expected.OrderBy(p => p.MemberPackageId).Select(p => (p.MemberPackageId, p.MemberId, p.Attended))
                .SequenceEqual(lesson.Participants.OrderBy(p => p.MemberPackageId).Select(p => (p.MemberPackageId, p.MemberId, p.Attended)));
        }
        catch (InvalidOperationException) { return false; }
    }
    private async Task<bool> ValidateClosedStoredLessonAsync(LessonSession lesson,int? creditedLessonId){
        // Closing a group stops new lessons. An unchanged lesson submitted before closure can still be reviewed.
        var stored=await _db.LessonSession.AsNoTracking().Include(l=>l.Participants).SingleOrDefaultAsync(l=>l.Id==lesson.Id);
        if(stored==null || stored.TeacherId!=lesson.TeacherId || stored.LessonGroupId!=lesson.LessonGroupId || stored.PackageSnapshotId!=lesson.PackageSnapshotId || stored.CategoryBranchId!=lesson.CategoryBranchId || stored.StartTime!=lesson.StartTime || stored.EndTime!=lesson.EndTime || stored.IsException!=lesson.IsException || stored.ExceptionReason!=lesson.ExceptionReason)return false;
        if(!stored.Participants.OrderBy(p=>p.MemberPackageId).Select(p=>(p.MemberPackageId,p.MemberId,p.Attended)).SequenceEqual(lesson.Participants.OrderBy(p=>p.MemberPackageId).Select(p=>(p.MemberPackageId,p.MemberId,p.Attended))))return false;
        var group=await _db.LessonGroup.AsNoTracking().Include(g=>g.Members).SingleAsync(g=>g.Id==lesson.LessonGroupId);
        var source=await _db.MemberPackageGroup.AsNoTracking().Include(g=>g.Product).SingleOrDefaultAsync(g=>g.Id==lesson.PackageSnapshotId);
        if(source==null || !group.HasLessonHistory || group.ProductId!=source.ProductId || group.BranchId!=source.BranchId || group.ParticipantCount!=source.ParticipantCount || group.IsCancellable!=source.IsCancellable || group.LessonDurationMinutes!=source.LessonDurationMinutes)return false;
        if(!await Assignments(lesson.TeacherId).AnyAsync(a=>a.Id==lesson.CategoryBranchId && a.BranchId==group.BranchId && a.CategoryId==group.CategoryId))return false;
        var ids=lesson.Participants.Select(p=>p.MemberPackageId!.Value).ToArray();if(ids.Length==0 || ids.Length>group.ParticipantCount || ids.Distinct().Count()!=ids.Length)return false;
        if(!lesson.IsException){
            var last=group.Members.Max(m=>m.LeftAt);var defaults=group.Members.Where(m=>m.LeftAt==last).Select(m=>m.MemberPackageId).OrderBy(id=>id).ToArray();
            if(defaults.Length!=group.ParticipantCount || !defaults.SequenceEqual(ids.OrderBy(id=>id)))return false;
            if(source.IsCancellable && lesson.Participants.All(p=>!p.Attended))return false;
        }else if(lesson.Participants.Any(p=>!p.Attended) || string.IsNullOrWhiteSpace(lesson.ExceptionReason) || lesson.ExceptionReason.Trim().Length<5)return false;
        var packages=await _db.MemberPackage.AsNoTracking().Where(p=>ids.Contains(p.Id)).Include(p=>p.Member).Include(p=>p.MemberPackageGroup).ToListAsync();
        var credits=await CurrentDebits(creditedLessonId??0).Select(m=>m.MemberPackageId).ToListAsync();
        var date=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(lesson.StartTime,DateTimeKind.Utc),TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
        return packages.Count==ids.Length && packages.Select(p=>p.MemberId).Distinct().Count()==packages.Count && packages.All(p=>p.Member.Active && (p.RemainingLessonCount>0 || credits.Contains(p.Id)) && SameTerms(p.MemberPackageGroup,source) && p.StartDate<=date && (!p.EndDate.HasValue || date<=p.EndDate.Value));
    }
    // Current workflow: the teacher explicitly selects attendees and chargeable non-attendees.
    public async Task<List<LessonParticipant>> ResolveAsync(LessonSession lesson,List<int> attendedPackageIds,int? creditedLessonId=null,List<int>? absentPackageIds=null)
    {
        var absent=absentPackageIds??new();
        if(lesson.PackageSnapshotId is null or <=0)throw new InvalidOperationException("Branşa ait paket seçiniz.");
        if(attendedPackageIds.Count==0 || attendedPackageIds.Any(id=>id<=0) || absent.Any(id=>id<=0) || attendedPackageIds.Distinct().Count()!=attendedPackageIds.Count || absent.Distinct().Count()!=absent.Count || attendedPackageIds.Intersect(absent).Any())
            throw new InvalidOperationException("Katılan ve katılmayan üyeleri tekrar etmeden seçiniz.");
        var source=await _db.MemberPackageGroup.AsNoTracking().Include(s=>s.Product).SingleOrDefaultAsync(s=>s.Id==lesson.PackageSnapshotId);
        if(source==null || !await Assignments(lesson.TeacherId).AnyAsync(a=>a.Id==lesson.CategoryBranchId && a.BranchId==source.BranchId && a.CategoryId==source.Product.CategoryId))throw new InvalidOperationException("Paket seçilen şube/branşa ait değil veya eğitmen bu branşta görevli değil.");
        if(attendedPackageIds.Count>source.ParticipantCount || absent.Count>source.ParticipantCount || source.ParticipantCount==1 && absent.Count>0)throw new InvalidOperationException("Katılan kişi sayısı paket kapasitesini aşamaz. PT dersine katılmayan üye eklenemez.");
        if(attendedPackageIds.Count+absent.Count<source.ParticipantCount)throw new InvalidOperationException("Katılanlar ve hakkı düşülecek gelmeyenler paket kişi sayısını tamamlamalıdır.");
        if(absent.Count>0 && (source.IsCancellable || string.IsNullOrWhiteSpace(lesson.ExceptionReason) || lesson.ExceptionReason.Trim().Length<5))throw new InvalidOperationException("Katılmayan kişiden yalnızca iptalsiz pakette hak düşülebilir. En az 5 karakterlik açıklama giriniz.");
        var pool=(await EligiblePackagesAsync(lesson.TeacherId,creditedLessonId)).Where(p=>SameTerms(p.MemberPackageGroup,source)).ToDictionary(p=>p.Id);
        var charged=attendedPackageIds.Concat(absent).ToList();
        if(charged.Any(id=>!pool.ContainsKey(id)) || charged.Select(id=>pool[id].MemberId).Distinct().Count()!=charged.Count)throw new InvalidOperationException("Farklı üyelerin uyumlu ve kalan ders hakkı bulunan paketlerini seçiniz.");
        var day=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(lesson.StartTime,DateTimeKind.Utc),TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
        if(charged.Any(id=>pool[id].StartDate>day || pool[id].EndDate.HasValue && pool[id].EndDate<day))throw new InvalidOperationException("Seçilen paketlerden biri ders tarihinde geçerli değil.");
        lesson.LessonGroupId=null;lesson.IsException=absent.Count>0;
        return charged.Select(id=>new LessonParticipant{MemberPackageId=id,MemberId=pool[id].MemberId,Attended=attendedPackageIds.Contains(id)}).ToList();
    }
    public async Task<bool> ValidateStoredAsync(LessonSession lesson,int? creditedLessonId=null)
    {
        if(lesson.LessonGroupId.HasValue)return await ValidateStoredLegacyAsync(lesson,creditedLessonId);
        if(lesson.Participants.Any(p=>p.MemberPackageId==null))return false;
        try{
            var expected=await ResolveAsync(lesson,lesson.Participants.Where(p=>p.Attended).Select(p=>p.MemberPackageId!.Value).ToList(),creditedLessonId,lesson.Participants.Where(p=>!p.Attended).Select(p=>p.MemberPackageId!.Value).ToList());
            return expected.OrderBy(p=>p.MemberPackageId).Select(p=>(p.MemberPackageId,p.MemberId,p.Attended)).SequenceEqual(lesson.Participants.OrderBy(p=>p.MemberPackageId).Select(p=>(p.MemberPackageId,p.MemberId,p.Attended)));
        }catch(InvalidOperationException){return false;}
    }

    public async Task LockPackagesAsync(IEnumerable<int> ids)
    {
        var ordered = ids.Distinct().OrderBy(x => x).ToArray();
        if (ordered.Length > 0) await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"MemberPackage\" WHERE \"Id\" = ANY({ordered}) ORDER BY \"Id\" FOR UPDATE");
    }
    public async Task SyncChargesAsync(LessonSession lesson, int actorId, string reason)
    {
        var previous = await CurrentDebits(lesson.Id).ToListAsync();
        var preserveLegacyPercentage = previous.Any(m=>m.TeacherShareAmount.HasValue);
        var targets = lesson.Participants.Select(p => p.MemberPackageId ?? throw new InvalidOperationException("Ders kaydının paket bağlantısı eksik.")).ToHashSet();
        await LockPackagesAsync(targets.Concat(previous.Select(x => x.MemberPackageId)));
        var actor = await _db.User.AsNoTracking().Where(u => u.Id == actorId && u.Active && u.UserRoleId == 1).Select(u => u.Name + " " + u.LastName).SingleAsync();
        var rebill=previous.Where(x=>targets.Contains(x.MemberPackageId) && x.LessonStartTimeAtUse.HasValue && (x.LessonStartTimeAtUse!=lesson.StartTime || x.PerformingTeacherIdAtUse!=lesson.TeacherId)).Select(x=>x.MemberPackageId).ToHashSet();
        foreach (var debit in previous.Where(x => !targets.Contains(x.MemberPackageId) || rebill.Contains(x.MemberPackageId)))
        {
            var package = await _db.MemberPackage.SingleAsync(p => p.Id == debit.MemberPackageId);
            var latest = await _db.MemberPackageMovement.AsNoTracking().Where(m => m.MemberPackageId == package.Id).OrderByDescending(m => m.Revision).FirstAsync();
            var refund=MemberPackageLessonUsage.Return(package, latest, debit, lesson.Id, lesson.Revision, actorId, actor, reason);
            LessonEarningsWorkflow.CopyForReturn(debit,refund);_db.MemberPackageMovement.Add(refund);
            await _db.SaveChangesAsync();
        }
        foreach (var id in targets.Except(previous.Select(x => x.MemberPackageId)).Concat(rebill).Distinct().OrderBy(x => x))
        {
            var package = await _db.MemberPackage.SingleAsync(p => p.Id == id);
            var latest = await _db.MemberPackageMovement.AsNoTracking().Where(m => m.MemberPackageId == id).OrderByDescending(m => m.Revision).FirstAsync();
            var debit=MemberPackageLessonUsage.Consume(package, latest, lesson.Id, lesson.Revision, actorId, actor, reason);
            await LessonEarningsWorkflow.CaptureAsync(_db,debit,lesson,package.MemberId,preserveLegacyPercentage);_db.MemberPackageMovement.Add(debit);
            await _db.SaveChangesAsync();
        }
        if(!preserveLegacyPercentage)await FixedLessonEarningsWorkflow.CaptureAsync(_db,lesson,actorId,reason);
    }
}
