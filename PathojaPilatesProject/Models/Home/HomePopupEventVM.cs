namespace PathojaPilatesProject.Models.Home
{
    public class HomePopupEventVM
    {
        public bool IsActive { get; set; }
        public string? ImageUrl { get; set; }
        public string ImageAlt { get; set; } = "Pathoja Kasım İndirim";
        public DateTime ExpireDate { get; set; }
    }
}
