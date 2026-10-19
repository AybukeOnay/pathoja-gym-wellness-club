using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public interface ICampaignDal : IGenericDal<Campaign>
    {
        Task<List<Campaign>> GetAvailableForPriceAsync(DateTime now);
        Task<(List<Campaign> items, int totalCount, int pageNumber)> GetAdminCampaignsPageAsync(string? search, string status, DateTime now, int pageNumber, int pageSize);
        Task<bool> DeactivateCampaignAsync(int id);
    }
}
