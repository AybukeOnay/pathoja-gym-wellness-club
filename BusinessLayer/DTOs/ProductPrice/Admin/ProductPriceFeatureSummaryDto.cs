namespace BusinessLayer.DTOs.ProductPrice.Admin;
public class ProductPriceFeatureSummaryDto
{
    public int Id { get; set; }
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public List<ProductPriceListDto> History { get; set; } = new();
    public string Name { get; set; } = "";
    public List<string> Tariffs { get; set; } = new();
}
