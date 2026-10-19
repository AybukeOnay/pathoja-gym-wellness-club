using BusinessLayer.DTOs.Campaign.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PathojaPilatesProject.Models.Admin.Campaign
{
    public class CampaignCreateVM
    {
        public CampaignCreateDto Campaign { get; set; } = new();
        public List<SelectListItem> Currencies { get; set; } = new();
    }
}
