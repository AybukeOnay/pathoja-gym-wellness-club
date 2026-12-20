using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.MemberPackage.Admin
{
    public class MemberPackageSalesPageDto
    {
        public List<MemberPackageSaleListDto> Items { get; set; } = new();
        public Dictionary<string,decimal> Balances {get;set;}=new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
    }
}
