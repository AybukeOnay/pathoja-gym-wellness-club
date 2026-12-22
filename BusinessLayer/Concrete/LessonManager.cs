using BusinessLayer.Abstract;
using BusinessLayer.Exceptions;
using BusinessLayer.DTOs.Lesson.Admin;
using BusinessLayer.DTOs.Lesson.Teacher;
using DataAccessLayer.Abstract;
using DataAccessLayer.Concrete.EntityFramework;
using EntityLayer.Concrete;
using FluentValidation;
using System.Text.Json;
using FluentValidation.Results;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer.Concrete
{
    public class LessonManager : ILessonService
    {
        private readonly ILessonDal _lessonDal;
        private readonly IValidator<TeacherLessonCreateDto> _createValidator;

        public LessonManager(ILessonDal lessonDal, IValidator<TeacherLessonCreateDto> createValidator)
        {
            _lessonDal = lessonDal;
            _createValidator = createValidator;
        }

        public Task<int> GetPendingApprovalCountAsync(int? teacherId=null)=>_lessonDal.GetPendingApprovalCountAsync(teacherId);
        public async Task<TeacherLessonListPageDto> GetTeacherLessonsAsync(int teacherId, int page = 1, bool includeCancelled=false,DataAccessLayer.Models.TeacherLessonQuery? filter=null)
        {
            const int pageSize = 10;
            var result = await _lessonDal.GetTeacherPageAsync(teacherId, page, pageSize,includeCancelled,filter);
            var choices=await _lessonDal.GetTeacherLessonFilterAssignmentsAsync(teacherId);

            return new TeacherLessonListPageDto
            {
                PageNumber = result.PageNumber,
                PageSize = pageSize,
                Filter=filter??new(),Branches=choices.Select(a=>new TeacherLessonOptionDto{Id=a.BranchId,Text=a.Branch.Name}).DistinctBy(a=>a.Id).ToList(),Categories=choices.Select(a=>new TeacherLessonOptionDto{Id=a.CategoryId,Text=a.Category.Category_L.FirstOrDefault(l=>l.Language.Code=="TR")?.Name??"Kategori"}).DistinctBy(a=>a.Id).ToList(),
                TotalCount = result.TotalCount,
                Items = result.Items.Select(lesson => new TeacherLessonListDto
                {
                    IsException = lesson.IsException, ExceptionReason = lesson.ExceptionReason,
                    Id = lesson.Id,
                    Revision = lesson.Revision,
                    StartTime = lesson.StartTime,
                    EndTime = lesson.EndTime,
                    BranchName = lesson.CategoryBranch.Branch.Name,
                    CategoryName = lesson.CategoryBranch.Category.Category_L
                        .FirstOrDefault(item => item.Language?.Code == "TR")
                        ?.Name ?? "Branş adı bulunamadı",

                    MemberNames = lesson.Participants
                        .Select(participant =>
                            $"{participant.Member.Name} {participant.Member.LastName}".Trim() + (participant.Attended ? "" : " (katılmadı; hak işlenir)"))
                        .ToList(),

                    StatusText = lesson.Status switch
                    {
                        LessonStatus.Pending => "Onay bekliyor",
                        LessonStatus.Approved => "Onaylandı",
                        LessonStatus.Rejected => "Reddedildi",
                        LessonStatus.Cancelled => "İptal edildi",
                        _ => "Bilinmeyen durum"
                    },
                    CanEdit = lesson.Status == LessonStatus.Pending || lesson.Status == LessonStatus.Rejected,
                    ReviewNote = lesson.ReviewNote
                }).ToList()
            };
        }

        public async Task<TeacherLessonOptionsDto> GetTeacherOptionsAsync(int teacherId, int? creditedLessonId = null)
        {
            var assignments = await _lessonDal.GetTeacherAssignmentsAsync(teacherId);
            var pool = await _lessonDal.GetTeacherPackagePoolAsync(teacherId, creditedLessonId);
            var groups = new List<LessonGroup>();
            return new TeacherLessonOptionsDto
            {
                Assignments = assignments.Select(a => new TeacherLessonOptionDto { Id = a.Id, Text = a.Branch.Name + " — " + (a.Category.Category_L.FirstOrDefault(l => l.Language.Code == "TR")?.Name ?? "Branş") }).ToList(),
                Packages = pool.GroupBy(p => LessonPackageWorkflow.Key(p.MemberPackageGroup)).Select(g => g.First().MemberPackageGroup).Select(sale => new TeacherLessonPackageOptionDto
                {
                    Id = sale.Id, Key = LessonPackageWorkflow.Key(sale), CategoryBranchId = assignments.First(a => a.BranchId == sale.BranchId && a.CategoryId == sale.Product.CategoryId).Id,
                    Capacity = sale.ParticipantCount, DurationMinutes = sale.LessonDurationMinutes, IsCancellable = sale.IsCancellable,
                    Text = sale.ProductName + " · " + sale.ParticipantCount + " kişi · " + (sale.IsCancellable ? "İptalli" : "İptalsiz")
                }).OrderBy(p => p.Text).ToList(),
                MemberPackages = pool.Select(p => new TeacherLessonMemberPackageOptionDto { Id = p.Id, MemberId = p.MemberId, Key = LessonPackageWorkflow.Key(p.MemberPackageGroup), Text = p.Member.Name + " " + p.Member.LastName + " · " + p.RemainingLessonCount + "/" + p.TotalLessonCount + " ders" }).ToList(),
                Groups = groups.Select(g => new TeacherLessonGroupOptionDto { Id = g.Id, Key = LessonPackageWorkflow.Key(g.Members.First(m => m.Active).MemberPackage.MemberPackageGroup),
                    Text = g.Name + " · " + string.Join(", ", g.Members.Where(m => m.Active).Select(m => m.MemberPackage.Member.Name + " " + m.MemberPackage.Member.LastName)),
                    CategoryBranchId = assignments.First(a => a.BranchId == g.BranchId && a.CategoryId == g.CategoryId).Id, DurationMinutes = g.LessonDurationMinutes,
                    MemberIds = g.Members.Where(m => m.Active).Select(m => m.MemberPackage.MemberId).ToList(), PackageIds = g.Members.Where(m => m.Active).Select(m => m.MemberPackageId).ToList() }).ToList(),
                Members = pool.DistinctBy(p => p.MemberId).Select(p => new TeacherLessonOptionDto { Id = p.MemberId, Text = p.Member.Name + " " + p.Member.LastName }).ToList()
            };
        }

        public async Task CreateTeacherLessonAsync(int teacherId, TeacherLessonCreateDto dto)
        {
            var prepared = await PrepareLessonAsync(teacherId, dto);
            var result = await _lessonDal.CreateTeacherLessonAsync(prepared.Lesson, prepared.MemberIds);
            EnsureSaved(result);
        }

        public async Task<TeacherLessonEditDto?> GetTeacherLessonForEditAsync(int teacherId, int lessonId)
        {
            var lesson = await _lessonDal.GetTeacherLessonForEditAsync(teacherId, lessonId);
            if (lesson == null)
                return null;

            var options = await GetTeacherOptionsAsync(teacherId, lesson.Status == LessonStatus.Approved ? lesson.Id : null);

            if(lesson.PackageSnapshot!=null){var key=LessonPackageWorkflow.Key(lesson.PackageSnapshot);var option=options.Packages.FirstOrDefault(p=>p.Key==key);if(option!=null)option.Id=lesson.PackageSnapshot.Id;}
            if (!options.Assignments.Any(item => item.Id == lesson.CategoryBranchId))
            {
                var categoryName = lesson.CategoryBranch.Category.Category_L.FirstOrDefault(item => item.Language?.Code == "TR")?.Name ?? "Branş adı bulunamadı";

                options.Assignments.Add(new TeacherLessonOptionDto
                {
                    Id = lesson.CategoryBranchId,
                    Text = $"{lesson.CategoryBranch.Branch.Name} — " +
                           $"{categoryName} (atama artık kullanılamıyor)"
                });
            }

            foreach (var participant in lesson.Participants)
            {
                if (!options.Members.Any(item =>
                    item.Id == participant.MemberId))
                {
                    options.Members.Add(new TeacherLessonOptionDto
                    {
                        Id = participant.MemberId,
                        Text = $"{participant.Member.Name} " +
                               $"{participant.Member.LastName} " +
                               "(aktif atama bulunmuyor)"
                    });
                }
            }

            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

            return new TeacherLessonEditDto
            {
                CanEdit = lesson.Status == LessonStatus.Pending || lesson.Status == LessonStatus.Rejected,
                Options = options,
                AllowResubmit = lesson.Status == LessonStatus.Rejected,
                Lesson = new TeacherLessonUpdateDto
                {
                    Id = lesson.Id,
                    Revision = lesson.Revision,
                    PackageSnapshotId = options.Packages.Any(p => p.Id == lesson.PackageSnapshotId) ? lesson.PackageSnapshotId : options.Packages.FirstOrDefault(p => options.MemberPackages.Any(m => lesson.Participants.Any(a => a.MemberPackageId == m.Id) && m.Key == p.Key))?.Id,
                    AbsentPackageIds = lesson.Participants.Where(p=>!p.Attended && p.MemberPackageId.HasValue).Select(p=>p.MemberPackageId!.Value).ToList(),
                    AttendedPackageIds = lesson.Participants.Where(p => p.Attended && p.MemberPackageId.HasValue).Select(p => p.MemberPackageId!.Value).ToList(),
                    IsException = lesson.IsException, ExceptionReason = lesson.ExceptionReason,
                    LessonGroupId = lesson.LessonGroupId,
                    CategoryBranchId = lesson.CategoryBranchId,
                    StartTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(lesson.StartTime, DateTimeKind.Utc), zone),
                    DurationMinutes = (int)(lesson.EndTime - lesson.StartTime).TotalMinutes,
                    MemberIds = lesson.Participants.Select(participant => participant.MemberId).ToList(),
                    Notes = lesson.Notes
                }
            };
        }

        public async Task UpdateTeacherLessonAsync(int teacherId, TeacherLessonUpdateDto dto)
        {
            if (dto.Id <= 0 || dto.Revision < 0)
                throw Validation(nameof(dto.Id), "Geçersiz ders kaydı.");
            var reason = RequireReason(dto.ChangeReason, nameof(dto.ChangeReason));

            var prepared = await PrepareLessonAsync(teacherId,
                new TeacherLessonCreateDto
                {
                    PackageSnapshotId = dto.PackageSnapshotId,
                    AbsentPackageIds = dto.AbsentPackageIds,
                    AttendedPackageIds = dto.AttendedPackageIds,
                    IsException = dto.IsException,
                    ExceptionReason = dto.ExceptionReason,
                    LessonGroupId = dto.LessonGroupId,
                    CategoryBranchId = dto.CategoryBranchId,
                    StartTime = dto.StartTime,
                    DurationMinutes = EntityLayer.Rules.LessonSchedulingPolicy.ConflictMinutes,
                    MemberIds = dto.MemberIds,
                    Notes = dto.Notes
                });

            prepared.Lesson.Id = dto.Id;
            var result = await _lessonDal.UpdateTeacherLessonAsync(prepared.Lesson, prepared.MemberIds, dto.Revision, reason);
            EnsureSaved(result);
        }

        private async Task<(LessonSession Lesson, List<int> MemberIds)> PrepareLessonAsync(int teacherId, TeacherLessonCreateDto dto, int? creditedLessonId = null, bool enforceTeacherWindow = true)
        {
            var normalized = new TeacherLessonCreateDto
            {
                PackageSnapshotId = dto.PackageSnapshotId,
                    AbsentPackageIds = dto.AbsentPackageIds,
                    AttendedPackageIds = dto.AttendedPackageIds,
                    IsException = dto.IsException,
                    ExceptionReason = dto.ExceptionReason,
                    LessonGroupId = dto.LessonGroupId,
                    CategoryBranchId = dto.CategoryBranchId,
                StartTime = dto.StartTime,
                DurationMinutes = dto.DurationMinutes,
                MemberIds = dto.MemberIds?.Distinct().ToList() ?? new(),
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
            };

            var validation = await _createValidator.ValidateAsync(normalized);

            if (!validation.IsValid)
                throw new ValidationException(validation.Errors);

            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var localTime = normalized.StartTime!.Value;

            if (localTime.Kind != DateTimeKind.Unspecified || zone.IsInvalidTime(localTime) || zone.IsAmbiguousTime(localTime))
            {
                throw Validation(nameof(dto.StartTime), "Geçerli bir Türkiye tarihi ve saati giriniz.");
            }

            var startUtc = TimeZoneInfo.ConvertTimeToUtc(localTime, zone);
            if (startUtc > DateTime.UtcNow)
            {
                throw Validation(nameof(dto.StartTime), "İleri tarihli veya saatli ders kaydı oluşturamazsınız.");
            }

            var earliest = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date.AddDays(-EntityLayer.Rules.LessonSchedulingPolicy.TeacherPastDays);
            if (enforceTeacherWindow && localTime < earliest)
                throw Validation(nameof(dto.StartTime), "Yalnızca bugün veya bir önceki gün için ders kaydı girebilirsiniz.");

            var lesson = new LessonSession
                {
                    TeacherId = teacherId,
                    PackageSnapshotId = normalized.PackageSnapshotId, IsException = normalized.IsException, ExceptionReason = normalized.AbsentPackageIds.Count>0 ? normalized.ExceptionReason?.Trim() : null,
                    LessonGroupId = normalized.LessonGroupId,
                    CategoryBranchId = normalized.CategoryBranchId,
                    StartTime = startUtc,
                    EndTime = startUtc.AddMinutes(EntityLayer.Rules.LessonSchedulingPolicy.ConflictMinutes),
                    Notes = normalized.Notes
                };
            try { lesson.Participants = await _lessonDal.ResolveLessonPackagesAsync(lesson, normalized.AttendedPackageIds, creditedLessonId, normalized.AbsentPackageIds); }
            catch (InvalidOperationException e) { throw Validation("PackageSnapshotId", e.Message); }
            return (lesson, lesson.Participants.Select(p => p.MemberId).ToList());
        }

        private static void EnsureSaved(LessonSaveResult result)
        {
            if (result == LessonSaveResult.Saved)
                return;
            if (result == LessonSaveResult.Changed)
                throw new LessonConflictException();

            var error = result switch
            {
                LessonSaveResult.NotFound => ("", "Ders kaydı bulunamadı."),
                LessonSaveResult.Locked => ("", "Bu dersin mevcut durumunda bu işlem yapılamaz."),
                LessonSaveResult.Changed => ("", "Kayıt değişmiş. Sayfayı yenileyip tekrar kontrol ediniz."),
                LessonSaveResult.NoChanges => ("", "Ders bilgilerinde bir değişiklik yapmadınız."),
                LessonSaveResult.InvalidReviewer => ("", "Yönetici işlem yetkiniz geçerli değil."),
                LessonSaveResult.InvalidTeacher => ("", "Eğitmen kaydınız artık aktif değil."),
                LessonSaveResult.InvalidAssignment => ("CategoryBranchId", "Bu şube ve branş için aktif görevlendirmeniz bulunmuyor."),
                LessonSaveResult.InsufficientRights => ("", "Paketlerde yeterli ders hakkı kalmadı. Kalan hakları kontrol ediniz."),
                LessonSaveResult.MissingPackage => ("", "Dersin paket bağlantısı eksik; paketi seçerek kaydı düzenleyiniz."),
                LessonSaveResult.InvalidGroup => ("LessonGroupId", "Grup pasif, eksik veya seçilen üyeler ve şube ile uyumlu değil. Tamamlanmış aktif bir grup seçiniz."),
                LessonSaveResult.InvalidMember => ("MemberIds", "Seçilen üyelerden biri pasif veya bu şube ve branşta ders hakkı bulunan pakete sahip değil."),
                LessonSaveResult.TeacherOverlap => ("StartTime", "Bu saat aralığında başka bir ders kaydınız var."),
                LessonSaveResult.MemberOverlap => ("MemberIds", "Seçilen üyelerden birinin bu saatlerde başka ders kaydı var."),
                _ => ("", "Ders kaydedilemedi.")
            };

            throw Validation(error.Item1, error.Item2);
        }

        private static ValidationException Validation(string propertyName, string message)
        {
            return new ValidationException(new[]
            {
                new ValidationFailure(propertyName, message)
            });
        }

        public async Task<LessonApprovalPageDto> GetAdminLessonsAsync(int? teacherId, LessonStatus? status, int page = 1)
        {
            const int pageSize = 10;
            var result = await _lessonDal.GetAdminLessonsAsync(teacherId, status, page, pageSize);
            var teachers = await _lessonDal.GetAdminLessonTeachersAsync(status);

            return new LessonApprovalPageDto
            {
                PageNumber = result.PageNumber,
                PageSize = pageSize,
                TotalCount = result.TotalCount,
                Teachers = teachers.Select(teacher =>
                    new LessonApprovalTeacherDto
                    {
                        Id = teacher.Id,
                        Name = $"{teacher.User.Name} {teacher.User.LastName}".Trim()
                    }).ToList(),

                Items = result.Items.Select(lesson =>
                    new LessonApprovalListDto
                    {
                        IsException = lesson.IsException, ExceptionReason = lesson.ExceptionReason,
                        Id = lesson.Id,
                        Revision = lesson.Revision,
                        StatusText = StatusText(lesson.Status),
                        CanApprove = lesson.Status == LessonStatus.Pending && lesson.PackageSnapshotId.HasValue && lesson.Participants.Count > 0 && lesson.Participants.All(p => p.MemberPackage != null && p.MemberPackage.RemainingLessonCount > 0),
                        CanReject = lesson.Status == LessonStatus.Pending,
                        ApprovalWarning = lesson.Status != LessonStatus.Pending ? null : !lesson.PackageSnapshotId.HasValue || lesson.Participants.Count == 0 || lesson.Participants.Any(p => p.MemberPackage == null) ? "Paket bağlantısı eksik. Eğitmenden kaydı düzenlemesini isteyin veya gerekçeyle reddedin." : lesson.Participants.Any(p => p.MemberPackage!.RemainingLessonCount <= 0) ? "Ders hakkı kalmayan paket var. Önce paket haklarını kontrol ediniz." : null,
                        PackageName = lesson.PackageSnapshot?.ProductName,
                        PackageCharges = lesson.Participants.Where(p => p.MemberPackage != null).OrderBy(p => p.Member.Name).Select(p => new LessonApprovalPackageDto { MemberName = (p.Member.Name + " " + p.Member.LastName).Trim(), PackageName = p.MemberPackage!.MemberPackageGroup.ProductName, RemainingLessons = p.MemberPackage.RemainingLessonCount, Attended = p.Attended }).ToList(),
                        CanCorrect = lesson.Status == LessonStatus.Approved,
                        LastReason = lesson.History.OrderByDescending(x => x.Revision).FirstOrDefault()?.Reason,
                        TeacherId = lesson.TeacherId,
                        TeacherName = $"{lesson.Teacher.User.Name} " + $"{lesson.Teacher.User.LastName}",
                        BranchName = lesson.CategoryBranch.Branch.Name,
                        CategoryName = lesson.CategoryBranch.Category.Category_L.FirstOrDefault(item => item.Language?.Code == "TR")?.Name ?? "Branş adı bulunamadı",
                        StartTime = lesson.StartTime,
                        EndTime = lesson.EndTime,
                        CreatedAt = lesson.CreatedAt,
                        Notes = lesson.Notes,
                        MemberNames = lesson.Participants
                            .OrderBy(item => item.Member.Name)
                            .ThenBy(item => item.Member.LastName)
                            .Select(item =>
                                $"{item.Member.Name} {item.Member.LastName}".Trim() + (item.Attended ? "" : " (katılmadı; hak işlenir)"))
                            .ToList()
                    }).ToList()
            };
        }

        public async Task<LessonApprovalResult> ApproveLessonsAsync(LessonApproveDto dto, int reviewerUserId)
        {
            if (dto.Lessons == null || dto.Lessons.Count == 0 || dto.Lessons.Count > 10 || dto.Lessons.Any(item =>
                    item == null || item.Id <= 0 || item.Revision < 0))
            {
                throw Validation(string.Empty, "Onaylamak için bu sayfadan en az bir ders seçiniz.");
            }

            if (dto.Lessons.Select(item => item.Id).Distinct().Count() != dto.Lessons.Count)
            {
                throw Validation(string.Empty, "Aynı ders birden fazla kez gönderilemez.");
            }

            return await _lessonDal.ApproveLessonsAsync(dto.Lessons.Select(item => (item.Id, item.Revision)).ToList(), reviewerUserId);
        }

        private static string RequireReason(string? value, string propertyName)
        {
            var reason = value?.Trim();
            if (string.IsNullOrWhiteSpace(reason) || reason.Length < 5 || reason.Length > 500)
                throw Validation(propertyName, "İşlem gerekçesini 5–500 karakter arasında giriniz.");
            return reason;
        }

        public async Task RejectLessonAsync(LessonRejectDto dto, int reviewerUserId)
        {
            if (dto.Id <= 0 || dto.Revision < 0) throw Validation("", "Geçersiz ders kaydı.");
            var reason = RequireReason(dto.Reason, nameof(dto.Reason));
            EnsureSaved(await _lessonDal.RejectLessonAsync(dto.Id, dto.Revision, reason, reviewerUserId));
        }

        public async Task CancelTeacherLessonAsync(TeacherLessonCancelDto dto, int teacherId)
        {
            if (dto.Id <= 0 || dto.Revision < 0) throw Validation("", "Geçersiz ders kaydı.");
            var reason = RequireReason(dto.Reason, nameof(dto.Reason));
            EnsureSaved(await _lessonDal.CancelTeacherLessonAsync(dto.Id, dto.Revision, reason, teacherId));
        }

        public async Task<AdminLessonCorrectionPageDto?> GetAdminLessonForCorrectionAsync(int id)
        {
            var lesson = await _lessonDal.GetAdminLessonForEditAsync(id);
            if (lesson == null) return null;
            var source = await GetTeacherLessonForEditAsync(lesson.TeacherId, id);
            if (source == null) return null;
            return new AdminLessonCorrectionPageDto
            {
                TeacherName = $"{lesson.Teacher.User.Name} {lesson.Teacher.User.LastName}".Trim(),
                Options = source.Options,
                CanEdit = lesson.Status == LessonStatus.Approved,
                Lesson = new AdminLessonCorrectionDto
                {
                    Id = id,
                    Revision = lesson.Revision,
                    PackageSnapshotId = source.Lesson.PackageSnapshotId, AbsentPackageIds = source.Lesson.AbsentPackageIds, AttendedPackageIds = source.Lesson.AttendedPackageIds, IsException = source.Lesson.IsException, ExceptionReason = source.Lesson.ExceptionReason,
                    LessonGroupId = source.Lesson.LessonGroupId,
                    CategoryBranchId = source.Lesson.CategoryBranchId,
                    StartTime = source.Lesson.StartTime,
                    DurationMinutes = source.Lesson.DurationMinutes,
                    MemberIds = source.Lesson.MemberIds,
                    Notes = source.Lesson.Notes
                }
            };
        }

        public async Task CorrectApprovedLessonAsync(AdminLessonCorrectionDto dto, int reviewerUserId)
        {
            if (dto.Id <= 0 || dto.Revision < 0) throw Validation("", "Geçersiz ders kaydı.");
            var reason = RequireReason(dto.ChangeReason, nameof(dto.ChangeReason));
            var current = await _lessonDal.GetAdminLessonForEditAsync(dto.Id);
            if (current == null) throw Validation("", "Ders kaydı bulunamadı.");
            var prepared = await PrepareLessonAsync(current.TeacherId, new TeacherLessonCreateDto
            {
                PackageSnapshotId = dto.PackageSnapshotId,
                    AbsentPackageIds = dto.AbsentPackageIds,
                    AttendedPackageIds = dto.AttendedPackageIds,
                    IsException = dto.IsException,
                    ExceptionReason = dto.ExceptionReason,
                    LessonGroupId = dto.LessonGroupId,
                    CategoryBranchId = dto.CategoryBranchId,
                StartTime = dto.StartTime,
                DurationMinutes = dto.DurationMinutes,
                MemberIds = dto.MemberIds,
                Notes = dto.Notes
            }, current.Id, enforceTeacherWindow: false);
            prepared.Lesson.Id = dto.Id;
            EnsureSaved(await _lessonDal.CorrectApprovedLessonAsync(prepared.Lesson,
                prepared.MemberIds, dto.Revision, reason, reviewerUserId));
        }

        public async Task<LessonHistoryPageDto?> GetLessonHistoryAsync(int id, int? teacherId, int page = 1)
        {
            var result = await _lessonDal.GetLessonHistoryAsync(id, teacherId, page);
            if (!result.HasValue) return null;
            return new LessonHistoryPageDto
            {
                PageNumber = result.Value.PageNumber,
                TotalCount = result.Value.TotalCount,
                Items = result.Value.Items.Select(item =>
                {
                    var before = string.IsNullOrEmpty(item.BeforeJson) ? new Dictionary<string, string?>() :
                        JsonSerializer.Deserialize<Dictionary<string, string?>>(item.BeforeJson)!;
                    var after = JsonSerializer.Deserialize<Dictionary<string, string?>>(item.AfterJson)!;
                    return new LessonHistoryDto
                    {
                        ActorName = item.ActorName,
                        PerformedAt = item.PerformedAt,
                        Revision = item.Revision,
                        Reason = item.Reason ?? (item.Action==LessonHistoryAction.Created?after.GetValueOrDefault("Ders notu"):null),
                        Action = item.Action switch
                        {
                            LessonHistoryAction.Created => "Ders oluşturuldu",
                            LessonHistoryAction.TeacherUpdated => "Eğitmen düzenledi",
                            LessonHistoryAction.TeacherCancelled => "Eğitmen iptal etti",
                            LessonHistoryAction.Approved => "Yönetici onayladı",
                            LessonHistoryAction.Rejected => "Yönetici reddetti",
                            LessonHistoryAction.AdminCorrected => "Yönetici onaylı kaydı düzeltti",
                            _ => "İşlem"
                        },
                        Changes = before.Keys.Union(after.Keys)
                            .Where(key => before.GetValueOrDefault(key) != after.GetValueOrDefault(key))
                            .Select(key => new LessonHistoryFieldDto
                            {
                                Field = key,
                                Before = before.GetValueOrDefault(key),
                                After = after.GetValueOrDefault(key)
                            }).ToList()
                    };
                }).ToList()
            };
        }

        private static string StatusText(LessonStatus status) => status switch
        {
            LessonStatus.Pending => "Onay bekliyor",
            LessonStatus.Approved => "Onaylandı",
            LessonStatus.Rejected => "Reddedildi",
            LessonStatus.Cancelled => "İptal edildi",
            _ => "Bilinmeyen"
        };

    }
}



