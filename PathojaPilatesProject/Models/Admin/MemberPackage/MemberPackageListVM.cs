using BusinessLayer.DTOs.MemberPackage.Admin;
using PathojaPilatesProject.Models.Admin.Common;

namespace PathojaPilatesProject.Models.Admin.MemberPackage
{
    public class MemberPackageListVM
    {
        public List<DataAccessLayer.Models.MemberPackageVariantOption> Variants {get;set;}=new();
        public Dictionary<string,decimal> Balances {get;set;}=new();
        public int? GroupId {get;set;}public List<string> Categories {get;set;}=new();public DataAccessLayer.Models.MemberPackageSalesFilter Filter {get;set;}=new();
        public int? BranchId { get; set; }
        public int? ProductId { get; set; }
        public int? MemberId { get; set; }

        public List<MemberPackageSaleListDto> Items { get; set; } = new();
        public AdminPaginationVM Pagination { get; set; } = new();
    }
}
