using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.DTOs.Product.Admin
{
    public class ProductCreateDto
    {
        public int BranchId { get; set; }
        public int CategoryId { get; set; }

        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public List<ProductFeatureCreateDto> Features { get; set; } = new();
    }
}
