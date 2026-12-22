using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using DataAccessLayer.Repositories;
using EntityLayer.Concrete;
using EntityLayer.Rules;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DataAccessLayer.Concrete.EntityFramework
{
    public class EfMemberPackageGroupRepository : GenericRepository<MemberPackageGroup>, IMemberPackageGroupDal
    {
        private const decimal MaximumMoney = MemberPackageLedger.MaximumAmount;

        public EfMemberPackageGroupRepository(AppDbContext context): base(context)
        {}

        private IQueryable<ProductPrice> GetSalePricesQuery(DateTime now)
        {
            return _context.ProductPrice.Where(price =>
                price.Active &&

                price.PackagePriceStartDate <= now &&
                (!price.PackagePriceEndDate.HasValue ||
                 price.PackagePriceEndDate.Value > now) &&

                price.TeacherId == null &&
                price.ProductOptionId == null &&

                price.ProductFeatureId.HasValue &&
                price.ProductFeature!.Active &&
                price.ProductFeature.ProductId == price.ProductId &&

                price.Product.Active &&
                price.Product.Category.Active &&
                !price.Product.Category.SubCategories.Any() &&

                price.Branch.Active &&
                price.Currency.Active &&

                (!price.CampaignId.HasValue ||
                 (price.Campaign.Active &&
                  price.Campaign.CampaignStartTime <= now &&
                  (!price.Campaign.CampaignEndTime.HasValue ||
                   price.Campaign.CampaignEndTime.Value > now))) &&

                _context.CategoryBranch.Any(relation =>
                    relation.Active &&
                    relation.BranchId == price.BranchId &&
                    relation.CategoryId == price.Product.CategoryId));
        }

        public async Task<Product?> GetProductForSaleAsync(int productId)
        {
            return await _context.Product
                .AsNoTracking()
                .Include(product => product.Product_L)
                    .ThenInclude(localized => localized.Language)
                .FirstOrDefaultAsync(product =>
                    product.Id == productId);
        }

        public async Task<List<ProductPrice>> GetSalePricesAsync(int productId)
        {
            return await GetSalePricesQuery(DateTime.UtcNow)
                .AsNoTracking()
                .Where(price => price.ProductId == productId)
                .Include(price => price.ProductFeature)
                .Include(price => price.Branch)
                .Include(price => price.Currency)
                .OrderBy(price => price.Branch.Name)
                .ThenBy(price => price.ProductFeature!.ParticipantCount)
                .ThenBy(price => price.ProductFeature!.TotalLessonCount)
                .ThenBy(price => price.Id)
                .ToListAsync();
        }

        public async Task<List<Member>> SearchMembersAsync(string term,int page)
        {
            term = term?.Trim() ?? string.Empty;

            if (term.Length < 2 || term.Length > 100)
                return new List<Member>();

            page = Math.Clamp(page, 1, 100000);
            var escaped = term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            var pattern = $"%{escaped}%";

            return await _context.Member
                .AsNoTracking()
                .Where(member =>
                    member.Active &&
                    EF.Functions.ILike(
                        member.Name + " " + member.LastName,
                        pattern,
                        "\\"))
                .OrderBy(member => member.Name)
                .ThenBy(member => member.LastName)
                .ThenBy(member => member.Id)
                .Skip((page - 1) * 20)
                .Take(21)
                .ToListAsync();
        }

        public async Task<List<Member>> GetMembersByIdsAsync(List<int> ids)
        {
            var selectedIds = (ids ?? new List<int>())
                .Where(id => id > 0)
                .Distinct()
                .Take(100)
                .ToArray();

            return await _context.Member
                .AsNoTracking()
                .Where(member => selectedIds.Contains(member.Id))
                .OrderBy(member => member.Id)
                .ToListAsync();
        }

        public async Task<(MemberPackageSaleResult Result, int GroupId)> CreateSaleAsync(MemberPackageGroup draft)
        {
            if (draft.RequestId == Guid.Empty)
                return (MemberPackageSaleResult.RequestConflict, 0);

            if (draft.ProductId <= 0 || draft.ProductPriceId <= 0)
                return (MemberPackageSaleResult.PriceUnavailable, 0);

            if (draft.FeatureRevision < 0)
                return (MemberPackageSaleResult.FeatureChanged, 0);

            if (draft.MemberPackages == null || draft.MemberPackages.Count == 0 || draft.MemberPackages.Count > 100 || draft.MemberPackages.Any(item =>item == null || item.MemberId <= 0))
            {
                return (MemberPackageSaleResult.InvalidMembers, 0);
            }


            foreach (var item in draft.MemberPackages)
            {
                item.DiscountReason = string.IsNullOrWhiteSpace(item.DiscountReason) ? null : item.DiscountReason.Trim();
                var basis=item.SaleBaseAmount??item.SalePrice;var vat=item.VatPercentage??0m;
                if(!IsValidMoney(basis) || vat<0 || vat>100 || decimal.Round(vat,2)!=vat || item.GiftLessonCount<0 || item.GiftLessonCount>1000)return(MemberPackageSaleResult.InvalidAmount,0);
                item.SaleBaseAmount=basis;item.VatPercentage=vat;item.VatAmount=decimal.Round(basis*vat/100m,2,MidpointRounding.AwayFromZero);item.SalePrice=basis+item.VatAmount;
                if(!IsValidMoney(item.SalePrice))return(MemberPackageSaleResult.InvalidAmount,0);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var requestLock = BitConverter.ToInt64( draft.RequestId.ToByteArray(),0);
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({requestLock})");

            var validUser = await _context.User.AnyAsync(user =>user.Id == draft.CreatedByUserId && user.Active && user.UserRoleId == 1);

            if (!validUser)
                return (MemberPackageSaleResult.InvalidUser, 0);

            var previousSale = await _context.MemberPackageGroup
                .AsNoTracking()
                .Include(group => group.MemberPackages)
                .FirstOrDefaultAsync(group => group.RequestId == draft.RequestId);

            if (previousSale != null)
            {
                var sameRequest =
                    previousSale.CreatedByUserId == draft.CreatedByUserId &&
                    previousSale.ProductId == draft.ProductId &&
                    previousSale.ProductPriceId ==draft.ProductPriceId &&
                    previousSale.FeatureRevision == draft.FeatureRevision &&
                    GetMemberSignature(previousSale.MemberPackages) == GetMemberSignature(draft.MemberPackages);

                return sameRequest ? ( MemberPackageSaleResult.AlreadySaved, previousSale.Id) : (MemberPackageSaleResult.RequestConflict, 0);
            }

            var saleBranch=await _context.ProductPrice.Where(p=>p.Id==draft.ProductPriceId && p.ProductId==draft.ProductId).Select(p=>(int?)p.BranchId).SingleOrDefaultAsync();
            if(!saleBranch.HasValue)return(MemberPackageSaleResult.PriceUnavailable,0);
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Branch\" WHERE \"Id\"={saleBranch.Value} FOR SHARE");
            await _context.Database.ExecuteSqlRawAsync("SELECT 1 FROM \"Category\" ORDER BY \"Id\" FOR SHARE");
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Product\" WHERE \"Id\" = {draft.ProductId} FOR UPDATE");
            var source = await _context.ProductPrice
                .AsNoTracking()
                .Where(price =>
                    price.Id == draft.ProductPriceId &&
                    price.ProductId == draft.ProductId)
                .Select(price => new
                {
                    price.ProductFeatureId
                })
                .FirstOrDefaultAsync();

            if (source?.ProductFeatureId == null)
                return (MemberPackageSaleResult.PriceUnavailable, 0);

            var featureId = source.ProductFeatureId.Value;
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"ProductFeature\" WHERE \"Id\" = {featureId} FOR SHARE");
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"ProductPrice\" WHERE \"Id\" = {draft.ProductPriceId} FOR SHARE");
            var now = DateTime.UtcNow;
            var price = await GetSalePricesQuery(now)
                .AsNoTracking()
                .Include(item => item.Product)
                    .ThenInclude(product => product.Product_L)
                        .ThenInclude(localized => localized.Language)
                .Include(item => item.Product)
                    .ThenInclude(product => product.Category)
                        .ThenInclude(category => category.Category_L)
                            .ThenInclude(localized => localized.Language)
                .Include(item => item.ProductFeature)
                .Include(item => item.Branch)
                .Include(item => item.Currency)
                .Include(item => item.Campaign).ThenInclude(campaign => campaign.Campaign_L).ThenInclude(localized => localized.Language)
                .FirstOrDefaultAsync(item =>
                    item.Id == draft.ProductPriceId &&
                    item.ProductId == draft.ProductId);

            if (price == null)
                return (MemberPackageSaleResult.PriceUnavailable, 0);

            var feature = price.ProductFeature!;

            if (feature.Revision != draft.FeatureRevision)
                return (MemberPackageSaleResult.FeatureChanged, 0);

            if (feature.ParticipantCount < 1 ||
                feature.ParticipantCount > 100 ||
                feature.TotalLessonCount is null or <= 0 ||
                !feature.IsCancellable.HasValue ||
                feature.ProductHours is <= 0)
            {
                return (MemberPackageSaleResult.PriceUnavailable, 0);
            }

            var tariffCount = await GetSalePricesQuery(now).CountAsync(item =>
                    item.ProductId == price.ProductId &&
                    item.ProductFeatureId == price.ProductFeatureId &&
                    item.BranchId == price.BranchId &&
                    item.CurrencyId == price.CurrencyId);

            if (tariffCount != 1)
                return (MemberPackageSaleResult.AmbiguousPrice, 0);


            var memberIds = draft.MemberPackages.Select(item => item.MemberId).OrderBy(id => id).ToArray();

            if (memberIds.Length < 1 || memberIds.Length > feature.ParticipantCount || memberIds.Distinct().Count() != memberIds.Length)
            {
                return (MemberPackageSaleResult.MemberCountMismatch, 0);
            }

            if (draft.MemberPackages.Any(item => item.StartDate == default || (item.EndDate.HasValue && item.EndDate.Value < item.StartDate)))
            {
                return (MemberPackageSaleResult.InvalidDates, 0);
            }

            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Member\" WHERE \"Id\" = ANY({memberIds}) ORDER BY \"Id\" FOR SHARE");

            var members = await _context.Member.AsNoTracking().Where(member => memberIds.Contains(member.Id) && member.Active).ToDictionaryAsync(member => member.Id);

            if (members.Count != memberIds.Length)
                return (MemberPackageSaleResult.InvalidMembers, 0);

            if (!IsValidMoney(price.Price) || !IsValidMoney(price.NetPrice) || price.NetPrice > price.Price)
            {
                return (MemberPackageSaleResult.InvalidAmount, 0);
            }

            foreach (var item in draft.MemberPackages)
            {
                if (!IsValidMoney(item.SalePrice) || feature.TotalLessonCount.Value+item.GiftLessonCount>MemberPackageLedger.MaximumLessons)
                {
                    return (MemberPackageSaleResult.InvalidAmount, 0);
                }

                if (item.DiscountReason?.Length > 500)
                {
                    return (MemberPackageSaleResult.DiscountReasonRequired, 0);
                }


                var member = members[item.MemberId];
                item.MemberNameAtSale =$"{member.Name} {member.LastName}".Trim();
                item.OriginalLessonCount = feature.TotalLessonCount.Value+item.GiftLessonCount;
                item.CurrentPrice = item.SalePrice;
                item.TotalLessonCount = item.OriginalLessonCount;
                item.UsedLessonCount = 0;
            }

            var totalSalePrice = draft.MemberPackages.Sum(item => item.SalePrice);

            if (!IsValidMoney(totalSalePrice))
                return (MemberPackageSaleResult.InvalidAmount, 0);


            draft.ProductFeatureId = feature.Id;
            draft.BranchId = price.BranchId;
            draft.CurrencyId = price.CurrencyId;
            draft.SoldAt = now;
            draft.ProductName = price.Product.Product_L.FirstOrDefault(item => item.Language?.Code == "TR") ?.Name ?? $"Paket #{price.ProductId}";
            draft.CategoryName = price.Product.Category.Category_L.FirstOrDefault(item => item.Language?.Code == "TR") ?.Name ?? $"Kategori #{price.Product.CategoryId}";

            draft.BranchName = price.Branch.Name;
            draft.CurrencyCode = price.Currency.Code;
            draft.FeatureRevision = feature.Revision;
            draft.ParticipantCount = feature.ParticipantCount;
            draft.TotalLessonCount = feature.TotalLessonCount.Value;
            draft.LessonDurationMinutes = feature.ProductHours;
            draft.IsCancellable = feature.IsCancellable.Value;
            draft.CampaignNameAtSale = price.Campaign?.Campaign_L.FirstOrDefault(x => x.Language.Code == "TR")?.Name;
            draft.ReferencePricePerPerson = price.Price;
            draft.ReferenceNetPricePerPerson = price.NetPrice;
            draft.TotalSalePrice = totalSalePrice;
            

            await _context.MemberPackageGroup.AddAsync(draft);
            await _context.SaveChangesAsync();

            var actorName = await _context.User.Where(x => x.Id == draft.CreatedByUserId).Select(x => x.Name + " " + x.LastName).SingleAsync();
            foreach (var package in draft.MemberPackages)
                _context.MemberPackageMovement.Add(MemberPackageLedger.Initial(package, draft.CreatedByUserId, actorName, now));

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();


            return (MemberPackageSaleResult.Saved, draft.Id);
        }

        public async Task<List<DataAccessLayer.Models.MemberPackageVariantOption>> GetSaleVariantsAsync(int productId,int? memberId,int? branchId){var rows=await _context.MemberPackage.AsNoTracking().Where(p=>p.MemberPackageGroup.ProductId==productId&&(!memberId.HasValue||p.MemberId==memberId)&&(!branchId.HasValue||p.MemberPackageGroup.BranchId==branchId)).Select(p=>new{p.MemberPackageGroup.TotalLessonCount,p.MemberPackageGroup.ParticipantCount,p.MemberPackageGroup.IsCancellable}).Distinct().OrderBy(p=>p.ParticipantCount).ThenBy(p=>p.TotalLessonCount).ThenBy(p=>p.IsCancellable).ToListAsync();return rows.Select(p=>new DataAccessLayer.Models.MemberPackageVariantOption($"{p.TotalLessonCount}-{p.ParticipantCount}-{(p.IsCancellable?1:0)}",$"{p.TotalLessonCount} ders · {p.ParticipantCount} kişi · {(p.IsCancellable?"İptalli":"İptalsiz")}")).ToList();}
        public Task<List<string>> GetSaleCategoriesAsync(int? productId,int? memberId,int? branchId)=>_context.MemberPackage.AsNoTracking().Where(p=>(!productId.HasValue||p.MemberPackageGroup.ProductId==productId)&&(!memberId.HasValue||p.MemberId==memberId)&&(!branchId.HasValue||p.MemberPackageGroup.BranchId==branchId)).Select(p=>p.MemberPackageGroup.CategoryName).Distinct().OrderBy(n=>n).ToListAsync();
        public async Task<(List<MemberPackageGroup> Items,int TotalCount,int PageNumber,Dictionary<string,decimal> Balances)> GetSalesAsync(int? productId,int? memberId,int? groupId,int page,int? branchId=null,DataAccessLayer.Models.MemberPackageSalesFilter? filter=null){
        filter??=new();var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
        var q=_context.MemberPackage.AsNoTracking().Where(p=>(!productId.HasValue||p.MemberPackageGroup.ProductId==productId)&&(!memberId.HasValue||p.MemberId==memberId)&&(!groupId.HasValue||p.MemberPackageGroupId==groupId)&&(!branchId.HasValue||p.MemberPackageGroup.BranchId==branchId));
        if(!filter.ShowInactive)q=q.Where(p=>p.State==0 && p.UsedLessonCount<p.TotalLessonCount && (!p.EndDate.HasValue||p.EndDate>=today));
        if(!string.IsNullOrEmpty(filter.Variant)){var parts=filter.Variant.Split('-');if(parts.Length!=3||!int.TryParse(parts[0],out var lc)||!int.TryParse(parts[1],out var pc)||!int.TryParse(parts[2],out var cancel)||lc<1||pc<1||cancel is <0 or >1)throw new ArgumentException("Paket seçeneği geçersiz.");q=q.Where(p=>p.MemberPackageGroup.TotalLessonCount==lc&&p.MemberPackageGroup.ParticipantCount==pc&&p.MemberPackageGroup.IsCancellable==(cancel==1));}
        if(!string.IsNullOrEmpty(filter.Category))q=q.Where(p=>p.MemberPackageGroup.CategoryName==filter.Category);
        if(!string.IsNullOrWhiteSpace(filter.Search)){var term=filter.Search.Trim();q=q.Where(p=>EF.Functions.ILike(p.MemberNameAtSale,"%"+term+"%")||EF.Functions.ILike(p.MemberPackageGroup.ProductName,"%"+term+"%"));}
        if(filter.From.HasValue)q=q.Where(p=>p.StartDate>=filter.From);if(filter.To.HasValue)q=q.Where(p=>p.StartDate<=filter.To);
        var balanceRows=await q.Include(p=>p.Movements.OrderByDescending(m=>m.Revision).Take(1)).Include(p=>p.MemberPackageGroup).ToListAsync();
        var balances=balanceRows.GroupBy(p=>p.MemberPackageGroup.CurrencyCode).ToDictionary(g=>g.Key,g=>g.Sum(p=>EntityLayer.Rules.MemberPackageLedger.Project(p,p.Movements.OrderByDescending(m=>m.Revision).FirstOrDefault()).RemainingAmount));
        var count=await q.CountAsync();page=Math.Clamp(page,1,Math.Max(1,(int)Math.Ceiling(count/10d)));var ids=await q.OrderByDescending(p=>p.MemberPackageGroup.SoldAt).ThenByDescending(p=>p.Id).Skip((page-1)*10).Take(10).Select(p=>p.Id).ToListAsync();
        var groups=await _context.MemberPackageGroup.AsNoTracking().Where(g=>g.MemberPackages.Any(p=>ids.Contains(p.Id))).OrderByDescending(g=>g.SoldAt).ThenByDescending(g=>g.Id).Include(g=>g.MemberPackages.Where(p=>ids.Contains(p.Id))).ThenInclude(p=>p.Movements.OrderByDescending(m=>m.Revision).Take(1)).Include(g=>g.TeacherAssignments).Include(g=>g.ProductPrice).ThenInclude(p=>p.Campaign).ThenInclude(c=>c.Campaign_L).ThenInclude(l=>l.Language).AsSplitQuery().ToListAsync();return(groups,count,page,balances);}

        private static bool IsValidMoney(decimal amount)
        {
            return amount >= 0 && amount <= MaximumMoney && decimal.Round(amount, 2) == amount;
        }

        private static string GetMemberSignature(IEnumerable<MemberPackage> members)
        {
            return JsonSerializer.Serialize(
                members.OrderBy(item => item.MemberId).Select(item => new
                    {
                        item.MemberId,
                        SalePrice=item.SalePrice.ToString("G29",System.Globalization.CultureInfo.InvariantCulture),SaleBaseAmount=item.SaleBaseAmount?.ToString("G29",System.Globalization.CultureInfo.InvariantCulture),VatPercentage=item.VatPercentage?.ToString("G29",System.Globalization.CultureInfo.InvariantCulture),item.GiftLessonCount,
                        item.DiscountReason,
                        item.StartDate,
                        item.EndDate
                    }));
        }
    }
}
