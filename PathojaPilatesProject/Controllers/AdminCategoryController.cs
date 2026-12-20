using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Category.Admin;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PathojaPilatesProject.Models.Admin.Category;
using PathojaPilatesProject.Models.Admin.Common;
namespace PathojaPilatesProject.Controllers;
[Authorize(Roles="Admin")]
public class AdminCategoryController:Controller
{
    private readonly ICategoryAdminService _service;private readonly IBranchService _branches;private readonly ILogger<AdminCategoryController> _logger;
    public AdminCategoryController(ICategoryAdminService service,IBranchService branches,ILogger<AdminCategoryController> logger){_service=service;_branches=branches;_logger=logger;}
    [HttpGet]
    public async Task<IActionResult> Index(string? search,int? branchId,string status="all",int page=1){
        if(!ModelState.IsValid || branchId is <=0 || search?.Length>100 || status is not("all" or "active" or "inactive"))return BadRequest();
        var branches=await BranchOptions();if(branchId.HasValue && !branches.Any(b=>b.Value==branchId.ToString()))return BadRequest();
        bool? active=status=="all"?null:status=="active";var result=await _service.GetPageAsync(search,branchId,active,page);
        var vm=new CategoryAdminListVM{Search=search,BranchId=branchId,Status=status,Items=result.Items,Branches=branches,Pagination=new AdminPaginationVM{Controller="AdminCategory",ItemLabel="kategori",PageNumber=result.PageNumber,PageSize=10,TotalCount=result.TotalCount,Filters=new(){["search"]=search,["branchId"]=branchId?.ToString(),["status"]=status}}};
        if(Request.Headers["X-Requested-With"]=="XMLHttpRequest")return PartialView("_PartialCategoryList",vm);
        return View(vm);
    }
    [HttpGet]public async Task<IActionResult> Create()=>PartialView("_PartialEditCategory",await EditModel(new CategoryEditDto()));
    [HttpGet]public async Task<IActionResult> Edit(int id){if(!ModelState.IsValid || id<=0)return BadRequest();var dto=await _service.GetForEditAsync(id);return dto==null?NotFound():PartialView("_PartialEditCategory",await EditModel(dto));}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(CategoryAdminEditVM model){
        if(ModelState.IsValid){try{var created=model.Category.Id==0;await _service.SaveAsync(model.Category);TempData["SuccessMessage"]=created?"Kategori oluşturuldu.":"Kategori güncellendi.";return Json(new{success=true});}
            catch(ValidationException e){foreach(var error in e.Errors)ModelState.AddModelError(string.IsNullOrEmpty(error.PropertyName)?"":"Category."+error.PropertyName,error.ErrorMessage);}
            catch(Exception e){_logger.LogError(e,"Kategori kaydedilemedi. {Id}",model.Category.Id);ModelState.AddModelError("","Kategori kaydedilemedi. Lütfen yeniden deneyiniz.");}}
        var vm=await EditModel(model.Category);Response.StatusCode=422;return PartialView("_PartialEditCategory",vm);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id,string version){
        if(!ModelState.IsValid || id<=0 || string.IsNullOrWhiteSpace(version))return BadRequest(new{message="Geçersiz kategori bilgisi."});
        var dto=await _service.GetForEditAsync(id);if(dto==null)return NotFound();dto.Version=version;dto.Active=false;
        try{await _service.SaveAsync(dto);TempData["SuccessMessage"]="Kategori pasife alındı.";return Json(new{success=true});}
        catch(ValidationException e){return Conflict(new{message=e.Errors.First().ErrorMessage});}
        catch(Exception e){_logger.LogError(e,"Kategori pasife alınamadı. {Id}",id);return StatusCode(500,new{message="İşlem tamamlanamadı. Lütfen yeniden deneyiniz."});}
    }
    private async Task<List<SelectListItem>> BranchOptions()=>(await _branches.GetActiveBranchesAsync()).OrderBy(b=>b.Name).Select(b=>new SelectListItem(b.Name,b.Id.ToString())).ToList();
    private async Task<CategoryAdminEditVM> EditModel(CategoryEditDto dto){
        if(dto.Id>0){var actual=await _service.GetForEditAsync(dto.Id);if(actual!=null){
            dto.HasSales=actual.HasSales;dto.LockedBranchIds=actual.LockedBranchIds;
            if(dto.HasSales){dto.ParentCategoryId=actual.ParentCategoryId;dto.BranchIds=dto.BranchIds.Union(actual.LockedBranchIds).ToList();
                Restore("Category.ParentCategoryId");
                Restore("Category.BranchIds");
            }
        }}
        return new(){Category=dto,Branches=await BranchOptions(),Parents=(await _service.GetParentOptionsAsync(dto.Id==0?null:dto.Id)).Select(c=>new SelectListItem(c.Text,c.Id.ToString())).ToList()};
    }
    private void Restore(string field){
        if(!ModelState.TryGetValue(field,out var state))return;
        var errors=state.Errors.Select(e=>e.ErrorMessage).ToList();ModelState.Remove(field);
        foreach(var error in errors)ModelState.AddModelError(field,error);
    }
}
