using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.Context;
using DataAccessLayer.Repositories;
using EntityLayer.Concrete;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DataAccessLayer.Concrete.EntityFramework
{
    public class EfLessonRepository : GenericRepository<LessonSession>, ILessonDal
    {
        public EfLessonRepository(AppDbContext context) : base(context)
        {
        }

        private IQueryable<CategoryBranch> AllowedAssignments(int teacherId)
        {
            return _context.CategoryBranch.Where(assignment =>
                assignment.Active &&
                assignment.Category.Active && !assignment.Category.SubCategories.Any() &&
                assignment.Branch.Active &&
                assignment.TeacherCategoryBranches.Any(relation => relation.TeacherId == teacherId && relation.Active) &&
                _context.TeacherBranch.Any(relation => relation.TeacherId == teacherId && relation.BranchId == assignment.BranchId && relation.Active) &&
                _context.CategoryTeacher.Any(relation => relation.TeacherId == teacherId && relation.CategoryId == assignment.CategoryId && relation.Active));
        }

        public Task<int> GetPendingApprovalCountAsync(int? teacherId=null)=>_context.LessonSession.AsNoTracking().CountAsync(l=>l.Status==LessonStatus.Pending&&(!teacherId.HasValue||l.TeacherId==teacherId));
        public Task<List<CategoryBranch>> GetTeacherLessonFilterAssignmentsAsync(int teacherId){var assigned=AllowedAssignments(teacherId).Select(a=>a.Id);return _context.CategoryBranch.AsNoTracking().Where(a=>assigned.Contains(a.Id)||_context.LessonSession.Any(l=>l.TeacherId==teacherId&&l.CategoryBranchId==a.Id)).Include(a=>a.Branch).Include(a=>a.Category).ThenInclude(c=>c.Category_L).ThenInclude(l=>l.Language).ToListAsync();}
        private IQueryable<Member> AllowedMembers(int teacherId, int? categoryBranchId = null, bool individualOnly = false)
        {
            var assignments = AllowedAssignments(teacherId);
            if (categoryBranchId.HasValue) assignments = assignments.Where(x => x.Id == categoryBranchId.Value);
            return _context.Member.Where(member => member.Active && _context.MemberPackage.Any(package => package.State==0 &&
                package.MemberId == member.Id && package.TotalLessonCount > package.UsedLessonCount &&
                (!individualOnly || package.MemberPackageGroup.ParticipantCount == 1) &&
                assignments.Any(assignment => assignment.BranchId == package.MemberPackageGroup.BranchId &&
                    assignment.CategoryId == package.MemberPackageGroup.Product.CategoryId)));
        }

        public async Task<List<CategoryBranch>> GetTeacherAssignmentsAsync(int teacherId)
        {
            return await AllowedAssignments(teacherId)
                .AsNoTracking()
                .Include(assignment => assignment.Branch)
                .Include(assignment => assignment.Category)
                    .ThenInclude(category => category.Category_L)
                        .ThenInclude(localized => localized.Language)
                .OrderBy(assignment => assignment.Branch.Name)
                .ThenBy(assignment => assignment.Id)
                .AsSplitQuery()
                .ToListAsync();
        }

        public Task<List<LessonGroup>> GetTeacherGroupsAsync(int teacherId, int? creditedLessonId = null) => new LessonPackageWorkflow(_context).GroupsAsync(teacherId, creditedLessonId);
        public Task<List<MemberPackage>> GetTeacherPackagePoolAsync(int teacherId, int? creditedLessonId = null) => new LessonPackageWorkflow(_context).EligiblePackagesAsync(teacherId, creditedLessonId);
        public Task<List<LessonParticipant>> ResolveLessonPackagesAsync(LessonSession lesson, List<int> attendedPackageIds, int? creditedLessonId = null, List<int>? absentPackageIds = null) => new LessonPackageWorkflow(_context).ResolveAsync(lesson, attendedPackageIds, creditedLessonId, absentPackageIds);

        private Task<bool> ValidLessonGroupAsync(LessonSession lesson, int[] memberIds, int? creditedLessonId = null) => new LessonPackageWorkflow(_context).ValidateStoredAsync(lesson, creditedLessonId);

        public async Task<List<Member>> GetTeacherMembersAsync(int teacherId, bool individualOnly = false)
        {
            return await AllowedMembers(teacherId, individualOnly: individualOnly)
                .AsNoTracking()
                .OrderBy(member => member.Name)
                .ThenBy(member => member.LastName)
                .ThenBy(member => member.Id)
                .ToListAsync();
        }

        public async Task<(List<LessonSession> Items, int TotalCount, int PageNumber)>
            GetTeacherPageAsync(int teacherId, int page, int pageSize, bool includeCancelled=false,DataAccessLayer.Models.TeacherLessonQuery? filter=null)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = _context.LessonSession.AsNoTracking().Where(lesson => lesson.TeacherId == teacherId && (includeCancelled || filter!=null&&filter.Status==LessonStatus.Cancelled || lesson.Status != LessonStatus.Cancelled));
            if(filter!=null){if(filter.BranchId.HasValue)query=query.Where(l=>l.CategoryBranch.BranchId==filter.BranchId);if(filter.CategoryId.HasValue)query=query.Where(l=>l.CategoryBranch.CategoryId==filter.CategoryId);if(filter.Status.HasValue)query=query.Where(l=>l.Status==filter.Status);var zone=TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");if(filter.From.HasValue){var from=TimeZoneInfo.ConvertTimeToUtc(filter.From.Value.ToDateTime(TimeOnly.MinValue),zone);query=query.Where(l=>l.StartTime>=from);}if(filter.To.HasValue){var to=TimeZoneInfo.ConvertTimeToUtc(filter.To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue),zone);query=query.Where(l=>l.StartTime<to);}}
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var items = await query
                .OrderByDescending(lesson => lesson.StartTime)
                .ThenByDescending(lesson => lesson.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(lesson => lesson.CategoryBranch)
                    .ThenInclude(assignment => assignment.Branch)
                .Include(lesson => lesson.CategoryBranch)
                    .ThenInclude(assignment => assignment.Category)
                        .ThenInclude(category => category.Category_L)
                            .ThenInclude(localized => localized.Language)
                .Include(lesson => lesson.Participants)
                    .ThenInclude(participant => participant.Member)
                .AsSplitQuery()
                .ToListAsync();

            return (items, totalCount, page);
        }

        public async Task<LessonSaveResult> CreateTeacherLessonAsync(LessonSession lesson, List<int> memberIds)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Teacher\" WHERE \"Id\" = {lesson.TeacherId} FOR UPDATE");

            var validTeacher = await _context.Teacher.AnyAsync(teacher =>
                teacher.Id == lesson.TeacherId &&
                teacher.Active &&
                teacher.User.Active &&
                teacher.User.UserRoleId == 2);

            if (!validTeacher)
                return LessonSaveResult.InvalidTeacher;

            if (!await AllowedAssignments(lesson.TeacherId).AnyAsync(assignment => assignment.Id == lesson.CategoryBranchId))
            {
                return LessonSaveResult.InvalidAssignment;
            }

            var ids = memberIds.Distinct().OrderBy(id => id).ToArray();

            if (ids.Length == 0)
                return LessonSaveResult.InvalidMember;

            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Member\" WHERE \"Id\" = ANY({ids}) ORDER BY \"Id\" FOR UPDATE");
            var allowedMemberCount = await AllowedMembers(lesson.TeacherId, lesson.CategoryBranchId).CountAsync(member => ids.Contains(member.Id));

            if (allowedMemberCount != ids.Length)
                return LessonSaveResult.InvalidMember;

            await LockAndMarkGroupHistoryAsync(lesson.LessonGroupId);
            if (!await ValidLessonGroupAsync(lesson, ids)) return LessonSaveResult.InvalidGroup;

            var attendingIds = lesson.Participants.Where(p => p.Attended).Select(p => p.MemberId).ToArray();
            var teacherOverlap = await _context.LessonSession.AnyAsync(existing =>
                existing.TeacherId == lesson.TeacherId &&
                (existing.Status == LessonStatus.Pending ||
                 existing.Status == LessonStatus.Approved) &&
                existing.StartTime < lesson.StartTime.AddMinutes(50) &&
                existing.StartTime.AddMinutes(50) > lesson.StartTime);

            if (teacherOverlap)
                return LessonSaveResult.TeacherOverlap;

            var memberOverlap = await _context.LessonParticipant.AnyAsync(participant =>
                attendingIds.Contains(participant.MemberId) && participant.Attended &&
                (participant.LessonSession.Status == LessonStatus.Pending ||
                 participant.LessonSession.Status == LessonStatus.Approved) &&
                participant.LessonSession.StartTime < lesson.StartTime.AddMinutes(50) &&
                participant.LessonSession.StartTime.AddMinutes(50) > lesson.StartTime);

            if (memberOverlap)
                return LessonSaveResult.MemberOverlap;

            lesson.Status = LessonStatus.Pending;
            lesson.CreatedAt = DateTime.UtcNow;


            await _context.LessonSession.AddAsync(lesson);
            // EKLENEN: ilk kayıt ve geçmişi aynı SaveChanges/transaction içinde.
            var actorId = await _context.Teacher.Where(x => x.Id == lesson.TeacherId)
                .Select(x => x.UserId).SingleAsync();
            await AddHistoryAsync(lesson, actorId, LessonHistoryAction.Created, lesson.Notes, null, ids);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return LessonSaveResult.Saved;
        }

        public async Task<LessonSession?> GetTeacherLessonForEditAsync(int teacherId, int lessonId)
        {
            return await _context.LessonSession
                .AsNoTracking()
                .Include(lesson => lesson.CategoryBranch)
                    .ThenInclude(assignment => assignment.Branch)
                .Include(lesson => lesson.CategoryBranch)
                    .ThenInclude(assignment => assignment.Category)
                        .ThenInclude(category => category.Category_L)
                            .ThenInclude(localized => localized.Language)
                .Include(lesson => lesson.Participants)
                    .ThenInclude(participant => participant.Member)
                .AsSplitQuery()
                .Include(lesson=>lesson.PackageSnapshot).ThenInclude(snapshot=>snapshot!.Product)
                .FirstOrDefaultAsync(lesson =>
                    lesson.Id == lessonId &&
                    lesson.TeacherId == teacherId);
        }

        // DEĞİŞEN: admin düzeltmesi de aynı çakışma ve geçmiş akışından geçer.
        public Task<LessonSaveResult> UpdateTeacherLessonAsync(
            LessonSession lesson, List<int> memberIds, int revision, string reason)
            => SaveLessonEditAsync(lesson, memberIds, revision, reason, null);

        public Task<LessonSaveResult> CorrectApprovedLessonAsync(
            LessonSession lesson, List<int> memberIds, int revision, string reason, int reviewerUserId)
            => SaveLessonEditAsync(lesson, memberIds, revision, reason, reviewerUserId);

        private async Task<LessonSaveResult> SaveLessonEditAsync(
            LessonSession lesson, List<int> memberIds, int revision, string reason, int? adminId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM \"Teacher\" WHERE \"Id\" = {lesson.TeacherId} FOR UPDATE");

            var teacher = await _context.Teacher.Include(x => x.User)
                .AsNoTracking().FirstOrDefaultAsync(x => x.Id == lesson.TeacherId);
            if (teacher == null) return LessonSaveResult.InvalidTeacher;
            if (adminId.HasValue)
            {
                if (!await IsAdminAsync(adminId.Value)) return LessonSaveResult.InvalidReviewer;
            }
            else if (!teacher.Active || !teacher.User.Active || teacher.User.UserRoleId != 2)
                return LessonSaveResult.InvalidTeacher;

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM \"LessonSession\" WHERE \"Id\" = {lesson.Id} AND \"TeacherId\" = {lesson.TeacherId} FOR UPDATE");
            var existing = await _context.LessonSession.Include(x => x.Participants)
                .FirstOrDefaultAsync(x => x.Id == lesson.Id && x.TeacherId == lesson.TeacherId);
            if (existing == null) return LessonSaveResult.NotFound;
            if (existing.Revision != revision) return LessonSaveResult.Changed;
            if (adminId.HasValue ? existing.Status != LessonStatus.Approved :
                existing.Status != LessonStatus.Pending && existing.Status != LessonStatus.Rejected)
                return LessonSaveResult.Locked;

            var ids = memberIds.Distinct().OrderBy(x => x).ToArray();
            if (ids.Length == 0) return LessonSaveResult.InvalidMember;
            var originalIds = existing.Participants.Select(x => x.MemberId).OrderBy(x => x).ToArray();
            var dataChanged = existing.PackageSnapshotId != lesson.PackageSnapshotId || existing.IsException != lesson.IsException || existing.ExceptionReason != lesson.ExceptionReason ||
                !existing.Participants.OrderBy(p => p.MemberId).Select(p => (p.MemberPackageId, p.Attended)).SequenceEqual(lesson.Participants.OrderBy(p => p.MemberId).Select(p => (p.MemberPackageId, p.Attended))) || existing.LessonGroupId != lesson.LessonGroupId || existing.CategoryBranchId != lesson.CategoryBranchId ||
                existing.StartTime != lesson.StartTime || existing.EndTime != lesson.EndTime ||
                existing.Notes != lesson.Notes || !originalIds.SequenceEqual(ids);
            if (!dataChanged && (adminId.HasValue || existing.Status != LessonStatus.Rejected))
                return LessonSaveResult.NoChanges;

            // Admin geçmişteki değişmeyen atamaları koruyabilir; yeni seçimler doğrulanır.
            if ((!adminId.HasValue || existing.CategoryBranchId != lesson.CategoryBranchId) &&
                !await AllowedAssignments(lesson.TeacherId).AnyAsync(x => x.Id == lesson.CategoryBranchId))
                return LessonSaveResult.InvalidAssignment;
            var lockedIds = ids.Union(originalIds).OrderBy(x => x).ToArray();
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM \"Member\" WHERE \"Id\" = ANY({lockedIds}) ORDER BY \"Id\" FOR UPDATE");
            await LockAndMarkGroupHistoryAsync(existing.LessonGroupId,lesson.LessonGroupId);
            if (!await ValidLessonGroupAsync(lesson, ids, adminId.HasValue ? existing.Id : null)) return LessonSaveResult.InvalidGroup;
            var idsToValidate = adminId.HasValue ? ids.Except(originalIds).ToArray() : ids;
            if (await AllowedMembers(lesson.TeacherId, lesson.CategoryBranchId).CountAsync(x => idsToValidate.Contains(x.Id)) != idsToValidate.Length)
                return LessonSaveResult.InvalidMember;
            if (await _context.LessonSession.AnyAsync(x => x.Id != existing.Id &&
                x.TeacherId == lesson.TeacherId &&
                (x.Status == LessonStatus.Pending || x.Status == LessonStatus.Approved) &&
                x.StartTime < lesson.StartTime.AddMinutes(50) && x.StartTime.AddMinutes(50) > lesson.StartTime))
                return LessonSaveResult.TeacherOverlap;
            var attendingIds = lesson.Participants.Where(p => p.Attended).Select(p => p.MemberId).ToArray();
            if (await _context.LessonParticipant.AnyAsync(x => x.LessonSessionId != existing.Id &&
                attendingIds.Contains(x.MemberId) && x.Attended &&
                (x.LessonSession.Status == LessonStatus.Pending || x.LessonSession.Status == LessonStatus.Approved) &&
                x.LessonSession.StartTime < lesson.StartTime.AddMinutes(50) && x.LessonSession.StartTime.AddMinutes(50) > lesson.StartTime))
                return LessonSaveResult.MemberOverlap;

            var before = await SnapshotAsync(existing, originalIds);
            existing.PackageSnapshotId = lesson.PackageSnapshotId; existing.IsException = lesson.IsException; existing.ExceptionReason = lesson.ExceptionReason;
            existing.LessonGroupId = lesson.LessonGroupId;
            existing.CategoryBranchId = lesson.CategoryBranchId;
            existing.StartTime = lesson.StartTime;
            existing.EndTime = lesson.EndTime;
            existing.Notes = lesson.Notes;
            existing.Revision++;
            if (!adminId.HasValue)
            {
                existing.Status = LessonStatus.Pending;
                existing.ReviewedByUserId = null;
                existing.ReviewedAt = null;
                existing.ReviewNote = null;
            }
            // Admin düzeltmesinde ilk onay bilgileri korunur; düzeltmeyi geçmiş gösterir.
            var removed = existing.Participants.Where(x => !ids.Contains(x.MemberId)).ToList();
            _context.LessonParticipant.RemoveRange(removed);
            foreach (var participant in removed) existing.Participants.Remove(participant);
            foreach (var participant in lesson.Participants)
            {
                var stored = existing.Participants.FirstOrDefault(p => p.MemberId == participant.MemberId);
                if (stored == null) existing.Participants.Add(new LessonParticipant { MemberId = participant.MemberId, MemberPackageId = participant.MemberPackageId, Attended = participant.Attended });
                else { stored.MemberPackageId = participant.MemberPackageId; stored.Attended = participant.Attended; }
            }
            if (adminId.HasValue)
            {
                try { await new LessonPackageWorkflow(_context).SyncChargesAsync(existing, adminId.Value, reason); }
                catch (InvalidOperationException) { return LessonSaveResult.InsufficientRights; }
            }
            await AddHistoryAsync(existing, adminId ?? teacher.UserId,
                adminId.HasValue ? LessonHistoryAction.AdminCorrected : LessonHistoryAction.TeacherUpdated,
                reason, before, ids);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return LessonSaveResult.Saved;
        }

        public async Task<(List<LessonSession> Items, int TotalCount, int PageNumber)> GetAdminLessonsAsync(int? teacherId, LessonStatus? status, int page, int pageSize)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = _context.LessonSession.AsNoTracking().AsQueryable();
            if (status.HasValue) query = query.Where(lesson => lesson.Status == status.Value);

            if (teacherId.HasValue)
            {
                query = query.Where(lesson => lesson.TeacherId == teacherId.Value);
            }

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var items = await query
                .OrderBy(lesson => lesson.Teacher.User.Name)
                .ThenBy(lesson => lesson.Teacher.User.LastName)
                .ThenBy(lesson => lesson.TeacherId)
                .ThenBy(lesson => lesson.StartTime)
                .ThenBy(lesson => lesson.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(lesson => lesson.PackageSnapshot)
                .Include(lesson => lesson.Participants).ThenInclude(p => p.MemberPackage).ThenInclude(p => p!.MemberPackageGroup)
                .Include(lesson => lesson.History.OrderByDescending(x => x.Revision).Take(1))
                .Include(lesson => lesson.Teacher)
                    .ThenInclude(teacher => teacher.User)
                .Include(lesson => lesson.CategoryBranch)
                    .ThenInclude(assignment => assignment.Branch)
                .Include(lesson => lesson.CategoryBranch)
                    .ThenInclude(assignment => assignment.Category)
                        .ThenInclude(category => category.Category_L)
                            .ThenInclude(localized => localized.Language)
                .Include(lesson => lesson.Participants)
                    .ThenInclude(participant => participant.Member)
                .AsSplitQuery()
                .ToListAsync();

            return (items, totalCount, page);
        }

        public async Task<List<Teacher>> GetAdminLessonTeachersAsync(LessonStatus? status)
        {
            return await _context.Teacher
                .AsNoTracking()
                .Where(teacher => _context.LessonSession.Any(lesson =>
                    lesson.TeacherId == teacher.Id &&
                    (!status.HasValue || lesson.Status == status.Value)))
                .Include(teacher => teacher.User)
                .OrderBy(teacher => teacher.User.Name)
                .ThenBy(teacher => teacher.User.LastName)
                .ThenBy(teacher => teacher.Id)
                .ToListAsync();
        }

        public async Task<LessonApprovalResult> ApproveLessonsAsync(List<(int Id, int Revision)> lessons, int reviewerUserId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var validReviewer = await _context.User.AnyAsync(user => user.Id == reviewerUserId && user.Active && user.UserRoleId == 1);

            if (!validReviewer)
                return LessonApprovalResult.InvalidReviewer;

            var ids = lessons.Select(item => item.Id).OrderBy(id => id).ToArray();

            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"LessonSession\" WHERE \"Id\" = ANY({ids}) ORDER BY \"Id\" FOR UPDATE");
            var records = await _context.LessonSession.Include(x => x.Participants).Where(lesson => ids.Contains(lesson.Id)).ToListAsync();
            if (records.Count != ids.Length)
                return LessonApprovalResult.Changed;

            var expectedRevisions = lessons.ToDictionary(item => item.Id, item => item.Revision);

            if (records.Any(lesson => lesson.Status != LessonStatus.Pending || lesson.Revision != expectedRevisions[lesson.Id]))
            {
                return LessonApprovalResult.Changed;
            }

            foreach (var record in records)
            {
                if (record.PackageSnapshotId == null || record.Participants.Any(p => p.MemberPackageId == null)) return LessonApprovalResult.MissingPackage;
                if (!await ValidLessonGroupAsync(record, record.Participants.Select(p => p.MemberId).ToArray())) return LessonApprovalResult.InvalidGroup;
            }
            await new LessonPackageWorkflow(_context).LockPackagesAsync(records.SelectMany(l => l.Participants).Select(p => p.MemberPackageId!.Value));

            var reviewedAt = DateTime.UtcNow;

            foreach (var lesson in records)
            {
                var before = await SnapshotAsync(lesson, lesson.Participants.Select(x => x.MemberId));
                lesson.Status = LessonStatus.Approved;
                lesson.ReviewedByUserId = reviewerUserId;
                lesson.ReviewedAt = reviewedAt;
                lesson.ReviewNote = null;
                lesson.Revision++;
                try { await new LessonPackageWorkflow(_context).SyncChargesAsync(lesson, reviewerUserId, "Ders onayı"); }
                catch (InvalidOperationException) { return LessonApprovalResult.InsufficientRights; }
                await AddHistoryAsync(lesson, reviewerUserId, LessonHistoryAction.Approved,
                    null, before, lesson.Participants.Select(x => x.MemberId));
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return LessonApprovalResult.Saved;
        }
        // EKLENEN: ret ve iptal yalnızca izin verilen durumdan geçebilir.
        public Task<LessonSaveResult> RejectLessonAsync(int id, int revision, string reason, int reviewerUserId)
            => ChangeStateAsync(id, revision, reason, reviewerUserId, null);

        public Task<LessonSaveResult> CancelTeacherLessonAsync(int id, int revision, string reason, int teacherId)
            => ChangeStateAsync(id, revision, reason, null, teacherId);

        private async Task<LessonSaveResult> ChangeStateAsync(
            int id, int revision, string reason, int? adminId, int? teacherId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            int actorId;
            if (adminId.HasValue)
            {
                if (!await IsAdminAsync(adminId.Value)) return LessonSaveResult.InvalidReviewer;
                actorId = adminId.Value;
            }
            else
            {
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT 1 FROM \"Teacher\" WHERE \"Id\" = {teacherId!.Value} FOR UPDATE");
                var actor = await _context.Teacher.AsNoTracking().Where(x =>
                    x.Id == teacherId.Value && x.Active && x.User.Active && x.User.UserRoleId == 2)
                    .Select(x => (int?)x.UserId).FirstOrDefaultAsync();
                if (!actor.HasValue) return LessonSaveResult.InvalidTeacher;
                actorId = actor.Value;
            }
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM \"LessonSession\" WHERE \"Id\" = {id} FOR UPDATE");
            var lesson = await _context.LessonSession.Include(x => x.Participants)
                .FirstOrDefaultAsync(x => x.Id == id && (!teacherId.HasValue || x.TeacherId == teacherId.Value));
            if (lesson == null) return LessonSaveResult.NotFound;
            if (lesson.Revision != revision) return LessonSaveResult.Changed;
            if (adminId.HasValue ? lesson.Status != LessonStatus.Pending :
                lesson.Status != LessonStatus.Pending && lesson.Status != LessonStatus.Rejected)
                return LessonSaveResult.Locked;
            var before = await SnapshotAsync(lesson, lesson.Participants.Select(x => x.MemberId));
            lesson.Status = adminId.HasValue ? LessonStatus.Rejected : LessonStatus.Cancelled;
            lesson.Revision++;
            if (adminId.HasValue)
            {
                lesson.ReviewedByUserId = actorId;
                lesson.ReviewedAt = DateTime.UtcNow;
                lesson.ReviewNote = reason;
            }
            await AddHistoryAsync(lesson, actorId,
                adminId.HasValue ? LessonHistoryAction.Rejected : LessonHistoryAction.TeacherCancelled,
                reason, before, lesson.Participants.Select(x => x.MemberId));
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return LessonSaveResult.Saved;
        }

        private Task<bool> IsAdminAsync(int id) => _context.User
            .AnyAsync(x => x.Id == id && x.Active && x.UserRoleId == 1);

        public async Task<LessonSession?> GetAdminLessonForEditAsync(int id)
        {
            var teacherId = await _context.LessonSession.AsNoTracking()
                .Where(x => x.Id == id).Select(x => (int?)x.TeacherId).FirstOrDefaultAsync();
            if (!teacherId.HasValue) return null;
            var lesson = await GetTeacherLessonForEditAsync(teacherId.Value, id);
            if (lesson != null) lesson.Teacher = await _context.Teacher.AsNoTracking()
                .Include(x => x.User).SingleAsync(x => x.Id == teacherId.Value);
            return lesson;
        }

        public async Task<(List<LessonHistory> Items, int TotalCount, int PageNumber)?>
            GetLessonHistoryAsync(int id, int? teacherId, int page)
        {
            if (!await _context.LessonSession.AnyAsync(x => x.Id == id &&
                (!teacherId.HasValue || x.TeacherId == teacherId.Value))) return null;
            var query = _context.LessonHistory.AsNoTracking().Where(x => x.LessonSessionId == id);
            var count = await query.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(count / 10d)));
            return (await query.OrderByDescending(x => x.Revision).Skip((page - 1) * 10).Take(10).ToListAsync(), count, page);
        }

        private async Task AddHistoryAsync(LessonSession lesson, int actorId,
            LessonHistoryAction action, string? reason, string? before, IEnumerable<int> memberIds)
        {
            var actorName = await _context.User.Where(x => x.Id == actorId)
                .Select(x => x.Name + " " + x.LastName).SingleAsync();
            _context.LessonHistory.Add(new LessonHistory
            {
                LessonSession = lesson,
                ActorUserId = actorId,
                ActorName = actorName.Trim(),
                Action = action,
                Reason = reason,
                PerformedAt = DateTime.UtcNow,
                Revision = lesson.Revision,
                BeforeJson = before,
                AfterJson = await SnapshotAsync(lesson, memberIds)
            });
        }

        private async Task LockAndMarkGroupHistoryAsync(params int?[] groupIds){
            var ids=groupIds.Where(id=>id.HasValue).Select(id=>id!.Value).Distinct().OrderBy(id=>id).ToArray();if(ids.Length==0)return;
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"LessonGroup\" WHERE \"Id\"=ANY({ids}) ORDER BY \"Id\" FOR UPDATE");
            await _context.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"LessonGroup\" SET \"HasLessonHistory\"=TRUE WHERE \"Id\"=ANY({ids})");
        }
        private async Task<string> SnapshotAsync(LessonSession lesson, IEnumerable<int> memberIds)
        {
            var assignment = await _context.CategoryBranch.AsNoTracking()
                .Where(x => x.Id == lesson.CategoryBranchId).Select(x => new
                {
                    x.BranchId,
                    Branch = x.Branch.Name,
                    x.CategoryId,
                    Category = x.Category.Category_L.Where(l => l.Language.Code == "TR")
                        .Select(l => l.Name).FirstOrDefault()
                }).SingleAsync();
            var teacher = await _context.Teacher.Where(x => x.Id == lesson.TeacherId)
                .Select(x => x.User.Name + " " + x.User.LastName).SingleAsync();
            var ids = memberIds.Distinct().ToArray();
            var members = await _context.Member.AsNoTracking().Where(x => ids.Contains(x.Id))
                .OrderBy(x => x.Id).Select(x => "[" + x.Id + "] " + x.Name + " " + x.LastName).ToListAsync();
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            string Local(DateTime date) => TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(date, DateTimeKind.Utc), zone).ToString("dd.MM.yyyy HH:mm:ss");
            var status = lesson.Status switch
            {
                LessonStatus.Pending => "Onay bekliyor",
                LessonStatus.Approved => "Onaylandı",
                LessonStatus.Rejected => "Reddedildi",
                LessonStatus.Cancelled => "İptal edildi",
                _ => "Bilinmeyen"
            };
            return JsonSerializer.Serialize(new Dictionary<string, string?>
            {
                ["Eğitmen"] = $"[{lesson.TeacherId}] {teacher}",
                ["Şube"] = $"[{assignment.BranchId}] {assignment.Branch}",
                ["Branş"] = $"[{assignment.CategoryId}] {assignment.Category}",
                ["Başlangıç (Türkiye)"] = Local(lesson.StartTime),
                ["Bitiş (Türkiye)"] = Local(lesson.EndTime),
                ["İstisna açıklaması"] = lesson.ExceptionReason,
                ["İstisna"] = lesson.IsException ? "Evet" : "Hayır",
                ["Paket / katılım"] = string.Join("; ", lesson.Participants.OrderBy(p => p.MemberId).Select(p => p.MemberId + "/" + p.MemberPackageId + (p.Attended ? " katıldı" : " katılmadı; hak işlenir"))),
                ["Paket tanımı"] = lesson.PackageSnapshotId?.ToString(),
                ["Ders grubu"] = lesson.LessonGroupId?.ToString(),
                ["Üyeler"] = string.Join("; ", members),
                ["Ders notu"] = lesson.Notes,
                ["Durum"] = status,
                ["Yönetici açıklaması"] = lesson.ReviewNote,
                ["Değerlendiren kullanıcı"] = lesson.ReviewedByUserId?.ToString(),
                ["Değerlendirme tarihi (Türkiye)"] = lesson.ReviewedAt.HasValue ? Local(lesson.ReviewedAt.Value) : null,
                ["İlk kayıt tarihi (Türkiye)"] = Local(lesson.CreatedAt)
            });
        }

    }
}


