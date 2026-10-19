using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Product.Admin
{
    public class ProductListDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public bool Active { get; set; }
        public bool IsSubProduct { get; set; }

        public List<ProductFeatureSummaryDto> Features { get; set; } = new();
    }
}
