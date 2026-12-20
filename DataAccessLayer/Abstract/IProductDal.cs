using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public interface IProductDal : IGenericDal<Product>
    {
        Task<List<Product>> GetProductsForCategoryWithLangAsync(int categoryId, int languageId);
        Task<(List<Product> items, int totalCount, int pageNumber)> GetAdminProductsPageAsync(int? categoryId, bool? active, int pageNumber, int pageSize, int? branchId = null);
        Task<Product?> GetProductForUpdateAsync(int id);
        Task<bool> CreateProductForBranchAsync(Product product, int branchId);
        Task<bool> HasSalesAsync(int productId);
    }
}
