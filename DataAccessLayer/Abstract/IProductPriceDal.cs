using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public enum ProductPriceSaveResult
    {
        Saved,
        InvalidSelection,
        CampaignChanged,
        UnmatchedLegacyPrice,
        ConflictingPricePeriod,
        UnchangedPrice
    }

    public interface IProductPriceDal : IGenericDal<ProductPrice>
    {
        Task<List<ProductPrice>> GetCurrentPricesAsync(int productId, int? branchId);
        Task<Product?> GetProductForPriceListAsync(int productId);
        Task<(List<ProductPrice> items, int totalCount, int pageNumber)> GetAdminPricesPageAsync(int productId, int pageNumber, int pageSize, int? branchId = null, int? featureId = null, bool showInactive = false, DateOnly? date = null);
        Task<ProductPriceSaveResult> CreateNextPriceAsync(ProductPrice price, Campaign? campaign);
        Task<List<Branch>> GetBranchesForPriceAsync(int categoryId);
    }
}
