using DataAccessLayer.Concrete.Context;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer.Concrete.EntityFramework;

public static class FixedLessonEarningsWorkflow
{
    public static async Task<FixedLessonRate?> FindRateAsync(AppDbContext db, int categoryId, int capacity, int currencyId, DateTime time)
    {
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(time,DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")));
        var visited = new HashSet<int>();
        int? current = categoryId;
        while (current.HasValue && visited.Add(current.Value))
        {
            var rate = await db.Set<FixedLessonRate>().AsNoTracking().SingleOrDefaultAsync(r => r.CategoryId == current && r.ParticipantCount == capacity && r.CurrencyId == currencyId && r.StartDate <= day && (!r.EndDate.HasValue || day < r.EndDate));
            if (rate != null) return rate;
            current = await db.Category.Where(c => c.Id == current).Select(c => c.ParentCategoryId).SingleOrDefaultAsync();
        }
        return null;
    }

    // Caller owns the lesson row lock and transaction. Both approval and explicit missing-pay calculation use this path.
    public static Task<bool> CaptureAsync(AppDbContext db,LessonSession lesson,int actor,string reason)=>LessonEarningsV2.CaptureAsync(db,lesson,actor,reason);
}
