using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.Mvc.Filters;using Microsoft.AspNetCore.Mvc.Routing;using Microsoft.AspNetCore.WebUtilities;
namespace PathojaPilatesProject.Filters;
public class ListReturnFilter:IResultFilter{
public void OnResultExecuting(ResultExecutingContext context){
 if(!HttpMethods.IsPost(context.HttpContext.Request.Method)||context.Result is not RedirectToActionResult redirect||!string.Equals(redirect.ActionName??"Index","Index",StringComparison.OrdinalIgnoreCase))return;
 var request=context.HttpContext.Request;var helper=context.HttpContext.RequestServices.GetRequiredService<IUrlHelperFactory>().GetUrlHelper(context);
 var controller=redirect.ControllerName??context.RouteData.Values["controller"]?.ToString();var destination=helper.Action("Index",controller);if(destination==null)return;
 var candidate=request.Query["ListReturnUrl"].ToString();if(request.HasFormContentType)candidate=request.Form["ListReturnUrl"].FirstOrDefault()??candidate;
 if(string.IsNullOrEmpty(candidate)&&Uri.TryCreate(request.Headers.Referer.ToString(),UriKind.Absolute,out var referer)&&referer.Scheme==request.Scheme&&referer.Authority==request.Host.Value){candidate=QueryHelpers.ParseQuery(referer.Query).GetValueOrDefault("ListReturnUrl").FirstOrDefault()??referer.PathAndQuery;}
 if(string.IsNullOrEmpty(candidate)||candidate.Length>4000||!helper.IsLocalUrl(candidate))return;
 var target=new Uri("https://local.invalid"+candidate);string Normalize(string p)=>p.TrimEnd('/').EndsWith("/Index",StringComparison.OrdinalIgnoreCase)?p.TrimEnd('/')[..^6].ToLowerInvariant():p.TrimEnd('/').ToLowerInvariant();
 if(Normalize(target.AbsolutePath)!=Normalize(destination))return;
 context.Result=new LocalRedirectResult(candidate);
}
public void OnResultExecuted(ResultExecutedContext context){}
}
