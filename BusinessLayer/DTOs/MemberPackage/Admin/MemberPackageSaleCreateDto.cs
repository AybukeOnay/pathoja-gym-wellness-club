using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.MemberPackage.Admin
{
    public class MemberPackageSaleCreateDto
    {
        public Guid RequestId { get; set; }

        public int ProductId { get; set; }
        public int ProductPriceId { get; set; }
        public int FeatureRevision { get; set; }

        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }

        public List<MemberPackageSaleMemberDto> Members { get; set; } = new();
    }
}
