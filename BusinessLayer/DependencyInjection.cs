using BusinessLayer.Abstract;
using BusinessLayer.Concrete;
using CoreLayer.Utilities.Mail;
using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.EntityFramework;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddBusinessLayerDependencies(this IServiceCollection services)
        {
            services.AddScoped<ITeacherService, TeacherManager>();
            services.AddScoped<ICategoryService, CategoryManager>();
            services.AddScoped<ICategoryAdminService, CategoryAdminManager>();
            services.AddScoped<IReportService, ReportManager>();
            services.AddScoped<IBranchService, BranchManager>();
            services.AddScoped<IUserService, UserManager>();
            services.AddScoped<IProductService, ProductManager>();
            services.AddScoped<IContactService, ContactManager>();
            services.AddScoped<IMemberService, MemberManager>();
            services.AddScoped<IProductPriceService, ProductPriceManager>();
            services.AddScoped<ILessonService, LessonManager>();
            services.AddScoped<ICampaignService, CampaignManager>();
            services.AddScoped<ILessonGroupService, LessonGroupManager>();
            services.AddScoped<ICategoryBranchService, CategoryBranchManager>();
            services.AddScoped<IMemberPackageService, MemberPackageManager>();
            services.AddScoped<IMemberPackageAdjustmentService, MemberPackageAdjustmentManager>();
            services.AddScoped<ILowLessonService, LowLessonManager>();
            return services;
        }
    }
}
