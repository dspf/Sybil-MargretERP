using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Controllers.Books.SybilDrive;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.Books.FileManagement;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FileShare = Sybil_MargretERP.Models.Books.FileManagement.FileShare;

namespace Sybil_MargretERP.Controllers.Books.DocumentManagement
{
    public class ShareController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ShareController> _logger;

        public ShareController(ApplicationDbContext context, ILogger<ShareController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Sharing Interface (Frappe Drive Pattern)

        // GET: Share/Index/5 - Sharing dialog like Frappe Drive
        // In your ShareController - update the Index method with detailed logging
        public async Task<IActionResult> Index(Guid id)
        {
            _logger.LogInformation("=== SHARE INDEX STARTED ===");
            _logger.LogInformation("Received file ID: {FileId}", id);
            _logger.LogInformation("Request URL: {Url}", HttpContext.Request.Path);
            _logger.LogInformation("Query String: {QueryString}", HttpContext.Request.QueryString);

            try
            {
                _logger.LogInformation("Searching for file with ID: {FileId}", id);

                var file = await _context.DriveFiles
                    .Include(f => f.Owner)
                    .Include(f => f.FileShares)
                        .ThenInclude(fs => fs.SharedWithUser)
                    .Include(f => f.FileShares)
                        .ThenInclude(fs => fs.SharedWithRole)
                    .Include(f => f.FileShares)
                        .ThenInclude(fs => fs.SharedBy)
                    .FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);

                if (file == null)
                {
                    _logger.LogWarning("FILE NOT FOUND: No file found with ID {FileId}", id);

                    // Log all available files for debugging
                    var allFiles = await _context.DriveFiles
                        .Where(f => !f.IsDeleted)
                        .Select(f => new { f.Id, f.FileName, f.IsDeleted })
                        .Take(10)
                        .ToListAsync();

                    _logger.LogInformation("Available files (first 10): {Files}",
                        System.Text.Json.JsonSerializer.Serialize(allFiles));

                    TempData["ErrorMessage"] = "File not found.";
                    return RedirectToAction("Index", "Drive");
                }

                _logger.LogInformation("File found: {FileName} (ID: {FileId})", file.FileName, file.Id);
                _logger.LogInformation("File Owner: {OwnerId}", file.OwnerId);

                // Check permissions
                if (!await HasFileAccess(id, FileAccessLevel.Share))
                {
                    _logger.LogWarning("User doesn't have share permission for file: {FileId}", id);
                    TempData["ErrorMessage"] = "You don't have permission to share this file.";
                    return RedirectToAction("Index", "Drive");
                }

                await PopulateShareViewData();

                var viewModel = new ShareIndexViewModel
                {
                    CurrentFolderId = file.ParentFolderId,
                    File = file,
                    CreateShareModel = new CreateShareViewModel { FileId = id }
                };

                _logger.LogInformation("Returning share view for file: {FileName}", file.FileName);
                _logger.LogInformation("ViewModel CreateShareModel.FileId: {FileId}", viewModel.CreateShareModel.FileId);

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Share/Index for file ID: {FileId}", id);
                TempData["ErrorMessage"] = "Error loading file sharing page.";
                return RedirectToAction("Index", "Drive");
            }
        }

