using BusinessLayer.DTOs.ProductPrice.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Abstract
{
    public interface IProductPriceService
    {
        Task<ProductPriceListPageDto?> GetAdminPriceListAsync(int productId, int page = 1, int? branchId = null, int? featureId = null, bool showInactive = false, DateOnly? date = null);
        Task<ProductPriceCreateOptionsDto?> GetCreateOptionsAsync(int productId);
        Task CreatePriceAsync(ProductPriceCreateDto dto);
    }
}
