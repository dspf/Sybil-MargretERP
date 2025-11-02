using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;

namespace Sybil_MargretERP.Controllers.HRMS.EmployeeLifecycle
{
    public class EmployeeLifecycleController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmployeeLifecycleController> _logger;

        public EmployeeLifecycleController(ApplicationDbContext context, ILogger<EmployeeLifecycleController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Core Employee Data Management

        // GET: EmployeeLifecycle
        public async Task<IActionResult> Index()
        {
            var employees = await _context.Employees
                .Include(e => e.Company)
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .Include(e => e.EmployeeProfile)
                .Where(e => e.Status == EmployeeStatus.Active)
                .OrderBy(e => e.EmployeeNumber)
                .ToListAsync();

            return View(employees);
        }

        // GET: EmployeeLifecycle/Details/5
        public async Task<IActionResult> Details(Guid id)
        {
            var employee = await _context.Employees
                .Include(e => e.Company)
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .Include(e => e.EmployeeProfile)
                .Include(e => e.EmergencyContacts)
                .Include(e => e.EmployeeDocuments)
                .Include(e => e.EmployeeSkills)
                    .ThenInclude(es => es.Skill)
                .Include(e => e.EmployeeEducations)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            return View(employee);
        }

        // GET: EmployeeLifecycle/Create
        public async Task<IActionResult> Create()
        {
            await PopulateViewData();
            return View();
        }

        // POST: EmployeeLifecycle/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Employee employee)
        {
            if (ModelState.IsValid)
            {
                employee.Id = Guid.NewGuid();
                employee.EmployeeNumber = await GenerateEmployeeNumber();
                employee.FullName = $"{employee.FirstName} {employee.LastName}";
                employee.Status = EmployeeStatus.Active;
                employee.StatusEffectiveDate = DateTime.UtcNow;
                employee.CreatedBy = GetCurrentUserId();
                employee.ModifiedBy = GetCurrentUserId();

                _context.Add(employee);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Employee created successfully!";
                return RedirectToAction(nameof(Details), new { id = employee.Id });
            }

            await PopulateViewData();
            return View(employee);
        }

        // GET: EmployeeLifecycle/Edit/5
        public async Task<IActionResult> Edit(Guid id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null)
            {
                return NotFound();
            }

            await PopulateViewData();
            return View(employee);
        }

        // POST: EmployeeLifecycle/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, Employee employee)
        {
            if (id != employee.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    employee.FullName = $"{employee.FirstName} {employee.LastName}";
                    employee.ModifiedBy = GetCurrentUserId();
                    employee.ModifiedAt = DateTime.UtcNow;

                    _context.Update(employee);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Employee updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(employee.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Details), new { id = employee.Id });
            }

