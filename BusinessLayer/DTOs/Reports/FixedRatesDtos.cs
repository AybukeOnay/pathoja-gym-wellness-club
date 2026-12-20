namespace BusinessLayer.DTOs.Reports;
public class FixedRateCreateDto
{
    public Guid RequestId { get; set; }=Guid.NewGuid();
    public int CategoryId { get; set; }
    public int ParticipantCount { get; set; }=1;
    public int CurrencyId { get; set; }
    public decimal? Amount { get; set; }
    public DateOnly? StartDate { get; set; }
}
public record FixedRateOption(int Id,string Text,int? ParentId=null);
public record FixedRateRow(int Id,string Category,int Capacity,string Currency,decimal Amount,DateOnly Start,DateOnly? End){public int CategoryId {get;init;}};
public class FixedRatesPageDto
{
    public List<FixedRateOption> Categories {get;set;}=new();
    public List<FixedRateOption> Currencies {get;set;}=new();
    public List<FixedRateRow> Items {get;set;}=new();
    public int TotalCount {get;set;} public int Page {get;set;}=1;
    public bool LockContext {get;set;}
    public int? Tab {get;set;} public int? CategoryId {get;set;} public int? Capacity {get;set;} public DateOnly? Date {get;set;} public string Status {get;set;}="active";public string? ReturnUrl {get;set;} public bool History {get;set;} public bool ShowInactive {get;set;} public string? Currency {get;set;}
    public List<FixedRateOption> FilterCategories {get;set;}=new();
    public List<FixedRateOption> Tabs {get;set;}=new();
    public FixedRateCreateDto Rate {get;set;}=new();
}

