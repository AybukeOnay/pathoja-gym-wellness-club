using DataAccessLayer.Models.Reports;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer.Concrete.EntityFramework;

public partial class EfReportRepository
{
    public async Task<InstitutionReportSource> GetInstitutionReportAsync(DateTime fromUtc, DateTime toUtc, int? branchId, int? categoryId, int? teacherId)
    {
        // One consistent database snapshot across the attendance, sales and immutable ledger reads.
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        var source = new InstitutionReportSource
        {
            Branches = await _db.Branch.AsNoTracking().OrderBy(b => b.Name).Select(b => new InstitutionOption(b.Id, b.Name)).ToListAsync(),
            Categories = await _db.Category.AsNoTracking().Select(c => new InstitutionOption(c.Id, c.Category_L.Where(l => l.Language.Code == "TR").Select(l => l.Name).FirstOrDefault() ?? "Branş")).ToListAsync(),
            Teachers = await _db.Teacher.AsNoTracking().OrderBy(t => t.User.Name).Select(t => new InstitutionOption(t.Id, t.User.Name + " " + t.User.LastName)).ToListAsync()
        };
        var categoryTree = await _db.Category.AsNoTracking().Select(c => new { c.Id, c.ParentCategoryId }).ToListAsync();
        var categoryIds = new HashSet<int>();
        if (categoryId.HasValue)
        {
            categoryIds.Add(categoryId.Value);
            bool changed;
            do
            {
                changed = false;
                foreach (var category in categoryTree)
                    if (category.ParentCategoryId.HasValue && categoryIds.Contains(category.ParentCategoryId.Value))
                        changed |= categoryIds.Add(category.Id);
            } while (changed);
        }
        var lessons = _db.LessonSession.AsNoTracking().AsQueryable();
        if (branchId.HasValue) lessons = lessons.Where(l => l.CategoryBranch.BranchId == branchId);
        if (categoryId.HasValue) lessons = lessons.Where(l => categoryIds.Contains(l.CategoryBranch.CategoryId));
        if (teacherId.HasValue) lessons = lessons.Where(l => l.TeacherId == teacherId);
        var zone=TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,zone));
        var todayStart=TimeZoneInfo.ConvertTimeToUtc(today.ToDateTime(TimeOnly.MinValue),zone);
        var tomorrow=TimeZoneInfo.ConvertTimeToUtc(today.AddDays(1).ToDateTime(TimeOnly.MinValue),zone);
        source.TotalApprovedLessonCount=await lessons.CountAsync(l=>l.Status==LessonStatus.Approved);
        source.TodayLessonCount=await lessons.CountAsync(l=>l.Status==LessonStatus.Approved&&l.StartTime>=todayStart&&l.StartTime<tomorrow);
        var members=_db.Member.AsNoTracking().Where(m=>m.Active);
        if(branchId.HasValue||categoryId.HasValue)members=members.Where(m=>_db.MemberPackage.Any(p=>p.MemberId==m.Id&&(!branchId.HasValue||p.MemberPackageGroup.BranchId==branchId)&&(!categoryId.HasValue||categoryIds.Contains(p.MemberPackageGroup.Product.CategoryId))));
        if(teacherId.HasValue)members=members.Where(m=>_db.LessonParticipant.Any(p=>p.MemberId==m.Id&&lessons.Any(l=>l.Id==p.LessonSessionId&&l.Status==LessonStatus.Approved)));
        source.ActiveMemberCount=await members.CountAsync();
        var staff=_db.User.AsNoTracking().Where(u=>u.Active&&(u.Role.Name=="Admin"||u.Role.Name=="Teacher"));
        if(branchId.HasValue||categoryId.HasValue||teacherId.HasValue)staff=staff.Where(u=>_db.Teacher.Any(t=>t.UserId==u.Id&&(!teacherId.HasValue||t.Id==teacherId)&&_db.TeacherCategoryBranch.Any(a=>a.TeacherId==t.Id&&a.Active&&(!branchId.HasValue||a.CategoryBranch.BranchId==branchId)&&(!categoryId.HasValue||categoryIds.Contains(a.CategoryBranch.CategoryId)))));
        source.ActiveStaffCount=await staff.CountAsync();
        var balances=_db.MemberPackage.AsNoTracking().Where(p=>p.Member.Active&&p.State==0&&p.TotalLessonCount>p.UsedLessonCount&&p.StartDate<=today&&(!p.EndDate.HasValue||p.EndDate>=today)&&p.MemberPackageGroup.Product.Active&&p.MemberPackageGroup.Product.Category.Active&&p.MemberPackageGroup.Branch.Active);
        if(branchId.HasValue)balances=balances.Where(p=>p.MemberPackageGroup.BranchId==branchId);
        if(categoryId.HasValue)balances=balances.Where(p=>categoryIds.Contains(p.MemberPackageGroup.Product.CategoryId));
        if(teacherId.HasValue)balances=balances.Where(p=>members.Any(m=>m.Id==p.MemberId));
        var balancePackages=await balances.Include(p=>p.MemberPackageGroup).Include(p=>p.Movements.OrderByDescending(m=>m.Revision).Take(1)).ToListAsync();
        source.CurrentBalances=balancePackages.GroupBy(p=>p.MemberPackageGroup.CurrencyCode).ToDictionary(g=>g.Key,g=>g.Sum(p=>EntityLayer.Rules.MemberPackageLedger.Project(p,p.Movements.FirstOrDefault()).RemainingAmount));
        lessons=lessons.Where(l=>l.StartTime>=fromUtc&&l.StartTime<toUtc);
        source.Lessons = await lessons.OrderByDescending(l => l.StartTime).ThenByDescending(l => l.Id).Select(l => new InstitutionLesson
        {
            Id = l.Id, Time = l.StartTime, Status = l.Status, BranchId = l.CategoryBranch.BranchId,
            Branch = l.CategoryBranch.Branch.Name, CategoryId = l.CategoryBranch.CategoryId,
            Category = l.CategoryBranch.Category.Category_L.Where(c => c.Language.Code == "TR").Select(c => c.Name).FirstOrDefault() ?? "Branş",
            TeacherId = l.TeacherId, Teacher = l.Teacher.User.Name + " " + l.Teacher.User.LastName
        }).ToListAsync();
        source.Visits = await _db.LessonParticipant.AsNoTracking().Where(p => lessons.Any(l => l.Id == p.LessonSessionId))
            .Select(p => new InstitutionVisit(p.LessonSessionId, p.MemberId, p.Attended, p.Member.Name + " " + p.Member.LastName)).ToListAsync();
        source.UnpricedLessons = await lessons.CountAsync(l => l.Status == LessonStatus.Approved && !_db.MemberPackageMovement.Any(m => m.LessonSessionId == l.Id && m.Type == MemberPackageMovementType.LessonDebit));

        // Use immutable lesson-time/teacher snapshots for corrections and their matching returns.
        var ledger = _db.MemberPackageMovement.AsNoTracking().Where(m =>
            (m.Type == MemberPackageMovementType.LessonDebit || m.Type == MemberPackageMovementType.LessonReturn) &&
            (m.LessonStartTimeAtUse ?? m.LessonSession!.StartTime) >= fromUtc &&
            (m.LessonStartTimeAtUse ?? m.LessonSession!.StartTime) < toUtc);
        if (branchId.HasValue) ledger = ledger.Where(m => m.MemberPackage.MemberPackageGroup.BranchId == branchId);
        if (categoryId.HasValue) ledger = ledger.Where(m => categoryIds.Contains(m.MemberPackage.MemberPackageGroup.Product.CategoryId));
        if (teacherId.HasValue) ledger = ledger.Where(m => (m.PerformingTeacherIdAtUse ?? m.LessonSession!.TeacherId) == teacherId);
        var rights=await ledger.Select(m=>new{Currency=m.MemberPackage.MemberPackageGroup.CurrencyCode,Sign=m.Type==MemberPackageMovementType.LessonReturn?-1:1}).ToListAsync();
        source.DebitedRights=rights.GroupBy(x=>x.Currency).ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Sign));
        ledger=ledger.Where(m=>m.TeacherShareAmount.HasValue || m.Type==MemberPackageMovementType.LessonDebit && !_db.MemberPackageMovement.Any(r=>r.ReversesMovementId==m.Id) && !_db.FixedLessonEarning.Any(e=>e.LessonSessionId==m.LessonSessionId && !e.IsReturn && !_db.FixedLessonEarning.Any(r=>r.ReversesEarningId==e.Id)) && !_db.Set<LessonEarningBatch>().Any(b=>b.LessonSessionId==m.LessonSessionId && !b.IsReturn && !_db.Set<LessonEarningBatch>().Any(r=>r.ReversesBatchId==b.Id)));
        source.Money = await ledger.Select(m => new InstitutionMoney(m.MemberPackage.MemberPackageGroup.CurrencyCode,
            m.UnitAmount ?? 0m, m.TeacherShareAmount, m.ClubShareAmount, m.Type == MemberPackageMovementType.LessonReturn,m.LessonStartTimeAtUse??m.LessonSession!.StartTime,m.LessonSessionId)).ToListAsync();

        var fixedLedger=_db.FixedLessonEarning.AsNoTracking().Where(e=>e.LessonTime>=fromUtc && e.LessonTime<toUtc);
        if(branchId.HasValue)fixedLedger=fixedLedger.Where(e=>e.LessonSession.CategoryBranch.BranchId==branchId);
        if(categoryId.HasValue)fixedLedger=fixedLedger.Where(e=>categoryIds.Contains(e.CategoryId));
        if(teacherId.HasValue)fixedLedger=fixedLedger.Where(e=>e.TeacherId==teacherId);
        source.Money.AddRange(await fixedLedger.Select(e=>new InstitutionMoney(e.CurrencyCode,e.Revenue,e.TeacherAmount,e.ClubAmount,e.IsReturn,e.LessonTime,e.LessonSessionId)).ToListAsync());
        var batches=_db.Set<LessonEarningBatch>().AsNoTracking().Where(b=>b.LessonTime>=fromUtc && b.LessonTime<toUtc);
        if(branchId.HasValue)batches=batches.Where(b=>b.LessonSession.CategoryBranch.BranchId==branchId);
        if(categoryId.HasValue)batches=batches.Where(b=>categoryIds.Contains(b.CategoryId));
        if(teacherId.HasValue)batches=batches.Where(b=>b.PerformingTeacherId==teacherId);
        if(!teacherId.HasValue)source.Money.AddRange(await batches.Select(b=>new InstitutionMoney(b.CurrencyCode,b.Revenue,b.TeacherTotal,b.ClubAmount,b.IsReturn,b.LessonTime,b.LessonSessionId)).ToListAsync());
        else{var payouts=_db.Set<LessonEarningPayout>().AsNoTracking().Where(p=>p.TeacherId==teacherId && p.Batch.LessonTime>=fromUtc&&p.Batch.LessonTime<toUtc);if(branchId.HasValue)payouts=payouts.Where(p=>p.Batch.LessonSession.CategoryBranch.BranchId==branchId);if(categoryId.HasValue)payouts=payouts.Where(p=>categoryIds.Contains(p.Batch.CategoryId));source.Money.AddRange(await payouts.Select(p=>new InstitutionMoney(p.Batch.CurrencyCode,p.Batch.PerformingTeacherId==teacherId?p.Batch.Revenue:p.BasisAmount,p.FixedAmount+p.ReferralAmount,p.Batch.PerformingTeacherId==teacherId?p.Batch.ClubAmount:0m,p.Batch.IsReturn,p.Batch.LessonTime,p.Batch.LessonSessionId)).ToListAsync());}
        // Sales have no assigned teacher: a teacher filter must not invent attribution.
        if (!teacherId.HasValue)
        {
            var sold = _db.MemberPackage.AsNoTracking().Where(p => p.MemberPackageGroup.SoldAt >= fromUtc && p.MemberPackageGroup.SoldAt < toUtc);
            if (branchId.HasValue) sold = sold.Where(p => p.MemberPackageGroup.BranchId == branchId);
            if (categoryId.HasValue) sold = sold.Where(p => categoryIds.Contains(p.MemberPackageGroup.Product.CategoryId));
            source.Sales = await sold.Select(p => new InstitutionSale(p.MemberPackageGroup.CurrencyCode, p.MemberPackageGroup.ReferencePricePerPerson, p.SalePrice,p.SaleBaseAmount)).ToListAsync();
            var adjustments = _db.MemberPackageMovement.AsNoTracking().Where(m => m.CreatedAt >= fromUtc && m.CreatedAt < toUtc &&
                (m.Type == MemberPackageMovementType.PaidAddition || m.Type == MemberPackageMovementType.Correction));
            if (branchId.HasValue) adjustments = adjustments.Where(m => m.MemberPackage.MemberPackageGroup.BranchId == branchId);
            if (categoryId.HasValue) adjustments = adjustments.Where(m => categoryIds.Contains(m.MemberPackage.MemberPackageGroup.Product.CategoryId));
            source.Adjustments = await adjustments.Select(m => new InstitutionAdjustment(m.MemberPackage.MemberPackageGroup.CurrencyCode, m.AfterAmount - m.BeforeAmount)).ToListAsync();
        }
        await tx.CommitAsync();
        return source;
    }
}

