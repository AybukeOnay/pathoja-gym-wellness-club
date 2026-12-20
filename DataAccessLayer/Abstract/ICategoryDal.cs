using EntityLayer.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Abstract
{
    public partial interface ICategoryDal : IGenericDal<Category>
    {
        Task<List<Category>> GetCategoriesWithLanguagesAsync();
        IQueryable<Category> QueryForCategoryCards();
        Task<List<Category>> GetActiveCategoriesForNavbarAsync();
        Task<bool> HasSubCategoriesAsync(int categoryId);
    }
}
