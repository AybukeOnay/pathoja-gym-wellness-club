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
        Task<Product?> GetProductForPriceListAsync(int productId);
        Task<(List<ProductPrice> items, int totalCount, int pageNumber)> GetAdminPricesPageAsync(int productId, int pageNumber, int pageSize);
        Task<ProductPriceSaveResult> CreateNextPriceAsync(ProductPrice price, Campaign? campaign);
    }
}
