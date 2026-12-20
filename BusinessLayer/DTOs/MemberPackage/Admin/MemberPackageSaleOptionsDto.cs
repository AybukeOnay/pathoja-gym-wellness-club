using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.MemberPackage.Admin
{
    public class MemberPackageSaleOptionsDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;

        public List<MemberPackagePriceOptionDto> Prices { get; set; } = new();
    }
}
