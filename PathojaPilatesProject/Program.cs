using BusinessLayer.Mapping;
using DataAccessLayer;
using BusinessLayer;
using DataAccessLayer.Concrete.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation.AspNetCore;
using BusinessLayer.ValidationRules.Teacher;
using PathojaPilatesProject.ValidationRules.Teacher;
using PathojaPilatesProject.ValidationRules.User;
using Microsoft.AspNetCore.Authentication.Cookies;
using CoreLayer.Utilities.Mail;
using PathojaPilatesProject.Services.Mail;
using PathojaPilatesProject.ValidationRules.Contact;
using PathojaPilatesProject.Services.Excel;


var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllersWithViews(options=>options.Filters.Add(new PathojaPilatesProject.Filters.ListReturnFilter()));
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDataAccessDependencies();
builder.Services.AddBusinessLayerDependencies();
builder.Services.AddAutoMapper(typeof(BusinessLayer.Mapping.MappingProfile),
                               typeof(PathojaPilatesProject.Mapping.UiMappingProfile)); //Assembly => Tüm Profile sınıflarını yükler.
builder.Services.AddControllersWithViews()
    .AddFluentValidation(fv =>
    {
        fv.RegisterValidatorsFromAssemblyContaining<TeacherAddDtoValidator>();
        fv.RegisterValidatorsFromAssemblyContaining<TeacherAddVMValidator>();
        fv.RegisterValidatorsFromAssemblyContaining<TeacherUpdateDtoValidator>();
        fv.RegisterValidatorsFromAssemblyContaining<TeacherUpdateVMValidator>();
        fv.RegisterValidatorsFromAssemblyContaining<SignUpVMValidator>();
        fv.RegisterValidatorsFromAssemblyContaining<ContactPageVMValidator>();
        fv.DisableDataAnnotationsValidation = true; // ⚡ DataAnnotations ile çakışmayı engeller
    });

builder.Services.Configure<MailSettings>(
    builder.Configuration.GetSection("MailSettings"));

builder.Services.AddScoped<IMailService, SmtpMailService>();
builder.Services.AddScoped<IMemberExcelService, MemberExcelService>();
builder.Services.AddScoped<PathojaPilatesProject.Filters.ActiveTeacherFilter>();
builder.Services.AddScoped<PathojaPilatesProject.Filters.MemberTeacherAccessFilter>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opt =>
    {
        opt.LoginPath = "/Login/Login";          
        opt.AccessDeniedPath = "/Login/Denied"; 
        opt.Cookie.HttpOnly = true;
        opt.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        opt.SlidingExpiration = true;
        opt.ExpireTimeSpan = TimeSpan.FromDays(14);
    });

builder.Services.AddMemoryCache();


builder.Services.AddScoped<CoreLayer.Utilities.Sms.ISmsService, PathojaPilatesProject.Services.Sms.UnconfiguredSmsService>();
builder.Services.AddScoped<PathojaPilatesProject.Services.Notifications.LessonNotificationDelivery>();
builder.Services.AddHostedService<PathojaPilatesProject.Services.Notifications.LessonNotificationWorker>();

var app = builder.Build();


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Hata/SunucuHatasi");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/404");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