            await PopulateViewData();
            return View(employee);
        }

        #endregion

        #region 2. Employee Profile Management

        // GET: EmployeeLifecycle/Profile/5
        public async Task<IActionResult> Profile(Guid id)
        {
            var employee = await _context.Employees
                .Include(e => e.EmployeeProfile)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            // Create profile if it doesn't exist
            if (employee.EmployeeProfile == null)
            {
                employee.EmployeeProfile = new EmployeeProfile
                {
                    EmployeeId = employee.Id,
                    CreatedBy = GetCurrentUserId(),
                    ModifiedBy = GetCurrentUserId()
                };
                _context.EmployeeProfiles.Add(employee.EmployeeProfile);
                await _context.SaveChangesAsync();
            }

            return View(employee);
        }

        // POST: EmployeeLifecycle/Profile/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(Guid id, EmployeeProfile profile)
        {
            if (id != profile.EmployeeId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    profile.ModifiedBy = GetCurrentUserId();
                    profile.ModifiedAt = DateTime.UtcNow;

                    _context.Update(profile);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Employee profile updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeProfileExists(profile.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Profile), new { id = profile.EmployeeId });
            }

            var employee = await _context.Employees
                .Include(e => e.EmployeeProfile)
                .FirstOrDefaultAsync(e => e.Id == id);

            return View(employee);
        }

        #endregion

        #region 3. Emergency Contacts Management

        // GET: EmployeeLifecycle/EmergencyContacts/5
        public async Task<IActionResult> EmergencyContacts(Guid id)
        {
            var employee = await _context.Employees
                .Include(e => e.EmergencyContacts)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            ViewBag.EmployeeId = id;
            return View(employee.EmergencyContacts?.ToList() ?? new List<EmergencyContact>());
        }

        // GET: EmployeeLifecycle/AddEmergencyContact/5
        public IActionResult AddEmergencyContact(Guid employeeId)
        {
            ViewBag.EmployeeId = employeeId;
            return View();
        }

        // POST: EmployeeLifecycle/AddEmergencyContact
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddEmergencyContact(EmergencyContact contact)
        {
            if (ModelState.IsValid)
            {
                contact.Id = Guid.NewGuid();
                contact.CreatedBy = GetCurrentUserId();
                contact.ModifiedBy = GetCurrentUserId();

                _context.Add(contact);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Emergency contact added successfully!";
                return RedirectToAction(nameof(EmergencyContacts), new { id = contact.EmployeeId });
            }

            ViewBag.EmployeeId = contact.EmployeeId;
            return View(contact);
        }

        // POST: EmployeeLifecycle/DeleteEmergencyContact/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEmergencyContact(Guid id)
        {
            var contact = await _context.EmergencyContacts.FindAsync(id);
            if (contact == null)
            {
                return NotFound();
            }

            var employeeId = contact.EmployeeId;
            _context.EmergencyContacts.Remove(contact);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Emergency contact deleted successfully!";
            return RedirectToAction(nameof(EmergencyContacts), new { id = employeeId });
        }

        #endregion

        #region 4. Document Management

        // GET: EmployeeLifecycle/Documents/5
        public async Task<IActionResult> Documents(Guid id)
        {
            var employee = await _context.Employees
                .Include(e => e.EmployeeDocuments)
                    .ThenInclude(d => d.DocumentType)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            ViewBag.EmployeeId = id;
            ViewBag.DocumentTypes = new SelectList(await _context.DocumentTypes.Where(dt => dt.IsActive).ToListAsync(), "Id", "Name");
            return View(employee.EmployeeDocuments?.ToList() ?? new List<EmployeeDocument>());
        }

        // GET: EmployeeLifecycle/UploadDocument/5
        public async Task<IActionResult> UploadDocument(Guid employeeId)
        {
            ViewBag.EmployeeId = employeeId;
            ViewBag.DocumentTypes = new SelectList(await _context.DocumentTypes.Where(dt => dt.IsActive).ToListAsync(), "Id", "Name");
            return View();
        }

        // POST: EmployeeLifecycle/UploadDocument
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadDocument(EmployeeDocument document, IFormFile file)
        {
            if (ModelState.IsValid && file != null && file.Length > 0)
            {
                try
                {
                    // File upload logic
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "documents");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    document.Id = Guid.NewGuid();
                    document.StoragePath = $"/documents/{fileName}";
                    document.OriginalFilename = file.FileName;
                    document.MimeType = file.ContentType;
                    document.FileSizeBytes = file.Length;
                    document.Status = DocumentStatus.Valid;
                    document.UploadedBy = GetCurrentUserId();
                    document.CreatedBy = GetCurrentUserId();
                    document.ModifiedBy = GetCurrentUserId();

                    _context.Add(document);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Document uploaded successfully!";
                    return RedirectToAction(nameof(Documents), new { id = document.EmployeeId });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error uploading document");
                    ModelState.AddModelError("", "Error uploading document. Please try again.");
                }
            }

            ViewBag.EmployeeId = document.EmployeeId;
            ViewBag.DocumentTypes = new SelectList(await _context.DocumentTypes.Where(dt => dt.IsActive).ToListAsync(), "Id", "Name");
            return View(document);
        }

        // POST: EmployeeLifecycle/DeleteDocument/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDocument(Guid id)
        {
            var document = await _context.EmployeeDocuments.FindAsync(id);
            if (document == null)
            {
                return NotFound();
            }

            var employeeId = document.EmployeeId;

            try
            {
                // Delete physical file
                if (!string.IsNullOrEmpty(document.StoragePath))
                {
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", document.StoragePath.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                _context.EmployeeDocuments.Remove(document);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Document deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting document {DocumentId}", id);
                TempData["ErrorMessage"] = "Error deleting document. Please try again.";
            }

            return RedirectToAction(nameof(Documents), new { id = employeeId });
        }

        #endregion

        #region 5. Skills and Education Management

        // GET: EmployeeLifecycle/Skills/5
        public async Task<IActionResult> Skills(Guid id)
        {
            var employee = await _context.Employees
                .Include(e => e.EmployeeSkills)
                    .ThenInclude(es => es.Skill)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            ViewBag.EmployeeId = id;
            ViewBag.Skills = new SelectList(await _context.SkillMasters.Where(s => s.IsActive).ToListAsync(), "Id", "Name");
            return View(employee.EmployeeSkills?.ToList() ?? new List<EmployeeSkill>());
        }

        // GET: EmployeeLifecycle/AddSkill/5
        public async Task<IActionResult> AddSkill(Guid employeeId)
        {
            ViewBag.EmployeeId = employeeId;
            ViewBag.Skills = new SelectList(await _context.SkillMasters.Where(s => s.IsActive).ToListAsync(), "Id", "Name");
            return View();
        }

        // POST: EmployeeLifecycle/AddSkill
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSkill(EmployeeSkill employeeSkill)
        {
            if (ModelState.IsValid)
            {
                employeeSkill.Id = Guid.NewGuid();
                employeeSkill.CreatedBy = GetCurrentUserId();
                employeeSkill.ModifiedBy = GetCurrentUserId();

                _context.Add(employeeSkill);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Skill added successfully!";
                return RedirectToAction(nameof(Skills), new { id = employeeSkill.EmployeeId });
            }

            ViewBag.EmployeeId = employeeSkill.EmployeeId;
            ViewBag.Skills = new SelectList(await _context.SkillMasters.Where(s => s.IsActive).ToListAsync(), "Id", "Name");
            return View(employeeSkill);
        }

        // GET: EmployeeLifecycle/Education/5
        public async Task<IActionResult> Education(Guid id)
        {
            var employee = await _context.Employees
                .Include(e => e.EmployeeEducations)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            ViewBag.EmployeeId = id;
            return View(employee.EmployeeEducations?.ToList() ?? new List<EmployeeEducation>());
        }

        // GET: EmployeeLifecycle/AddEducation/5
        public IActionResult AddEducation(Guid employeeId)
        {
            ViewBag.EmployeeId = employeeId;
            return View();
        }

        // POST: EmployeeLifecycle/AddEducation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddEducation(EmployeeEducation education)
        {
            if (ModelState.IsValid)
            {
                education.Id = Guid.NewGuid();
                education.CreatedBy = GetCurrentUserId();
                education.ModifiedBy = GetCurrentUserId();

                _context.Add(education);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Education record added successfully!";
                return RedirectToAction(nameof(Education), new { id = education.EmployeeId });
            }

            ViewBag.EmployeeId = education.EmployeeId;
            return View(education);
        }

        // POST: EmployeeLifecycle/DeleteSkill/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSkill(Guid id)
        {
            var skill = await _context.EmployeeSkills
                .Include(es => es.Skill)
                .FirstOrDefaultAsync(es => es.Id == id);

            if (skill == null)
            {
                return NotFound();
            }

            var employeeId = skill.EmployeeId;
            _context.EmployeeSkills.Remove(skill);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Skill removed successfully!";
            return RedirectToAction(nameof(Skills), new { id = employeeId });
        }

        // POST: EmployeeLifecycle/DeleteEducation/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEducation(Guid id)
        {
            var education = await _context.EmployeeEducations.FindAsync(id);
            if (education == null)
            {
                return NotFound();
            }

            var employeeId = education.EmployeeId;
            _context.EmployeeEducations.Remove(education);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Education record deleted successfully!";
            return RedirectToAction(nameof(Education), new { id = employeeId });
        }

        #endregion

        #region 6. Onboarding Management

        // GET: EmployeeLifecycle/Onboarding/5
        public async Task<IActionResult> Onboarding(Guid id)
        {
            var employee = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            var onboarding = await _context.EmployeeOnboardings
                .Include(eo => eo.Template)
                .Include(eo => eo.TaskStatuses)
                    .ThenInclude(ts => ts.Task)
                .FirstOrDefaultAsync(eo => eo.EmployeeId == id);

            ViewBag.Employee = employee;
            ViewBag.OnboardingTemplates = new SelectList(
                await _context.OnboardingTemplates
                    .Where(ot => ot.IsActive &&
                                (ot.CompanyId == employee.CompanyId) &&
                                (ot.DepartmentId == null || ot.DepartmentId == employee.CurrentDepartmentId) &&
                                (ot.DesignationId == null || ot.DesignationId == employee.CurrentDesignationId))
                    .ToListAsync(),
                "Id", "Name");

            return View(onboarding);
        }

        // POST: EmployeeLifecycle/StartOnboarding
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartOnboarding(Guid employeeId, Guid templateId)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            var template = await _context.OnboardingTemplates
                .Include(t => t.OnboardingTasks)
                .FirstOrDefaultAsync(t => t.Id == templateId);

            if (employee == null || template == null)
            {
                return NotFound();
            }

            var onboarding = new EmployeeOnboarding
            {
                Id = Guid.NewGuid(),
                EmployeeId = employeeId,
                TemplateId = templateId,
                StartDate = DateTime.UtcNow,
                Status = OnboardingStatus.InProgress,
                CreatedBy = GetCurrentUserId(),
                ModifiedBy = GetCurrentUserId()
            };

            _context.EmployeeOnboardings.Add(onboarding);

            // Create task statuses for all template tasks
            foreach (var task in template.OnboardingTasks.OrderBy(t => t.TaskOrder))
            {
                var taskStatus = new OnboardingTaskStatus
                {
                    Id = Guid.NewGuid(),
                    EmployeeOnboardingId = onboarding.Id,
                    TaskId = task.Id,
                    Status = Models.HRMS.TaskStatus.Pending,
                    CreatedBy = GetCurrentUserId(),
                    ModifiedBy = GetCurrentUserId()
                };
                _context.OnboardingTaskStatuses.Add(taskStatus);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Onboarding process started successfully!";
            return RedirectToAction(nameof(Onboarding), new { id = employeeId });
        }

        #region 6. Onboarding Management Helper Methods

        private async Task<List<ActivityItem>> GetRecentActivities(EmployeeOnboarding onboarding)
        {
            var activities = new List<ActivityItem>();

            if (onboarding != null)
            {
                // Add onboarding start
                activities.Add(new ActivityItem
                {
                    Title = "Onboarding Started",
                    Description = $"Onboarding process initiated with template: {onboarding.Template?.Name}",
                    Timestamp = onboarding.StartDate,
                    Color = "primary"
                });

                // Add task completions
                var completedTasks = await _context.OnboardingTaskStatuses
                    .Include(ts => ts.Task)
                    .Where(ts => ts.EmployeeOnboardingId == onboarding.Id && ts.CompletionDate.HasValue)
                    .OrderByDescending(ts => ts.CompletionDate)
                    .ToListAsync();

                foreach (var task in completedTasks)
                {
                    activities.Add(new ActivityItem
                    {
                        Title = "Task Completed",
                        Description = $"Completed: {task.Task.Name}",
                        Timestamp = task.CompletionDate.Value,
                        Color = "success"
                    });
                }

                // Add task assignments
                var assignedTasks = await _context.OnboardingTaskStatuses
                    .Include(ts => ts.Task)
                    .Include(ts => ts.AssignedToEmployee)
                    .Where(ts => ts.EmployeeOnboardingId == onboarding.Id && ts.AssignedToEmployee != null)
                    .OrderByDescending(ts => ts.ModifiedAt)
                    .ToListAsync();

                foreach (var task in assignedTasks)
                {
                    activities.Add(new ActivityItem
                    {
                        Title = "Task Assigned",
                        Description = $"{task.Task.Name} assigned to {task.AssignedToEmployee.FullName}",
                        Timestamp = task.ModifiedAt,
                        Color = "info"
                    });
                }
            }

            return activities.OrderByDescending(a => a.Timestamp).ToList();
        }

        private class ActivityItem
        {
            public string? Title { get; set; }
            public string? Description { get; set; }
            public string? TaskName { get; set; }
            public DateTime? Timestamp { get; set; }
            public string? Color { get; set; }
        }

        #endregion

        #endregion

        #region 7. Mobility Management (Promotions & Transfers)

        // GET: EmployeeLifecycle/Promotions/5
        public async Task<IActionResult> Promotions(Guid id)
        {
            var promotions = await _context.Promotions
                .Include(p => p.OldDesignation)
                .Include(p => p.NewDesignation)
                .Include(p => p.OldDepartment)
                .Include(p => p.NewDepartment)
                .Where(p => p.EmployeeId == id)
                .OrderByDescending(p => p.EffectiveDate)
                .ToListAsync();

            ViewBag.EmployeeId = id;
            return View(promotions);
        }

        // GET: EmployeeLifecycle/CreatePromotion/5
        public async Task<IActionResult> CreatePromotion(Guid employeeId)
        {
            var employee = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .FirstOrDefaultAsync(e => e.Id == employeeId);

            if (employee == null)
            {
                return NotFound();
            }

            ViewBag.Employee = employee;
            ViewBag.Designations = new SelectList(await _context.Designations.Where(d => d.Status == Status.Active).ToListAsync(), "Id", "Name");
            ViewBag.Departments = new SelectList(await _context.Departments.Where(d => d.Status == Status.Active).ToListAsync(), "Id", "Name");
            ViewBag.CareerLevels = new SelectList(await _context.CareerLevels.Where(cl => cl.IsActive).ToListAsync(), "Id", "Name");

            return View();
        }

        // POST: EmployeeLifecycle/CreatePromotion
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePromotion(Promotion promotion)
        {
            if (ModelState.IsValid)
            {
                promotion.Id = Guid.NewGuid();
                promotion.Status = WorkflowStatus.Proposed;
                promotion.CreatedBy = GetCurrentUserId();
                promotion.ModifiedBy = GetCurrentUserId();

                _context.Add(promotion);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Promotion request created successfully!";
                return RedirectToAction(nameof(Promotions), new { id = promotion.EmployeeId });
            }

            await PopulatePromotionViewData(promotion.EmployeeId);
            return View(promotion);
        }

        // GET: EmployeeLifecycle/Transfers/5
        public async Task<IActionResult> Transfers(Guid id)
        {
            var transfers = await _context.Transfers
                .Include(t => t.OldDepartment)
                .Include(t => t.NewDepartment)
                .Include(t => t.OldLocation)
                .Include(t => t.NewLocation)
                .Where(t => t.EmployeeId == id)
                .OrderByDescending(t => t.EffectiveDate)
                .ToListAsync();

            ViewBag.EmployeeId = id;
            return View(transfers);
        }

        #endregion

        #region 8. Exit Management

        // GET: EmployeeLifecycle/ExitManagement/5
        public async Task<IActionResult> ExitManagement(Guid id)
        {
            var employee = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            var resignation = await _context.EmployeeResignations
                .Include(er => er.ResignationType)
                .Include(er => er.ExitInterviews)
                .Include(er => er.FnfCalculations)
                .FirstOrDefaultAsync(er => er.EmployeeId == id && er.ClearanceStatus != ClearanceStatus.Completed);

            ViewBag.Employee = employee;
            ViewBag.ResignationTypes = new SelectList(await _context.ResignationTypes.Where(rt => rt.IsActive).ToListAsync(), "Id", "Name");

            return View(resignation);
        }

        // POST: EmployeeLifecycle/InitiateResignation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InitiateResignation(EmployeeResignation resignation)
        {
            if (ModelState.IsValid)
            {
                resignation.Id = Guid.NewGuid();
                resignation.ClearanceStatus = ClearanceStatus.Pending;
                resignation.ExitInterviewCompleted = false;
                resignation.CreatedBy = GetCurrentUserId();
                resignation.ModifiedBy = GetCurrentUserId();

                // Update employee status
                var employee = await _context.Employees.FindAsync(resignation.EmployeeId);
                if (employee != null)
                {
                    employee.Status = EmployeeStatus.OnNotice;
                    employee.StatusEffectiveDate = DateTime.UtcNow;
                    employee.ModifiedBy = GetCurrentUserId();
                    employee.ModifiedAt = DateTime.UtcNow;
                }

                _context.Add(resignation);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Resignation process initiated successfully!";
                return RedirectToAction(nameof(ExitManagement), new { id = resignation.EmployeeId });
            }

            await PopulateExitManagementViewData(resignation.EmployeeId);
            return View("ExitManagement", resignation);
        }



        #region 8. Exit Management Helper Methods

        private async Task<List<ActivityItem>> GetExitTimeline(EmployeeResignation resignation)
        {
            var activities = new List<ActivityItem>();

            if (resignation != null)
            {
                activities.Add(new ActivityItem
                {
                    Title = "Resignation Submitted",
                    Description = $"Resignation type: {resignation.ResignationType?.Name}",
                    Timestamp = resignation.ResignationDate,
                    Color = "primary"
                });

                // Get exit interviews
                var exitInterviews = await _context.ExitInterviews
                    .Include(ei => ei.Interviewer)
                    .Where(ei => ei.ResignationId == resignation.Id)
                    .OrderByDescending(ei => ei.ConductedDate)
                    .ToListAsync();

                foreach (var interview in exitInterviews)
                {
                    activities.Add(new ActivityItem
                    {
                        Title = "Exit Interview Conducted",
                        Description = $"Conducted by: {interview.Interviewer?.FullName}",
                        Timestamp = interview.ConductedDate,
                        Color = "success"
                    });
                }

                // Get FNF calculations
                var fnfCalculations = await _context.FnfCalculations
                    .Where(fnf => fnf.ResignationId == resignation.Id)
                    .OrderByDescending(fnf => fnf.CreatedAt)
                    .ToListAsync();

                foreach (var fnf in fnfCalculations)
                {
                    activities.Add(new ActivityItem
                    {
                        Title = "FNF Calculation Completed",
                        Description = $"Amount: R {fnf.NetPayable:N2}",
                        Timestamp = fnf.CreatedAt,
                        Color = "info"
                    });
                }

                activities.Add(new ActivityItem
                {
                    Title = "Last Working Day",
                    Description = "Employee's final day of employment",
                    Timestamp = resignation.ResignationDate,
                    Color = "warning"
                });
            }

            return activities.OrderByDescending(a => a.Timestamp).ToList();
        }

        private int GetChecklistProgress(EmployeeResignation resignation)
        {
            int completedItems = 0;
            int totalItems = 6;

            if (resignation.ExitInterviewCompleted) completedItems++;
            if (resignation.ClearanceStatus == ClearanceStatus.Completed) completedItems++;

            var hasFnf = _context.FnfCalculations.Any(fnf => fnf.ResignationId == resignation.Id);
            if (hasFnf) completedItems++;

            // These would typically come from a separate checklist table
            // For demo, we'll assume some are completed based on other factors
            // Add additional checks as needed

            return (int)((double)completedItems / totalItems * 100);
        }

        #endregion

        #endregion

        #region Helper Methods

        private bool EmployeeExists(Guid id)
        {
            return _context.Employees.Any(e => e.Id == id);
        }

        private bool EmployeeProfileExists(Guid id)
        {
            return _context.EmployeeProfiles.Any(ep => ep.Id == id);
        }

        private async Task<string> GenerateEmployeeNumber()
        {
            var lastEmployee = await _context.Employees
                .OrderByDescending(e => e.EmployeeNumber)
                .FirstOrDefaultAsync();

            if (lastEmployee == null || string.IsNullOrEmpty(lastEmployee.EmployeeNumber))
            {
                return "EMP00001";
            }

            var numberPart = lastEmployee.EmployeeNumber.Replace("EMP", "");
            if (int.TryParse(numberPart, out int lastNumber))
            {
                return $"EMP{(lastNumber + 1).ToString("D5")}";
            }

            return $"EMP{DateTime.Now:yyyyMMddHHmmss}";
        }

        private async Task PopulateViewData()
        {
            ViewBag.Companies = new SelectList(await _context.Companies.Where(c => c.Status == Status.Active).ToListAsync(), "Id", "LegalName");
            ViewBag.Departments = new SelectList(await _context.Departments.Where(d => d.Status == Status.Active).ToListAsync(), "Id", "Name");
            ViewBag.Designations = new SelectList(await _context.Designations.Where(d => d.Status == Status.Active).ToListAsync(), "Id", "Name");
            ViewBag.Employees = new SelectList(await _context.Employees.Where(e => e.Status == EmployeeStatus.Active).ToListAsync(), "Id", "FullName");
        }

        private async Task PopulatePromotionViewData(Guid employeeId)
        {
            var employee = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .FirstOrDefaultAsync(e => e.Id == employeeId);

            ViewBag.Employee = employee;
            ViewBag.Designations = new SelectList(await _context.Designations.Where(d => d.Status == Status.Active).ToListAsync(), "Id", "Name");
            ViewBag.Departments = new SelectList(await _context.Departments.Where(d => d.Status == Status.Active).ToListAsync(), "Id", "Name");
            ViewBag.CareerLevels = new SelectList(await _context.CareerLevels.Where(cl => cl.IsActive).ToListAsync(), "Id", "Name");
        }

        private async Task PopulateExitManagementViewData(Guid employeeId)
        {
            var employee = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .FirstOrDefaultAsync(e => e.Id == employeeId);

            ViewBag.Employee = employee;
            ViewBag.ResignationTypes = new SelectList(await _context.ResignationTypes.Where(rt => rt.IsActive).ToListAsync(), "Id", "Name");
        }

        private Guid GetCurrentUserId()
        {
            // Implement your logic to get current user ID
            // This could be from claims, session, etc.
            return Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        }

        #endregion
    }

    #region View Models

    public class CreateEmployeeRequest
    {
        [Required]
        public string EmployeeNumber { get; set; }

        [Required]
        [EmailAddress]
        public string WorkEmail { get; set; }

        public string CompanyEmailAlias { get; set; }

        [Required]
        public string FirstName { get; set; }

        public string MiddleName { get; set; }

        [Required]
        public string LastName { get; set; }

        [Required]
        public EmploymentType EmploymentType { get; set; }

        [Required]
        public DateTime JoiningDate { get; set; }

        public DateTime? ProbationEndDate { get; set; }

        [Required]
        public DateTime DateOfBirth { get; set; }

        [Required]
        public string Nationality { get; set; }

        public string SAIdNumber { get; set; }

        public TaxStatus TaxStatus { get; set; }

        public UIFStatus UIFStatus { get; set; }

        public string EmploymentEquityRace { get; set; }

        public DisabilityStatus DisabilityStatus { get; set; }

        public string DisabilityDetails { get; set; }

        public bool UnionMembership { get; set; }

        public Guid? ReportingManagerId { get; set; }

        [Required]
        public Guid CompanyId { get; set; }

        public Guid? CurrentDepartmentId { get; set; }

        public Guid? CurrentDesignationId { get; set; }
    }

    #endregion
}