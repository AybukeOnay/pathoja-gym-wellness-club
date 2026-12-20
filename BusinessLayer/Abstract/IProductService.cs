using BusinessLayer.DTOs.Product;
using BusinessLayer.DTOs.Product.Admin;
using BusinessLayer.DTOs.ProductPrice.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Abstract
{
    public interface IProductService
    {
        Task<List<ProductInfoDto>> GetProductsForCategoryAsync(int categoryId,int languageId);
        Task<ProductListPageDto> GetAdminProductListAsync(int? categoryId, bool? active, int page = 1, int? branchId = null);
        Task DeactivateProductAsync(int id);
        Task CreateProductAsync(ProductCreateDto dto);
        Task<ProductUpdateDto?> GetProductForUpdateAsync(int id);
        Task UpdateProductAsync(ProductUpdateDto dto);
    }
}