        // POST: Share/Create - Create share like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
    [FromForm] Guid FileId,
    [FromForm] string SharedWithUserId = null,
    [FromForm] string SharedWithRoleId = null,
    [FromForm] bool IsPublic = false,
    [FromForm] bool EveryOne = false,
    [FromForm] bool CanRead = true,
    [FromForm] bool CanWrite = false,
    [FromForm] bool CanShare = false,
    [FromForm] bool CanDelete = false,
    [FromForm] DateTime? ExpiresAt = null)
        {
            _logger.LogInformation("=== SHARE CREATE (INDIVIDUAL PARAMETERS) ===");
            _logger.LogInformation("FileId: {FileId}", FileId);
            _logger.LogInformation("SharedWithUserId: {UserId}", SharedWithUserId);
            _logger.LogInformation("SharedWithRoleId: {RoleId}", SharedWithRoleId);
            _logger.LogInformation("IsPublic: {IsPublic}, EveryOne: {EveryOne}", IsPublic, EveryOne);
            _logger.LogInformation("Permissions - Read: {Read}, Write: {Write}, Share: {Share}, Delete: {Delete}",
                CanRead, CanWrite, CanShare, CanDelete);
            _logger.LogInformation("ExpiresAt: {ExpiresAt}", ExpiresAt);

            // Log all form data
            _logger.LogInformation("=== RAW FORM DATA ===");
            foreach (var key in HttpContext.Request.Form.Keys)
            {
                _logger.LogInformation("Form['{Key}'] = '{Value}'", key, HttpContext.Request.Form[key]);
            }

            try
            {
                // Check if file exists
                var file = await _context.DriveFiles
                    .FirstOrDefaultAsync(f => f.Id == FileId && !f.IsDeleted);

                if (file == null)
                {
                    _logger.LogError("FILE NOT FOUND: {FileId}", FileId);
                    TempData["ErrorMessage"] = "File not found.";
                    return RedirectToAction(nameof(Index), new { id = FileId });
                }

                // Check share permission
                if (!await HasFileAccess(FileId, FileAccessLevel.Share))
                {
                    _logger.LogWarning("User doesn't have share permission for file: {FileId}", FileId);
                    TempData["ErrorMessage"] = "You don't have permission to share this file.";
                    return RedirectToAction(nameof(Index), new { id = FileId });
                }

                // Validate that at least one sharing option is selected
                if (string.IsNullOrEmpty(SharedWithUserId) &&
                    string.IsNullOrEmpty(SharedWithRoleId) &&
                    !IsPublic && !EveryOne)
                {
                    TempData["ErrorMessage"] = "Please select at least one sharing option (User, Role, Public, or Everyone).";
                    return RedirectToAction(nameof(Index), new { id = FileId });
                }

                var currentUserId = GetCurrentUserId();
                var sharesCreated = new List<FileShare>();

                // Share with specific user
                if (!string.IsNullOrEmpty(SharedWithUserId))
                {
                    // Check if share already exists
                    var existingUserShare = await _context.FileShares
                        .FirstOrDefaultAsync(fs => fs.FileId == FileId &&
                                                 fs.SharedWithUserId == SharedWithUserId &&
                                                 !fs.IsPublic && !fs.EveryOne);

                    if (existingUserShare != null)
                    {
                        _logger.LogInformation("Updating existing share for user: {UserId}", SharedWithUserId);
                        existingUserShare.CanRead = CanRead;
                        existingUserShare.CanWrite = CanWrite;
                        existingUserShare.CanShare = CanShare;
                        existingUserShare.CanDelete = CanDelete;
                        existingUserShare.ExpiresAt = ExpiresAt;
                        existingUserShare.SharedAt = DateTime.UtcNow;
                    }
                    else
                    {
                        var userShare = new FileShare
                        {
                            Id = Guid.NewGuid(),
                            FileId = FileId,
                            SharedWithUserId = SharedWithUserId,
                            CanRead = CanRead,
                            CanWrite = CanWrite,
                            CanShare = CanShare,
                            CanDelete = CanDelete,
                            IsPublic = false,
                            EveryOne = false,
                            SharedById = currentUserId,
                            SharedAt = DateTime.UtcNow,
                            ExpiresAt = ExpiresAt
                        };
                        _context.FileShares.Add(userShare);
                        sharesCreated.Add(userShare);
                    }
                }

                // Share with role
                if (!string.IsNullOrEmpty(SharedWithRoleId))
                {
                    var roleShare = new FileShare
                    {
                        Id = Guid.NewGuid(),
                        FileId = FileId,
                        SharedWithRoleId = SharedWithRoleId,
                        CanRead = CanRead,
                        CanWrite = CanWrite,
                        CanShare = CanShare,
                        CanDelete = CanDelete,
                        IsPublic = false,
                        EveryOne = false,
                        SharedById = currentUserId,
                        SharedAt = DateTime.UtcNow,
                        ExpiresAt = ExpiresAt
                    };
                    _context.FileShares.Add(roleShare);
                    sharesCreated.Add(roleShare);
                }

                // Public share
                if (IsPublic)
                {
                    var publicShare = new FileShare
                    {
                        Id = Guid.NewGuid(),
                        FileId = FileId,
                        IsPublic = true,
                        EveryOne = false,
                        CanRead = true, // Public shares typically only have read access
                        CanWrite = false,
                        CanShare = false,
                        CanDelete = false,
                        SharedById = currentUserId,
                        SharedAt = DateTime.UtcNow,
                        ExpiresAt = ExpiresAt
                    };
                    _context.FileShares.Add(publicShare);
                    sharesCreated.Add(publicShare);
                }

                // Share with everyone
                if (EveryOne)
                {
                    var everyoneShare = new FileShare
                    {
                        Id = Guid.NewGuid(),
                        FileId = FileId,
                        EveryOne = true,
                        IsPublic = false,
                        CanRead = CanRead,
                        CanWrite = CanWrite,
                        CanShare = CanShare,
                        CanDelete = CanDelete,
                        SharedById = currentUserId,
                        SharedAt = DateTime.UtcNow,
                        ExpiresAt = ExpiresAt
                    };
                    _context.FileShares.Add(everyoneShare);
                    sharesCreated.Add(everyoneShare);
                }

                await _context.SaveChangesAsync();

                // Log activity for each share created
                foreach (var share in sharesCreated)
                {
                    await LogFileActivity(FileId, "File Shared",
                        $"File shared with permissions: Read={share.CanRead}, Write={share.CanWrite}, Share={share.CanShare}, Delete={share.CanDelete}");
                }

                TempData["SuccessMessage"] = "File shared successfully!";
                return RedirectToAction(nameof(Index), new { id = FileId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SHARE CREATE ERROR: {Message}", ex.Message);
                TempData["ErrorMessage"] = $"Error sharing file: {ex.Message}";
                return RedirectToAction(nameof(Index), new { id = FileId });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(Guid shareId, UpdateShareViewModel model)
        {
            try
            {
                var share = await _context.FileShares
                    .Include(fs => fs.File)
                    .Include(fs => fs.SharedWithUser)
                    .Include(fs => fs.SharedWithRole)
                    .FirstOrDefaultAsync(fs => fs.Id == shareId);

                if (share == null)
                {
                    TempData["ErrorMessage"] = "Share not found.";
                    return RedirectToAction("Index", "Drive");
                }

                // Check permissions - only owner or person who shared can update
                if (share.SharedById != GetCurrentUserId() && share.File.OwnerId != GetCurrentUserId())
                {
                    TempData["ErrorMessage"] = "You don't have permission to update this share.";
                    return RedirectToAction(nameof(Index), new { id = share.FileId });
                }

                share.CanRead = model.CanRead;
                share.CanWrite = model.CanWrite;
                share.CanShare = model.CanShare;
                share.CanDelete = model.CanDelete;
                share.ExpiresAt = model.ExpiresAt;

                await _context.SaveChangesAsync();

                await LogFileActivity(share.FileId, "Share Updated",
                    $"Share permissions updated: Read={model.CanRead}, Write={model.CanWrite}, Share={model.CanShare}, Delete={model.CanDelete}");

                TempData["SuccessMessage"] = "Share permissions updated successfully!";
                return RedirectToAction(nameof(Index), new { id = share.FileId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating share");
                TempData["ErrorMessage"] = "Error updating share permissions. Please try again.";
                return RedirectToAction("Index", "Drive");
            }
        }

        // POST: Share/Delete - Remove share like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid shareId)
        {
            try
            {
                var share = await _context.FileShares
                    .Include(fs => fs.File)
                    .Include(fs => fs.SharedWithUser)
                    .Include(fs => fs.SharedWithRole)
                    .FirstOrDefaultAsync(fs => fs.Id == shareId);

                if (share == null)
                {
                    TempData["ErrorMessage"] = "Share not found.";
                    return RedirectToAction("Index", "Drive");
                }

                var fileId = share.FileId;
                var sharedWithName = share.SharedWithUser?.UserName ??
                                   share.SharedWithRole?.Name ??
                                   (share.IsPublic ? "Public" :
                                   (share.EveryOne ? "Everyone" : "Unknown"));

                // Check permissions - only owner or person who shared can remove
                if (share.SharedById != GetCurrentUserId() && share.File.OwnerId != GetCurrentUserId())
                {
                    TempData["ErrorMessage"] = "You don't have permission to remove this share.";
                    return RedirectToAction(nameof(Index), new { id = fileId });
                }

                _context.FileShares.Remove(share);
                await _context.SaveChangesAsync();

                await LogFileActivity(fileId, "Unshared", $"File sharing permission removed for: {sharedWithName}");

                TempData["SuccessMessage"] = "Sharing permission removed successfully!";
                return RedirectToAction(nameof(Index), new { id = fileId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting share");
                TempData["ErrorMessage"] = "Error removing share. Please try again.";
                return RedirectToAction("Index", "Drive");
            }
        }

        // GET: Share/Public/5 - Public share link like Frappe Drive
        public async Task<IActionResult> Public(Guid id)
        {
            var file = await _context.DriveFiles
                .Include(f => f.Owner)
                .FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);

            if (file == null)
            {
                return NotFound("File not found.");
            }

            // Check if public sharing is enabled
            var publicShare = await _context.FileShares
                .FirstOrDefaultAsync(fs => fs.FileId == id && fs.IsPublic &&
                                         (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow));

            if (publicShare == null)
            {
                return NotFound("Public link not available or expired.");
            }

            if (!publicShare.CanRead)
            {
                return Forbid();
            }

            await LogFileActivity(id, "Public Access", "File accessed via public link");

            ViewBag.CurrentFolderId = file.ParentFolderId;
            return View(file);
        }

        #endregion

        #region Helper Methods

        private async Task PopulateShareViewData()
        {
            try
            {
                ViewBag.Users = new SelectList(
                    await _context.Users
                        .Where(u => u.Id != GetCurrentUserId()) // Exclude current user
                        .Select(u => new { u.Id, Display = $"{u.UserName} - {u.Email}" })
                        .ToListAsync(),
                    "Id", "Display");

                ViewBag.Roles = new SelectList(
                    await _context.Roles
                        .Select(r => new { r.Id, r.Name })
                        .ToListAsync(),
                    "Id", "Name");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error populating share view data");
                ViewBag.Users = new SelectList(new List<object>());
                ViewBag.Roles = new SelectList(new List<object>());
            }
        }

        private async Task<bool> HasFileAccess(Guid fileId, FileAccessLevel requiredAccess)
        {
            var currentUserId = GetCurrentUserId();
            var file = await _context.DriveFiles
                .Include(f => f.FileShares)
                .FirstOrDefaultAsync(f => f.Id == fileId && !f.IsDeleted);

            if (file == null) return false;

            // Owner has full access
            if (file.OwnerId == currentUserId) return true;

            var userShares = file.FileShares.Where(fs =>
                (fs.SharedWithUserId == currentUserId && (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow)));

            // Check role-based shares
            var userRoles = User.FindAll(ClaimTypes.Role).Select(c => c.Value);
            var roleShares = file.FileShares.Where(fs =>
                userRoles.Contains(fs.SharedWithRoleId) &&
                (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow));

            // Check public/everyone shares
            var publicShares = file.FileShares.Where(fs =>
                (fs.IsPublic || fs.EveryOne) &&
                (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow));

            var allShares = userShares.Union(roleShares).Union(publicShares);

            return requiredAccess switch
            {
                FileAccessLevel.Read => allShares.Any(fs => fs.CanRead),
                FileAccessLevel.Write => allShares.Any(fs => fs.CanWrite),
                FileAccessLevel.Share => allShares.Any(fs => fs.CanShare),
                FileAccessLevel.Delete => allShares.Any(fs => fs.CanDelete),
                _ => false
            };
        }

        private async Task LogFileActivity(Guid fileId, string action, string description)
        {
            try
            {
                var activity = new FileActivityLog
                {
                    Id = Guid.NewGuid(),
                    FileId = fileId,
                    Action = action,
                    Description = description,
                    PerformedById = GetCurrentUserId(),
                    PerformedAt = DateTime.UtcNow,
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = Request.Headers["User-Agent"].ToString()
                };

                _context.FileActivityLogs.Add(activity);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging file activity");
            }
        }

        private string GetCurrentUserId()
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "system";
        }

        #endregion
    }

    #region View Models

    public class ShareIndexViewModel
    {
        public Guid? CurrentFolderId { get; set; }
        public DriveFile File { get; set; }
        public CreateShareViewModel CreateShareModel { get; set; }
    }

    public class CreateShareViewModel
    {
        [Required]
        public Guid FileId { get; set; }
        public Guid? CurrentFolderId { get; set; }

        [Display(Name = "Share with User")]
        public string SharedWithUserId { get; set; }

        [Display(Name = "Share with Role")]
        public string SharedWithRoleId { get; set; }

        [Display(Name = "Public Link")]
        public bool IsPublic { get; set; }

        [Display(Name = "Everyone in Organization")]
        public bool EveryOne { get; set; }

        [Display(Name = "Can Read")]
        public bool CanRead { get; set; } = true;

        [Display(Name = "Can Write")]
        public bool CanWrite { get; set; }

        [Display(Name = "Can Share")]
        public bool CanShare { get; set; }

        [Display(Name = "Can Delete")]
        public bool CanDelete { get; set; }

        [Display(Name = "Expires At")]
        public DateTime? ExpiresAt { get; set; }
    }

    public class UpdateShareViewModel
    {
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
        public bool CanShare { get; set; }
        public bool CanDelete { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    #endregion
}