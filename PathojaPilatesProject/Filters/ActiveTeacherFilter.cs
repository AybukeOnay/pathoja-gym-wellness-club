using BusinessLayer.Abstract;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace PathojaPilatesProject.Filters
{
    public class ActiveTeacherFilter : IAsyncActionFilter
    {
        public const string TeacherIdKey = "CurrentTeacherId";
        private readonly ITeacherService _teacherService;

        public ActiveTeacherFilter(ITeacherService teacherService)
        {
            _teacherService = teacherService;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var userIdValue = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                context.Result = new ForbidResult();
                return;
            }

            var teacherId = await _teacherService.GetActiveTeacherIdByUserIdAsync(userId);

            if (!teacherId.HasValue)
            {
                context.Result = new ForbidResult();
                return;
            }

            context.HttpContext.Items[TeacherIdKey] = teacherId.Value;
            await next();
        }
    }
}