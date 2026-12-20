using AutoMapper;
using BusinessLayer.Abstract;
using BusinessLayer.DTOs.Teacher;
using DataAccessLayer.Abstract;
using EntityLayer.Concrete;
using FluentValidation;
using FluentValidation.Results;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BusinessLayer.Concrete
{
    public class TeacherManager : GenericManager<Teacher>, ITeacherService
    {
        private readonly ITeacherDal _teacherDal;
        private readonly IMapper _mapper;
        private readonly IUserDal _userDal;
        private readonly ICategoryDal _categoryDal;
        private readonly IBranchDal _branchDal;
        private readonly IValidator<TeacherAddDto> _addValidator;

        public TeacherManager(ITeacherDal teacherDal, IMapper mapper, IUserDal userDal, ICategoryDal categoryDal, IBranchDal branchDal,
                IValidator<TeacherAddDto> addValidator): base(teacherDal)
        {
            _teacherDal = teacherDal;
            _mapper = mapper;
            _userDal = userDal;
            _categoryDal = categoryDal;
            _branchDal = branchDal;
            _addValidator = addValidator;
        }

        public async Task AddTeacherAsync(TeacherAddDto dto)
        {
            var normalized = new TeacherAddDto
            {
                Name = dto.Name?.Trim() ?? string.Empty,
                LastName = dto.LastName?.Trim() ?? string.Empty,
                Mail = dto.Mail?.Trim().ToLowerInvariant() ?? string.Empty,
                Password = dto.Password,
                PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null: Regex.Replace(dto.PhoneNumber, @"[\s().-]", ""),
                ImageFile = dto.ImageFile,
                Image = dto.Image,
                CategoryIds = dto.CategoryIds?.Distinct().ToList() ?? new(),
                BranchIds = dto.BranchIds?.Distinct().ToList() ?? new()
            };

            var validation = await _addValidator.ValidateAsync(normalized);

            if (!validation.IsValid)
                throw new ValidationException(validation.Errors);

            var errors = new List<ValidationFailure>();

            if (await _userDal.ExistsByEmailAsync(normalized.Mail))
            {
                errors.Add(new ValidationFailure(nameof(normalized.Mail), "Bu e-posta adresiyle kayıtlı bir hesap zaten var."));
            }

            var categories = await _categoryDal.GetAllAsync();
            var activeCategoryIds = categories.Where(category => category.Active && !categories.Any(child=>child.ParentCategoryId==category.Id)).Select(category => category.Id).ToHashSet();

            if (normalized.CategoryIds.Any(id => !activeCategoryIds.Contains(id)))
            {
                errors.Add(new ValidationFailure(nameof(normalized.CategoryIds),"Aktif bir alt branş seçiniz; alt kategorisi olan ana kategoriye eğitmen atanamaz."));
            }

            var branches = await _branchDal.GetAllAsync();
            var activeBranchIds = branches.Where(branch => branch.Active).Select(branch => branch.Id).ToHashSet();

            if (normalized.BranchIds.Any(id => !activeBranchIds.Contains(id)))
            {
                errors.Add(new ValidationFailure(nameof(normalized.BranchIds),"Seçilen şubelerden biri bulunamadı veya pasif."));
            }

            if (errors.Count > 0)
                throw new ValidationException(errors);

            var user = new User
            {
                Name = normalized.Name,
                LastName = normalized.LastName,
                Mail = normalized.Mail,
                Password = normalized.Password,
                PhoneNumber = normalized.PhoneNumber,
                UserCreatedDate = DateTime.UtcNow,
                Active = true,
                UserRoleId = 2
            };

            var teacher = new Teacher
            {
                Image = normalized.Image,
                Active = true
            };

            await _teacherDal.AddTeacherWithRelationsAsync(
                user,
                teacher,
                normalized.CategoryIds,
                normalized.BranchIds);
        }

        public async Task<(List<TeacherListDto> Items, int TotalCount, int PageNumber)> GetAdminTeacherListAsync(string? search, bool? active, int page, int pageSize)
        {
            var result = await _teacherDal.GetAdminTeachersPageAsync(search, active, page, pageSize);
            return (_mapper.Map<List<TeacherListDto>>(result.Items), result.TotalCount, result.PageNumber);
        }

        public async Task<TeacherUpdateDto> GetTeacherForUpdateAsync(int id)
        {
            var teacher = await _teacherDal.GetTeacherWithRelationsAsync(id);
            if (teacher == null) return null;

            var dto=_mapper.Map<TeacherUpdateDto>(teacher);dto.CategoryIds=teacher.CategoryTeachers.Where(r=>r.Active).Select(r=>r.CategoryId).Distinct().ToList();dto.BranchIds=teacher.TeacherBranches.Where(r=>r.Active).Select(r=>r.BranchId).Distinct().ToList();return dto;
        }
       
        public async Task UpdateTeacherAsync(TeacherUpdateDto dto){
            var teacher=await _teacherDal.GetTeacherWithRelationsAsync(dto.Id);if(teacher==null)throw new KeyNotFoundException("Eğitmen bulunamadı.");var categories=await _categoryDal.GetAllAsync();var ids=dto.CategoryIds?.Distinct().ToList()??new();var branches=dto.BranchIds?.Distinct().ToList()??new();
            if(ids.Count==0||ids.Any(id=>!categories.Any(c=>c.Id==id&&c.Active&&!categories.Any(child=>child.ParentCategoryId==c.Id))))throw new ValidationException(new[]{new ValidationFailure("CategoryIds","Aktif alt branş seçiniz; ana kategoriye eğitmen atanamaz.")});
            var available=await _branchDal.GetAllAsync();if(branches.Count==0||branches.Any(id=>!available.Any(b=>b.Id==id&&b.Active)))throw new ValidationException(new[]{new ValidationFailure("BranchIds","Aktif şube seçiniz.")});
            teacher.User.Name=dto.Name;teacher.User.LastName=dto.LastName;teacher.User.Mail=dto.Mail;teacher.User.PhoneNumber=dto.PhoneNumber;await _teacherDal.UpdateTeacherRelationsAsync(teacher,ids,branches);
        }

        public async Task SetTeacherActiveAsync(int id, bool active)
        {
            if (id <= 0 || !await _teacherDal.SetActiveAsync(id, active))
                throw new KeyNotFoundException("Eğitmen bulunamadı.");
        }

        public Task<int?> GetActiveTeacherIdByUserIdAsync(int userId)
        {
            return _teacherDal.GetActiveTeacherIdByUserIdAsync(userId);
        }



        //WEB SITE
        public async Task<List<TeacherListForWebsiteDto>> GetTeacherListForWebsiteAsync()
        {
            var teachers = await _teacherDal.GetTeachersWithUserBranchAndSkillsAsync(t => t.Active);

            var result = _mapper.Map<List<TeacherListForWebsiteDto>>(teachers);

            return result;
        }

    }
}
