using BusinessLayer.Abstract;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PathojaPilatesProject.Models.Admin.Common;
using PathojaPilatesProject.Models.Admin.MemberPackage;
using System.Security.Claims;

namespace PathojaPilatesProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MemberPackageController : Controller
    {
        private readonly IMemberPackageService _memberPackageService;
        private readonly ILogger<MemberPackageController> _logger;

        public MemberPackageController(IMemberPackageService memberPackageService, ILogger<MemberPackageController> logger)
        {
            _memberPackageService = memberPackageService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? productId, int? memberId, int? groupId, int page = 1, int? branchId = null, [FromQuery] DataAccessLayer.Models.MemberPackageSalesFilter? filter=null)
        {
            if (!ModelState.IsValid ||
                productId is <= 0 ||
                memberId is <= 0 ||
                groupId is <= 0 || branchId is <= 0)
            {
                return BadRequest();
            }

            filter??=new();if(filter.Variant!=null&&!System.Text.RegularExpressions.Regex.IsMatch(filter.Variant,@"^[1-9][0-9]{0,5}-[1-9][0-9]{0,2}-[01]$"))return BadRequest();if(productId.HasValue)filter.Category=null;if(filter.Search?.Length>100||filter.Category?.Length>200||filter.From>filter.To)return BadRequest();
            var result = await _memberPackageService.GetSalesAsync(productId, memberId, groupId, page, branchId,filter);
            var categories=await _memberPackageService.GetSaleCategoriesAsync(productId,memberId,branchId);

            return View(new MemberPackageListVM
            {
                BranchId = branchId,GroupId=groupId,Categories=categories,Filter=filter,Variants=productId.HasValue?await _memberPackageService.GetSaleVariantsAsync(productId.Value,memberId,branchId):new(),
                ProductId = productId,
                MemberId = memberId,
                Items = result.Items,Balances=result.Balances,
                Pagination = new AdminPaginationVM
                {
                    Controller = "MemberPackage",
                    Action = nameof(Index),
                    ItemLabel = "paket",
                    PageSize = 10,
                    PageNumber = result.PageNumber,
                    TotalCount = result.TotalCount,
                    Filters = new Dictionary<string, string?>
                    {
                        ["productId"] = productId?.ToString(),
                        ["memberId"] = memberId?.ToString(),
                        ["groupId"] = groupId?.ToString(),["category"]=filter.Category,["variant"]=filter.Variant,["search"]=filter.Search,["from"]=filter.From?.ToString("yyyy-MM-dd"),["to"]=filter.To?.ToString("yyyy-MM-dd"),["showInactive"]=filter.ShowInactive.ToString(),
                        ["branchId"] = branchId?.ToString()
                    }
                }
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create(int productId, int? branchId = null)
        {
            if (!ModelState.IsValid || productId <= 0 || branchId is <= 0)
                return BadRequest();

            var options =await _memberPackageService.GetSaleOptionsAsync(productId, branchId);

            if (options == null)
                return NotFound();

            ViewData["BranchId"] = branchId;
            var zone =TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var model = new MemberQuickCreateVM
            {
                Options = options,
                Sale = new()
                {
                    RequestId = Guid.NewGuid(),
                    ProductId = productId,
                    StartDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone))
                }
            };

            if (options.Prices.Count == 1)
            {
                model.Sale.ProductPriceId = options.Prices[0].Id;
                model.Sale.FeatureRevision = options.Prices[0].FeatureRevision;
            }

            return PartialView("_PartialCreateMemberPackage", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromBody] MemberQuickCreateVM? model, [FromQuery] int? branchId = null)
        {
            ViewData["BranchId"] = branchId;
            if (branchId is <= 0) return BadRequest("Geçersiz şube bilgisi.");

            if (model == null)
                return BadRequest(new { message = "Form okunamadı." });

            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var actorUserId))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var groupId =await _memberPackageService.CreateSaleAsync(model.Sale,actorUserId);
                    TempData["SuccessMessage"] ="Paket satışı oluşturuldu; üyeler ortak gruba bağlandı.";
                    return Json(new
                    {
                        success = true,
                        redirectUrl = Url.Action(nameof(Index),new { groupId, branchId })
                    });
                }
                catch (ValidationException exception)
                {
                    foreach (var error in exception.Errors)
                    {
                        var key = string.IsNullOrEmpty(error.PropertyName) ? string.Empty : $"Sale.{error.PropertyName}";
                        ModelState.AddModelError(key, error.ErrorMessage);
                    }
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception,"Paket satışı oluşturulamadı. İstek: {RequestId}", model.Sale.RequestId);
                    ModelState.AddModelError(string.Empty,"Satış kaydedilemedi. Satışlar ekranını kontrol ederek tekrar deneyiniz.");
                }
            }

            var options =await _memberPackageService.GetSaleOptionsAsync(model.Sale.ProductId, branchId);

            if (options == null)
                return NotFound();

            model.Options = options;
            model.SelectedMembers =
                await _memberPackageService.GetSelectedMembersAsync(model.Sale.Members?.Where(item => item != null).Select(item => item.MemberId).ToList() ?? new());

            Response.StatusCode = 422;

            return PartialView("_PartialCreateMemberPackage", model);
        }

        [HttpGet]
        public async Task<IActionResult> SearchMembers(string? term, int page = 1)
        {
            if (!ModelState.IsValid)
                return BadRequest();

            var members = await _memberPackageService.SearchMembersAsync(term ?? string.Empty, page);

            return Json(new
            {
                results = members.Take(20).Select(member => new
                {
                    id = member.Id.ToString(),
                    text = member.Text
                }),
                pagination = new
                {
                    more = members.Count > 20
                }
            });
        }

    }
}

