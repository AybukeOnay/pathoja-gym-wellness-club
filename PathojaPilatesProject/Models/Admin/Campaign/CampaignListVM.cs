using BusinessLayer.DTOs.Campaign.Admin;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.Admin.Campaign
{
    public class CampaignListVM
    {
        public string? Search { get; set; }
        public string Status { get; set; } = "all";
        public List<CampaignListDto> Items { get; set; } = new();
        public AdminPaginationVM Pagination { get; set; } = new();
    }
}
