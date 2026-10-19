using BusinessLayer.DTOs.Campaign.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Abstract
{
    public interface ICampaignService
    {
        Task<CampaignListPageDto> GetAdminCampaignListAsync(string? search, string status, int page = 1);
        Task<List<CampaignCurrencyDto>> GetCurrenciesAsync();
        Task CreateCampaignAsync(CampaignCreateDto dto);
        Task DeactivateCampaignAsync(int id);
    }
}
