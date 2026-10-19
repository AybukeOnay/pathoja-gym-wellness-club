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
    public class EfCampaignRepository : GenericRepository<Campaign>, ICampaignDal
    {
        public EfCampaignRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<bool> DeactivateCampaignAsync(int id)
        {
            await using var transaction =await _context.Database.BeginTransactionAsync();
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Campaign\" WHERE \"Id\" = {id} FOR UPDATE");
            var campaign = await _context.Campaign.FirstOrDefaultAsync(item => item.Id == id);

            if (campaign == null)
                return false;

            campaign.Active = false;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

        public async Task<(List<Campaign> items, int totalCount, int pageNumber)> GetAdminCampaignsPageAsync(string? search, string status, DateTime now, int pageNumber, int pageSize)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = _context.Campaign.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var escaped = search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
                var pattern = "%" + escaped + "%";
                query = query.Where(campaign => campaign.Campaign_L.Any(localized => localized.Language.Code == "TR" && EF.Functions.ILike(localized.Name, pattern, "\\")));
            }

            query = status switch
            {
                "current" => query.Where(campaign => campaign.Active && campaign.CampaignStartTime <= now &&
                    (!campaign.CampaignEndTime.HasValue ||
                     campaign.CampaignEndTime.Value > now)),
                "scheduled" => query.Where(campaign => campaign.Active && campaign.CampaignStartTime > now),
                "expired" => query.Where(campaign => campaign.Active && campaign.CampaignEndTime.HasValue && campaign.CampaignEndTime.Value <= now),
                "inactive" => query.Where(campaign => !campaign.Active),
                _ => query
            };

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            pageNumber = Math.Clamp(pageNumber, 1, totalPages);
            var items = await query
                .OrderByDescending(campaign => campaign.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Include(campaign => campaign.Currency)
                .Include(campaign => campaign.Campaign_L)
                    .ThenInclude(localized => localized.Language)
                .AsSplitQuery()
                .ToListAsync();

            return (items, totalCount, pageNumber);
        }

        public async Task<List<Campaign>> GetAvailableForPriceAsync(DateTime now)
        {
            return await _context.Campaign
                 .AsNoTracking()
                 .Where(campaign =>
                     campaign.Active &&
                     campaign.Currency.Active &&
                     campaign.CampaignStartTime <= now &&
                     (!campaign.CampaignEndTime.HasValue ||
                      campaign.CampaignEndTime.Value > now) &&
                      campaign.Campaign_L.Any(localized => localized.Language.Code == "TR" && localized.Name.Trim() != ""))
                 .Include(campaign => campaign.Campaign_L)
                     .ThenInclude(localized => localized.Language)
                 .OrderBy(campaign => campaign.Id)
                 .ToListAsync();
        }
    }
}
