namespace PathojaPilatesProject.Models.Admin.Common
{
    public class AdminPaginationVM
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }
        public string ItemLabel { get; set; } = "kayıt";
        public string Controller { get; set; } = string.Empty;
        public string Action { get; set; } = "Index";
        public Dictionary<string, string?> Filters { get; set; } = new();
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
        public int FirstItem => TotalCount == 0 ? 0 : (PageNumber - 1) * PageSize + 1;
        public int LastItem => Math.Min(PageNumber * PageSize, TotalCount);
    }
}
