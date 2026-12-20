using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using DataAccessLayer.Repositories;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Concrete.EntityFramework
{
    public class EfProductPriceRepository : GenericRepository<ProductPrice>, IProductPriceDal
    {
        public EfProductPriceRepository(AppDbContext context) : base(context)
        {

        }

        public async  Task<ProductPriceSaveResult> CreateNextPriceAsync(ProductPrice price, Campaign? campaign)
        {
            await using var transaction =await _context.Database.BeginTransactionAsync();
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Product\" WHERE \"Id\" = {price.ProductId} FOR UPDATE");
            var validProduct = await _context.Product.AnyAsync(product =>
                product.Id == price.ProductId &&
                product.Active &&
                product.Category.Active &&
                !product.Category.SubCategories.Any() &&
                product.ProductFeatures.Any(feature =>
                    feature.Id == price.ProductFeatureId &&
                    feature.Active));

            var validBranch = await _context.Branch.AnyAsync(branch => branch.Id == price.BranchId && branch.Active &&
                branch.CategoryBranches.Any(relation => relation.Active && _context.Product.Any(product => product.Id == price.ProductId && product.CategoryId == relation.CategoryId)));
            var validCurrency = await _context.Currency.AnyAsync(currency => currency.Id == price.CurrencyId && currency.Active);

            if (!validProduct || !validBranch || !validCurrency)
                return ProductPriceSaveResult.InvalidSelection;

            if (price.CampaignId != campaign?.Id)
                return ProductPriceSaveResult.CampaignChanged;

            if (campaign != null)
            {
                await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Campaign\" WHERE \"Id\" = {campaign.Id} FOR SHARE");
                var currentCampaign = await _context.Campaign.AsNoTracking().FirstOrDefaultAsync(item => item.Id == campaign.Id);

                if (currentCampaign == null ||
                    !currentCampaign.Active ||
                    currentCampaign.CurrencyId != price.CurrencyId ||
                    currentCampaign.Price != campaign.Price ||
                    currentCampaign.Discount != campaign.Discount ||
                    currentCampaign.CampaignStartTime != campaign.CampaignStartTime ||
                    currentCampaign.CampaignEndTime != campaign.CampaignEndTime)
                {
                    return ProductPriceSaveResult.CampaignChanged;
                }
            }

            var now = DateTime.UtcNow;

            if (campaign != null &&
                (campaign.CampaignStartTime > now ||
                 (campaign.CampaignEndTime.HasValue &&
                  campaign.CampaignEndTime.Value <= now)))
            {
                return ProductPriceSaveResult.CampaignChanged;
            }

            var sameTariff = _context.ProductPrice.Where(existing =>
                existing.ProductId == price.ProductId &&
                existing.BranchId == price.BranchId &&
                existing.CurrencyId == price.CurrencyId &&
                existing.TeacherId == price.TeacherId);

            var unmatchedLegacyPrice = await sameTariff.AnyAsync(existing =>
                existing.Active &&
                existing.ProductFeatureId == null &&
                (!existing.PackagePriceEndDate.HasValue ||
                 existing.PackagePriceEndDate.Value > now));

            if (unmatchedLegacyPrice)
                return ProductPriceSaveResult.UnmatchedLegacyPrice;

            var existingPrices = await sameTariff
                .Where(existing =>
                    existing.ProductFeatureId == price.ProductFeatureId &&
                    existing.Active &&
                    (!existing.PackagePriceEndDate.HasValue ||
                     existing.PackagePriceEndDate.Value > now))
                .ToListAsync();

            var currentPrices = existingPrices
                .Where(existing => existing.PackagePriceStartDate <= now)
                .ToList();

            var futurePrices = existingPrices
                .Where(existing => existing.PackagePriceStartDate > now)
                .ToList();

            if (currentPrices.Count > 1 ||
                futurePrices.Any(existing =>
                    existing.CampaignId.HasValue ||
                    existing.Price != existing.NetPrice))
            {
                return ProductPriceSaveResult.ConflictingPricePeriod;
            }

            var previousPrice = currentPrices.SingleOrDefault();
            var newEndDate = campaign?.CampaignEndTime;

            if (previousPrice != null &&
                previousPrice.Price == price.Price &&
                previousPrice.NetPrice == price.NetPrice &&
                previousPrice.CampaignId == price.CampaignId &&
                previousPrice.PackagePriceEndDate == newEndDate)
            {
                return ProductPriceSaveResult.UnchangedPrice;
            }

            if (previousPrice != null)
            {
                previousPrice.PackagePriceEndDate = now;
                previousPrice.Active = false;
            }

            foreach (var futurePrice in futurePrices)
            {
                futurePrice.Active = false;
            }

            price.PackagePriceStartDate = now;
            price.PackagePriceEndDate = newEndDate;
            price.Active = true;

            await _context.ProductPrice.AddAsync(price);

            if (newEndDate.HasValue)
            {
                await _context.ProductPrice.AddAsync(new ProductPrice
                {
                    ProductId = price.ProductId,
                    ProductFeatureId = price.ProductFeatureId,
                    ProductOptionId = null,
                    TeacherId = price.TeacherId,

                    BranchId = price.BranchId,
                    CurrencyId = price.CurrencyId,
                    CampaignId = null,

                    Price = price.Price,
                    NetPrice = price.Price,

                    PackagePriceStartDate = newEndDate.Value,
                    PackagePriceEndDate = null,
                    Active = true
                });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ProductPriceSaveResult.Saved;
        }

        public async Task<(List<ProductPrice> items, int totalCount, int pageNumber)> GetAdminPricesPageAsync(int productId, int pageNumber, int pageSize, int? branchId = null, int? featureId = null, bool showInactive = false, DateOnly? date = null)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = _context.ProductPrice.AsNoTracking().Where(price => price.ProductId == productId);
            if (branchId.HasValue)
                query = query.Where(price => price.BranchId == branchId.Value);
            if(featureId.HasValue) query=query.Where(p=>p.ProductFeatureId==(featureId==0 ? null : featureId));
            var now=DateTime.UtcNow;
            if(!showInactive)query=query.Where(p=>p.Active && (!p.PackagePriceEndDate.HasValue || p.PackagePriceEndDate>now));
            if(date.HasValue){var zone=TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");var from=TimeZoneInfo.ConvertTimeToUtc(date.Value.ToDateTime(TimeOnly.MinValue),zone);var to=from.AddDays(1);query=query.Where(p=>p.PackagePriceStartDate<to && (!p.PackagePriceEndDate.HasValue||p.PackagePriceEndDate>from));}
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            pageNumber = Math.Clamp(pageNumber, 1, totalPages);
           
            var items = await query
                .OrderByDescending(price => price.PackagePriceStartDate)
                .ThenByDescending(price => price.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Include(price => price.ProductFeature)
                .Include(price => price.Branch)
                .Include(price => price.Currency)
                .Include(price => price.Teacher)
                    .ThenInclude(teacher => teacher.User)
                .Include(price => price.Campaign)
                        .ThenInclude(campaign => campaign.Campaign_L)
                            .ThenInclude(localized => localized.Language)
                .ToListAsync();

            return (items, totalCount, pageNumber);
        }

        public Task<List<ProductPrice>> GetCurrentPricesAsync(int productId, int? branchId)
        {
            var now = DateTime.UtcNow;
            return _context.ProductPrice.AsNoTracking().Where(p => p.ProductId == productId && p.Active &&
                (!branchId.HasValue || p.BranchId == branchId) && p.TeacherId == null &&
                p.PackagePriceStartDate <= now && (!p.PackagePriceEndDate.HasValue || p.PackagePriceEndDate > now))
                .Include(p => p.Currency).Include(p => p.Branch).OrderBy(p => p.Branch.Name).ThenBy(p => p.Id).ToListAsync();
        }
        public async Task<Product?> GetProductForPriceListAsync(int productId)
        {
            return await _context.Product
                   .AsNoTracking()
                   .Include(product => product.Product_L)
                       .ThenInclude(localized => localized.Language)
                   .Include(product => product.Category)
                       .ThenInclude(category => category.Category_L)
                           .ThenInclude(localized => localized.Language)
                   .Include(product => product.Category)
                       .ThenInclude(category => category.SubCategories)
                   .Include(product => product.ProductFeatures)
                   .AsSplitQuery()
                   .FirstOrDefaultAsync(product => product.Id == productId);
        }

        public async Task<List<Branch>> GetBranchesForPriceAsync(int categoryId)
        {
            return await _context.Branch
                .AsNoTracking()
                .Where(branch =>
                    branch.Active &&
                    branch.CategoryBranches.Any(relation =>
                        relation.Active &&
                        relation.CategoryId == categoryId))
                .OrderBy(branch => branch.Name)
                .ThenBy(branch => branch.Id)
                .ToListAsync();
        }
    }
}
