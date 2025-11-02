using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models;
using Sybil_MargretERP.Models.Books.FileManagement;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
namespace Sybil_MargretERP.Controllers.Books.SybilDrive
{
    public class DriveController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DriveController> _logger;

        public DriveController(ApplicationDbContext context, ILogger<DriveController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Drive Home & File Listing (Frappe Drive Pattern)

        // GET: Drive/Index - Main drive interface like Frappe Drive
        // GET: Drive/Index - Main drive interface like Frappe Drive
        public async Task<IActionResult> Index(Guid? folder, string search = "", string file_type = "",
            string sort_by = "modified", string order = "desc")
        {
            var currentUserId = GetCurrentUserId();
            var viewModel = new DriveHomeViewModel
            {
                CurrentFolderId = folder,
                SearchQuery = search,
                FileTypeFilter = file_type,
                SortBy = sort_by,
                Order = order
            };

            // Get breadcrumbs like Frappe Drive
            viewModel.Breadcrumbs = await GetBreadcrumbs(folder);

            // Get files for current directory
            var filesQuery = _context.DriveFiles
                .Include(f => f.Owner)
                .Where(f => f.ParentFolderId == folder && !f.IsDeleted 
                && f.OwnerId == currentUserId);

            // Get folders for current directory
            var foldersQuery = _context.DriveFolders
                .Include(f => f.Owner)
                .Where(f => f.ParentFolderId == folder && !f.IsDeleted
                && f.OwnerId == currentUserId);

            // Apply search filter to both files and folders
            if (!string.IsNullOrEmpty(search))
            {
                filesQuery = filesQuery.Where(f => f.FileName.Contains(search) || f.MimeType.Contains(search));
                foldersQuery = foldersQuery.Where(f => f.FolderName.Contains(search));
            }

            // Combine results into a single list with a common interface
            var files = await filesQuery.ToListAsync();
            var folders = await foldersQuery.ToListAsync();

            // Create a combined list for display
            var combinedItems = new List<DriveItemViewModel>();

            // Add folders first
            foreach (var folderItem in folders)
            {
                combinedItems.Add(new DriveItemViewModel
                {
                    Id = folderItem.Id,
                    Name = folderItem.FolderName,
                    IsFolder = true,
                    Owner = folderItem.Owner,
                    CreatedAt = folderItem.CreatedAt,
                    ModifiedAt = folderItem.ModifiedAt,
                    Size = 0,
                    MimeType = "inode/directory"
                });
            }

            // Add files
            foreach (var fileItem in files)
            {
                combinedItems.Add(new DriveItemViewModel
                {
                    Id = fileItem.Id,
                    Name = fileItem.FileName + fileItem.FileExtension,
                    IsFolder = false,
                    Owner = fileItem.Owner,
                    CreatedAt = fileItem.CreatedAt,
                    ModifiedAt = fileItem.ModifiedAt,
                    Size = fileItem.FileSize,
                    MimeType = fileItem.MimeType,
                    FileExtension = fileItem.FileExtension
                });
            }

            // Apply sorting
            viewModel.FilesAndFolders = combinedItems.OrderByDescending(f => f.IsFolder)
                                                    .ThenBy(f => f.Name)
                                                    .ToList();

            // Get storage info like Frappe Drive
            viewModel.StorageInfo = await _context.UserStorages
                .FirstOrDefaultAsync(us => us.UserId == currentUserId);

            return View(viewModel);
        }
        // GET: Drive/Recent - Recent files view like Frappe Drive
        // GET: Drive/Recent - Recent files view like Frappe Drive
        public async Task<IActionResult> Recent()
        {
            var currentUserId = GetCurrentUserId();

            var recentFiles = await _context.FileActivityLogs
                .Include(al => al.File)
                    .ThenInclude(f => f.Owner)
                .Where(al => al.PerformedById == currentUserId &&
                            (al.Action == "Viewed" || al.Action == "Modified") &&
                            !al.File.IsDeleted)
                .OrderByDescending(al => al.PerformedAt)
                .Select(al => al.File)
                .Distinct()
                .Take(50)
                .ToListAsync();

            var viewModel = new RecentFilesViewModel
            {
                CurrentFolderId = null, // Recent files don't have a current folder context
                RecentFiles = recentFiles,
                TotalCount = recentFiles.Count
            };

            return View(viewModel);
        }

        // GET: Drive/Favourites - Favourites view like Frappe Drive
        // GET: Drive/Favourites - Favourites view like Frappe Drive
        public async Task<IActionResult> Favourites()
        {
            var currentUserId = GetCurrentUserId();

            var favouriteFiles = await _context.DriveFiles
                .Include(f => f.Owner)
                .Where(f => f.IsFavourite &&
                           !f.IsDeleted &&
                           f.OwnerId == currentUserId) // Only user's own files
                .OrderByDescending(f => f.ModifiedAt)
                .ToListAsync();

            var viewModel = new FavouritesViewModel
            {
                CurrentFolderId = null,
                FavouriteFiles = favouriteFiles,
                TotalCount = favouriteFiles.Count
            };

            return View(viewModel);
        }

        // GET: Drive/SharedWithMe - Files shared with user like Frappe Drive
        public async Task<IActionResult> SharedWithMe()
        {
            var currentUserId = GetCurrentUserId();

            var sharedFiles = await _context.FileShares
                .Include(fs => fs.File)
                    .ThenInclude(f => f.Owner)
                .Include(fs => fs.SharedBy)
                .Where(fs => fs.SharedWithUserId == currentUserId &&
                            !fs.File.IsDeleted &&
                            (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow))
                .OrderByDescending(fs => fs.SharedAt)
                .Select(fs => new SharedFileInfo
                {
                    File = fs.File,
                    SharedBy = fs.SharedBy,
                    SharedAt = fs.SharedAt,
                    Permissions = new FilePermissions
                    {
                        CanRead = fs.CanRead,
                        CanWrite = fs.CanWrite,
                        CanShare = fs.CanShare,
                        CanDelete = fs.CanDelete
                    }
                })
                .ToListAsync();

            var viewModel = new SharedWithMeViewModel
            {
                CurrentFolderId = null, // Shared files don't have folder context
                SharedFiles = sharedFiles,
                TotalCount = sharedFiles.Count
            };

            return View(viewModel);
        }

        // GET: Drive/Trash - Deleted files like Frappe Drive
        public async Task<IActionResult> Trash()
        {
            var currentUserId = GetCurrentUserId();

            var deletedFiles = await _context.DriveFiles
                .Include(f => f.Owner)
                .Where(f => f.IsDeleted && f.OwnerId == currentUserId)
                .OrderByDescending(f => f.ModifiedAt)
                .ToListAsync();

            var viewModel = new TrashViewModel
            {
                CurrentFolderId = null, // Trash doesn't have folder context
                DeletedFiles = deletedFiles,
                TotalCount = deletedFiles.Count
            };

            return View(viewModel);
        }
        #endregion

        #region 2. File & Folder Operations (Frappe Drive Pattern)

        // GET: Drive/CreateFolder - Create folder modal like Frappe Drive
        public IActionResult CreateFolder(Guid? folder)
        {
            var model = new CreateFolderViewModel
            {
                ParentFolderId = folder
            };
            return PartialView("_CreateFolderModal", model);
        }

        // POST: Drive/CreateFolder - Create folder like Frappe Drive
        // POST: Drive/CreateFolder - Create folder like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFolder(CreateFolderViewModel model)
        {
            _logger.LogInformation("CreateFolder called with: FolderName='{FolderName}', ParentFolderId='{ParentFolderId}'",
                model.FolderName, model.ParentFolderId);

            if (ModelState.IsValid)
            {
                try
                {
                    var currentUserId = GetCurrentUserId();
                    _logger.LogInformation("Current user: {UserId}", currentUserId);

                    // Check if folder with same name already exists in this location
                    var existingFolder = await _context.DriveFolders
                        .FirstOrDefaultAsync(f =>
                            f.FolderName.ToLower() == model.FolderName.Trim().ToLower() &&
                            f.ParentFolderId == model.ParentFolderId &&
                            !f.IsDeleted);

                    if (existingFolder != null)
                    {
                        _logger.LogWarning("Folder already exists: {FolderName} in {ParentFolderId}",
                            model.FolderName, model.ParentFolderId);
                        TempData["ErrorMessage"] = "A folder with this name already exists in this location.";
                        return RedirectToAction(nameof(Index), new { folder = model.ParentFolderId });
                    }

                    // Create folder using DriveFolder model (not DriveFile)
                    var folder = new DriveFolder
                    {
                        Id = Guid.NewGuid(),
                        FolderName = model.FolderName.Trim(),
                        ParentFolderId = model.ParentFolderId,
                        OwnerId = currentUserId,
                        CreatedAt = DateTime.UtcNow,
                        ModifiedAt = DateTime.UtcNow,
                        IsDeleted = false
                    };

                    _logger.LogInformation("Creating folder: {FolderId} - {FolderName}", folder.Id, folder.FolderName);

                    _context.DriveFolders.Add(folder);
                    var result = await _context.SaveChangesAsync();

                    _logger.LogInformation("SaveChanges result: {Result} rows affected", result);

                    await LogFolderActivity(folder.Id, "Folder Created", $"Created folder: {model.FolderName}");

                    _logger.LogInformation("Folder created successfully: {FolderId}", folder.Id);

                    TempData["SuccessMessage"] = $"Folder '{model.FolderName}' created successfully!";
                    return RedirectToAction(nameof(Index), new { folder = model.ParentFolderId });
                }
                catch (DbUpdateException dbEx)
                {
                    _logger.LogError(dbEx, "Database error creating folder: {Message}", dbEx.Message);
                    _logger.LogError("Inner exception: {InnerMessage}", dbEx.InnerException?.Message);
                    TempData["ErrorMessage"] = "Database error creating folder. Please try again.";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error creating folder: {Message}", ex.Message);
                    _logger.LogError("Stack trace: {StackTrace}", ex.StackTrace);
                    TempData["ErrorMessage"] = "Error creating folder. Please try again.";
                }
            }
            else
            {
                _logger.LogWarning("Model state invalid: {Errors}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            }

            return RedirectToAction(nameof(Index), new { folder = model.ParentFolderId });
        }
        // GET: Drive/UploadFile - Upload file modal like Frappe Drive
        public IActionResult UploadFile(Guid? folder)
        {
            var model = new UploadFileViewModel
            {
                ParentFolderId = folder
            };
            return PartialView("_UploadFileModal", model);
        }

        // POST: Drive/UploadFile - Upload file like Frappe Drive
        // POST: Drive/UploadFile - Upload file like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadFile(UploadFileViewModel model)
        {
            if (ModelState.IsValid && model.File != null && model.File.Length > 0)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Check storage quota like Frappe Drive
                    var userStorage = await _context.UserStorages
                        .FirstOrDefaultAsync(us => us.UserId == GetCurrentUserId());

                    if (userStorage?.StorageQuota != null &&
                        userStorage.UsedStorage + model.File.Length > userStorage.StorageQuota)
                    {
                        TempData["ErrorMessage"] = "Storage quota exceeded. Please free up space or request more storage.";
                        return RedirectToAction(nameof(Index), new { folder = model.ParentFolderId });
                    }

                    var file = new DriveFile
                    {
                        Id = Guid.NewGuid(),
                        FileName = Path.GetFileNameWithoutExtension(model.File.FileName),
                        FileExtension = Path.GetExtension(model.File.FileName).ToLower(),
                        FileSize = model.File.Length,
                        MimeType = model.File.ContentType,
                        ParentFolderId = model.ParentFolderId,
                        OwnerId = GetCurrentUserId(),
                        CreatedAt = DateTime.UtcNow,
                        ModifiedAt = DateTime.UtcNow
                    };

                    // Store file content
                    using var memoryStream = new MemoryStream();
                    await model.File.CopyToAsync(memoryStream);
                    file.FileContent = memoryStream.ToArray();

                    _context.DriveFiles.Add(file);

                    // Update storage usage
                    if (userStorage != null)
                    {
                        userStorage.UsedStorage += model.File.Length;
                        userStorage.LastCalculated = DateTime.UtcNow;
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    await LogFileActivity(file.Id, "File Uploaded", $"Uploaded file: {file.FileName}");

                    TempData["SuccessMessage"] = $"File '{file.FileName}' uploaded successfully!";
                    return RedirectToAction(nameof(Index), new { folder = model.ParentFolderId });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error uploading file");
                    TempData["ErrorMessage"] = "Error uploading file. Please try again.";
                    return RedirectToAction(nameof(Index), new { folder = model.ParentFolderId });
                }
            }

            TempData["ErrorMessage"] = "Please select a valid file to upload.";
            return RedirectToAction(nameof(Index), new { folder = model.ParentFolderId });
        }

        // POST: Drive/Rename - Rename file/folder like Frappe Drive
        // POST: Drive/Rename - Rename file/folder like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rename(Guid id, string newName)
        {
            try
            {
                var file = await _context.DriveFiles.FindAsync(id);
                if (file == null)
                {
                    TempData["ErrorMessage"] = "File not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check permissions
                if (!await HasFileAccess(id, FileAccessLevel.Write))
                {
                    TempData["ErrorMessage"] = "You don't have permission to rename this item.";
                    return RedirectToAction(nameof(Index), new { folder = file.ParentFolderId });
                }

                var oldName = file.FileName;
                file.FileName = newName.Trim();
                file.ModifiedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                await LogFileActivity(id, "Renamed", $"Renamed from '{oldName}' to '{newName}'");

                TempData["SuccessMessage"] = "Item renamed successfully!";
                return RedirectToAction(nameof(Index), new { folder = file.ParentFolderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error renaming file");
                TempData["ErrorMessage"] = "Error renaming item. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Drive/Move - Move file/folder like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Move(Guid id, Guid? newParentFolderId)
        {
            var file = await _context.DriveFiles.FindAsync(id);
            if (file == null)
            {
                return Json(new { success = false, error = "File not found." });
            }

            // Check permissions for source and destination
            if (!await HasFileAccess(id, FileAccessLevel.Write))
            {
                return Json(new { success = false, error = "You don't have permission to move this item." });
            }

            if (newParentFolderId.HasValue && !await HasFileAccess(newParentFolderId.Value, FileAccessLevel.Write))
            {
                return Json(new { success = false, error = "You don't have permission to move items to the destination folder." });
            }

            var oldParent = file.ParentFolderId;
            file.ParentFolderId = newParentFolderId;
            file.ModifiedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await LogFileActivity(id, "Moved", $"Moved from folder '{oldParent}' to '{newParentFolderId}'");

            return Json(new { success = true });
        }

        // POST: Drive/Delete - Move to trash like Frappe Drive
        // POST: Drive/Delete - Fixed version
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // First try to find as file
                var file = await _context.DriveFiles
                    .FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);

                if (file != null)
                {
                    // Check if user owns the file or has delete permission
                    if (file.OwnerId != currentUserId && !await HasFileAccess(id, FileAccessLevel.Delete))
                    {
                        TempData["ErrorMessage"] = "You don't have permission to delete this file.";
                        return RedirectToAction(nameof(Index), new { folder = file.ParentFolderId });
                    }

                    file.IsDeleted = true;
                    file.ModifiedAt = DateTime.UtcNow;
                }
                else
                {
                    // Try to find as folder
                    var folder = await _context.DriveFolders
                        .FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);

                    if (folder == null)
                    {
                        TempData["ErrorMessage"] = "Item not found.";
                        return RedirectToAction(nameof(Index));
                    }

                    // Check if user owns the folder
                    if (folder.OwnerId != currentUserId)
                    {
                        TempData["ErrorMessage"] = "You don't have permission to delete this folder.";
                        return RedirectToAction(nameof(Index), new { folder = folder.ParentFolderId });
                    }

                    folder.IsDeleted = true;
                    folder.ModifiedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();

                var itemName = file?.FileName ?? "Folder";
                await LogFileActivity(id, "Deleted", $"Moved to trash: {itemName}");

                TempData["SuccessMessage"] = "Item moved to trash successfully!";

                var parentFolderId = file?.ParentFolderId; // This will handle both files and folders
                return RedirectToAction(nameof(Index), new { folder = parentFolderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting item");
                TempData["ErrorMessage"] = "Error deleting item. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }
        // POST: Drive/Restore - Restore from trash like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(Guid id)
        {
            var file = await _context.DriveFiles.FindAsync(id);
            if (file == null || !file.IsDeleted)
            {
                return Json(new { success = false, error = "File not found in trash." });
            }

            // Only owner can restore
            if (file.OwnerId != GetCurrentUserId())
            {
                return Json(new { success = false, error = "You can only restore your own files." });
            }

            file.IsDeleted = false;
            file.ModifiedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await LogFileActivity(id, "Restored", $"Restored from trash: {file.FileName}");

            return Json(new { success = true, message = "Item restored successfully!" });
        }

        // POST: Drive/PermanentDelete - Permanent delete like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PermanentDelete(Guid id)
        {
            var file = await _context.DriveFiles.FindAsync(id);
            if (file == null || !file.IsDeleted)
            {
                return Json(new { success = false, error = "File not found in trash." });
            }

            // Only owner can permanently delete
            if (file.OwnerId != GetCurrentUserId())
            {
                return Json(new { success = false, error = "You can only permanently delete your own files." });
            }

            _context.DriveFiles.Remove(file);
            await _context.SaveChangesAsync();

            // Update storage usage
            var userStorage = await _context.UserStorages
                .FirstOrDefaultAsync(us => us.UserId == GetCurrentUserId());

            if (userStorage != null)
            {
                userStorage.UsedStorage -= file.FileSize;
                userStorage.LastCalculated = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true, message = "Item permanently deleted!" });
        }

        // POST: Drive/EmptyTrash - Empty trash like Frappe Drive
        // POST: Drive/EmptyTrash - Empty trash like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmptyTrash()
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                var deletedFiles = await _context.DriveFiles
                    .Where(f => f.IsDeleted && f.OwnerId == currentUserId)
                    .ToListAsync();

                var totalSize = deletedFiles.Sum(f => f.FileSize);

                _context.DriveFiles.RemoveRange(deletedFiles);
                await _context.SaveChangesAsync();

                // Update storage usage
                var userStorage = await _context.UserStorages
                    .FirstOrDefaultAsync(us => us.UserId == currentUserId);

                if (userStorage != null)
                {
                    userStorage.UsedStorage -= totalSize;
                    userStorage.LastCalculated = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = "Trash emptied successfully!";
                return RedirectToAction(nameof(Trash));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error emptying trash");
                TempData["ErrorMessage"] = "Error emptying trash. Please try again.";
                return RedirectToAction(nameof(Trash));
            }
        }
        #endregion

        #region 3. File Actions (Frappe Drive Pattern)

        // GET: Drive/Download/5 - Download file like Frappe Drive
        public async Task<IActionResult> Download(Guid id)
        {
            var file = await _context.DriveFiles
                .FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);

            if (file == null)
            {
                return NotFound();
            }

            // Check permissions
            if (!await HasFileAccess(id, FileAccessLevel.Read))
            {
                return Forbid();
            }

            if (file.FileContent == null)
            {
                return NotFound("File content not found.");
            }

            await LogFileActivity(id, "Downloaded", $"File downloaded: {file.FileName}");

            return File(file.FileContent, file.MimeType, file.FileName + file.FileExtension);
        }

        // POST: Drive/ToggleFavourite - Toggle favourite like Frappe Drive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFavourite(Guid id)
        {
            try
            {
                var file = await _context.DriveFiles
                    .FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);

                if (file == null)
                {
                    return Json(new { success = false, error = "File not found." });
                }

                // Check if user owns the file or has access via sharing
                if (file.OwnerId != GetCurrentUserId() &&
                    !await HasFileAccess(id, FileAccessLevel.Read))
                {
                    return Json(new { success = false, error = "You don't have permission to favourite this item." });
                }

                file.IsFavourite = !file.IsFavourite;
                file.ModifiedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                var action = file.IsFavourite ? "Added to favourites" : "Removed from favourites";
                await LogFileActivity(id, "Favourite", $"{action}: {file.FileName}");

                return Json(new { success = true, isFavourite = file.IsFavourite, message = action });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling favourite");
                return Json(new { success = false, error = "Error updating favourite status." });
            }
        }

        // GET: Drive/Preview/5 - File preview like Frappe Drive
        // In DriveController - Update the Preview method
        // GET: Drive/Preview/5 - File preview like Frappe Drive
        public async Task<IActionResult> Preview(Guid id)
        {
            try
            {
                _logger.LogInformation("Preview requested for file ID: {FileId}", id);

                var file = await _context.DriveFiles
                    .Include(f => f.Owner)
                    .Include(f => f.FileVersions)
                    .Include(f => f.Comments)
                    .Include(f => f.FileShares)
                    .FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);

                if (file == null)
                {
                    _logger.LogWarning("File not found: {FileId}", id);
                    return NotFound();
                }

                // Check permissions
                if (!await HasFileAccess(id, FileAccessLevel.Read))
                {
                    _logger.LogWarning("Access denied for file: {FileId}", id);
                    return Forbid();
                }

                _logger.LogInformation("File found: {FileName}, Size: {Size} bytes, Type: {MimeType}",
                    file.FileName, file.FileSize, file.MimeType);

                // Ensure file content is loaded
                if (file.FileContent == null || file.FileContent.Length == 0)
                {
                    _logger.LogWarning("File content is null or empty for: {FileId}", id);

                    // Try to reload just the file content
                    var fileContent = await _context.DriveFiles
                        .Where(f => f.Id == id)
                        .Select(f => new { f.FileContent })
                        .FirstOrDefaultAsync();

                    if (fileContent?.FileContent != null)
                    {
                        file.FileContent = fileContent.FileContent;
                        _logger.LogInformation("File content reloaded: {Size} bytes", fileContent.FileContent.Length);
                    }
                    else
                    {
                        _logger.LogError("Could not load file content for: {FileId}", id);
                    }
                }
                else
                {
                    _logger.LogInformation("File content already loaded: {Size} bytes", file.FileContent.Length);
                }

                // Prepare preview data
                var previewData = await GetFileContentForPreview(file);
                ViewBag.FileContent = previewData;
                ViewBag.CanPreview = CanPreviewFile(file);
                ViewBag.HasContent = file.FileContent != null && file.FileContent.Length > 0;
                ViewBag.PreviewType = GetPreviewType(file);

                await LogFileActivity(id, "Previewed", $"File previewed: {file.FileName}");

                return View(file);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Preview action for file ID: {FileId}", id);
                TempData["ErrorMessage"] = "Error loading file preview.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Enhanced preview content method
        private async Task<string> GetFileContentForPreview(DriveFile file)
        {
            try
            {
                if (file.FileContent == null || file.FileContent.Length == 0)
                {
                    return "FILE_CONTENT_EMPTY";
                }

                _logger.LogInformation("Processing preview for file: {FileName}, Size: {Size}",
                    file.FileName, file.FileContent.Length);

                if (IsTextFile(file))
                {
                    return await ExtractTextContent(file);
                }
                else if (IsImageFile(file) || IsPdfFile(file))
                {
                    return "BINARY_CONTENT"; // Handled differently in view
                }
                else
                {
                    return "PREVIEW_NOT_SUPPORTED";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetFileContentForPreview for file: {FileId}", file.Id);
                return "ERROR_READING_FILE";
            }
        }

        // Text content extraction
        private async Task<string> ExtractTextContent(DriveFile file)
        {
            try
            {
                // Common text encodings to try
                var encodings = new List<Encoding>
        {
            Encoding.UTF8,
            Encoding.ASCII,
            Encoding.Unicode,
            Encoding.UTF32,
            Encoding.Default,
            Encoding.GetEncoding("iso-8859-1") // Latin1
        };

                foreach (var encoding in encodings)
                {
                    try
                    {
                        string content = encoding.GetString(file.FileContent);

                        // Validate that this looks like text
                        if (IsValidTextContent(content))
                        {
                            _logger.LogInformation("Successfully decoded with {Encoding}", encoding.EncodingName);

                            // Limit size for preview
                            return TruncateTextContent(content, 50000);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug("Failed to decode with {Encoding}: {Message}", encoding.EncodingName, ex.Message);
                        continue;
                    }
                }

                return "TEXT_DECODING_FAILED";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ExtractTextContent");
                return "TEXT_EXTRACTION_ERROR";
            }
        }

        private bool IsValidTextContent(string content)
        {
            if (string.IsNullOrEmpty(content)) return false;

            // Take a sample of the content
            var sample = content.Length > 1000 ? content.Substring(0, 1000) : content;

            // Count valid text characters
            var validChars = sample.Count(c =>
                char.IsLetterOrDigit(c) ||
                char.IsPunctuation(c) ||
                char.IsWhiteSpace(c) ||
                char.IsSymbol(c) ||
                c == '\n' || c == '\r' || c == '\t' ||
                c > 127 // Allow extended characters
            );

            // If at least 70% of characters are valid, consider it text
            return (double)validChars / sample.Length > 0.7;
        }

        private string TruncateTextContent(string content, int maxLength)
        {
            if (content.Length <= maxLength) return content;

            return content.Substring(0, maxLength) +
                   $"\n\n--- PREVIEW TRUNCATED ---\n" +
                   $"File is too large for preview ({content.Length} characters).\n" +
                   $"Download the file to view the complete content.";
        }

        private string GetPreviewType(DriveFile file)
        {
            if (IsImageFile(file)) return "IMAGE";
            if (IsPdfFile(file)) return "PDF";
            if (IsTextFile(file)) return "TEXT";
            return "UNSUPPORTED";
        }


        #endregion

        #region Helper Methods (Frappe Drive Pattern)

       

        private async Task<string> GetTextFileContent(DriveFile file)
        {
            try
            {
                // Try different encodings
                var encodings = new Encoding[]
                {
            Encoding.UTF8,
            Encoding.ASCII,
            Encoding.Unicode,
            Encoding.UTF32,
            Encoding.Default
                };

                foreach (var encoding in encodings)
                {
                    try
                    {
                        string content = encoding.GetString(file.FileContent);

                        // Basic validation - check if it contains mostly valid text characters
                        var sample = content.Length > 1000 ? content.Substring(0, 1000) : content;
                        var validChars = sample.Count(c =>
                            char.IsLetterOrDigit(c) ||
                            char.IsPunctuation(c) ||
                            char.IsWhiteSpace(c) ||
                            char.IsSymbol(c) ||
                            c == '\n' || c == '\r' || c == '\t');

                        // If at least 80% of characters are valid, consider it good text
                        if ((double)validChars / sample.Length > 0.8)
                        {
                            _logger.LogInformation("Successfully decoded text file with {Encoding}", encoding.EncodingName);

                            // Limit preview size for large files
                            var maxPreviewSize = 50000; // 50KB for preview
                            if (content.Length > maxPreviewSize)
                            {
                                content = content.Substring(0, maxPreviewSize) +
                                         $"\n\n... (Preview limited to {maxPreviewSize / 1000}KB. Download file for full content)";
                            }

                            return content;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug("Failed to decode with {Encoding}: {Message}", encoding.EncodingName, ex.Message);
                        continue;
                    }
                }

                return "Unable to decode file content. The file may be binary or use an unsupported encoding.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error decoding text file content");
                return $"Error decoding file content: {ex.Message}";
            }
        }

        private bool CanPreviewFile(DriveFile file)
        {
            var previewableTypes = new[] { ".txt", ".pdf", ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".csv", ".json", ".xml", ".html", ".css", ".js" };
            return previewableTypes.Contains(file.FileExtension?.ToLower());
        }

        private bool IsImageFile(DriveFile file)
        {
            var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".webp" };
            return imageExtensions.Contains(file.FileExtension?.ToLower());
        }

        private bool IsTextFile(DriveFile file)
        {
            var textExtensions = new[] {
        ".txt", ".rtf", ".csv", ".json", ".xml", ".html", ".htm",
        ".css", ".js", ".cs", ".cpp", ".c", ".h", ".java", ".py",
        ".php", ".rb", ".sql", ".md", ".log", ".config", ".yml", ".yaml"
    };
            return textExtensions.Contains(file.FileExtension?.ToLower());
        }

        private bool IsPdfFile(DriveFile file)
        {
            return file.FileExtension?.ToLower() == ".pdf";
        }

        private bool IsOfficeFile(DriveFile file)
        {
            var officeExtensions = new[] { ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx" };
            return officeExtensions.Contains(file.FileExtension?.ToLower());
        }

        private bool IsVideoFile(DriveFile file)
        {
            var videoExtensions = new[] { ".mp4", ".avi", ".mov", ".wmv", ".flv", ".webm", ".mkv" };
            return videoExtensions.Contains(file.FileExtension?.ToLower());
        }

        private bool IsAudioFile(DriveFile file)
        {
            var audioExtensions = new[] { ".mp3", ".wav", ".ogg", ".flac", ".aac", ".wma" };
            return audioExtensions.Contains(file.FileExtension?.ToLower());
        }

        private bool IsArchiveFile(DriveFile file)
        {
            var archiveExtensions = new[] { ".zip", ".rar", ".7z", ".tar", ".gz" };
            return archiveExtensions.Contains(file.FileExtension?.ToLower());
        }

        private string GetFileIconClass(DriveFile file)
        {
            if (file.IsFolder) return "fas fa-folder";

            return file.FileExtension?.ToLower() switch
            {
                ".pdf" => "fas fa-file-pdf",
                ".doc" or ".docx" => "fas fa-file-word",
                ".xls" or ".xlsx" => "fas fa-file-excel",
                ".ppt" or ".pptx" => "fas fa-file-powerpoint",
                ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".svg" or ".webp" => "fas fa-file-image",
                ".mp4" or ".avi" or ".mov" or ".wmv" or ".flv" or ".webm" or ".mkv" => "fas fa-file-video",
                ".mp3" or ".wav" or ".ogg" or ".flac" or ".aac" or ".wma" => "fas fa-file-audio",
                ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "fas fa-file-archive",
                ".txt" or ".rtf" or ".csv" or ".json" or ".xml" or ".html" or ".htm" or ".css" or ".js"
                    or ".cs" or ".cpp" or ".c" or ".h" or ".java" or ".py" or ".php" or ".rb"
                    or ".sql" or ".md" or ".log" or ".config" or ".yml" or ".yaml" => "fas fa-file-alt",
                _ => "fas fa-file"
            };
        }

        private string GetFileTypeDescription(DriveFile file)
        {
            if (file.IsFolder) return "Folder";

            return file.FileExtension?.ToLower() switch
            {
                ".pdf" => "PDF Document",
                ".doc" or ".docx" => "Word Document",
                ".xls" or ".xlsx" => "Excel Spreadsheet",
                ".ppt" or ".pptx" => "PowerPoint Presentation",
                ".jpg" or ".jpeg" => "JPEG Image",
                ".png" => "PNG Image",
                ".gif" => "GIF Image",
                ".bmp" => "Bitmap Image",
                ".svg" => "SVG Image",
                ".webp" => "WebP Image",
                ".mp4" => "MP4 Video",
                ".avi" => "AVI Video",
                ".mov" => "MOV Video",
                ".wmv" => "WMV Video",
                ".flv" => "FLV Video",
                ".webm" => "WebM Video",
                ".mkv" => "MKV Video",
                ".mp3" => "MP3 Audio",
                ".wav" => "WAV Audio",
                ".ogg" => "OGG Audio",
                ".flac" => "FLAC Audio",
                ".aac" => "AAC Audio",
                ".wma" => "WMA Audio",
                ".zip" => "ZIP Archive",
                ".rar" => "RAR Archive",
                ".7z" => "7-Zip Archive",
                ".tar" => "TAR Archive",
                ".gz" => "GZIP Archive",
                ".txt" => "Text File",
                ".rtf" => "Rich Text File",
                ".csv" => "CSV File",
                ".json" => "JSON File",
                ".xml" => "XML File",
                ".html" or ".htm" => "HTML File",
                ".css" => "CSS File",
                ".js" => "JavaScript File",
                ".cs" => "C# File",
                ".cpp" => "C++ File",
                ".c" => "C File",
                ".h" => "Header File",
                ".java" => "Java File",
                ".py" => "Python File",
                ".php" => "PHP File",
                ".rb" => "Ruby File",
                ".sql" => "SQL File",
                ".md" => "Markdown File",
                ".log" => "Log File",
                ".config" => "Config File",
                ".yml" or ".yaml" => "YAML File",
                _ => "File"
            };
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            int order = 0;
            double len = bytes;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }


        private async Task LogFolderActivity(Guid folderId, string action, string description)
        {
            var activity = new FileActivityLog
            {
                Id = Guid.NewGuid(),
                FileId = folderId, // This will work since both use Guid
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
        private async Task<List<Breadcrumb>> GetBreadcrumbs(Guid? folderId)
        {
            var breadcrumbs = new List<Breadcrumb>();
            var currentFolderId = folderId;

            while (currentFolderId.HasValue)
            {
                var folder = await _context.DriveFolders
                    .FirstOrDefaultAsync(f => f.Id == currentFolderId.Value && !f.IsDeleted);

                if (folder == null) break;

                breadcrumbs.Insert(0, new Breadcrumb
                {
                    Id = folder.Id,
                    Name = folder.FolderName
                });

                currentFolderId = folder.ParentFolderId;
            }

            // Add root
            breadcrumbs.Insert(0, new Breadcrumb
            {
                Id = null,
                Name = "Home"
            });

            return breadcrumbs;
        }
        private async Task<List<DriveFile>> GetRecentFiles(string userId, int count)
        {
            return await _context.FileActivityLogs
                .Include(al => al.File)
                .Where(al => al.PerformedById == userId &&
                            al.Action == "Viewed" &&
                            !al.File.IsDeleted)
                .OrderByDescending(al => al.PerformedAt)
                .Select(al => al.File)
                .Distinct()
                .Take(count)
                .ToListAsync();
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

            // Check shares
            var userShares = file.FileShares.Where(fs =>
                (fs.SharedWithUserId == currentUserId && (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow)) ||
                (fs.IsPublic && (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow)) ||
                (fs.EveryOne && (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow)));

            // Check role-based shares
            var userRoles = User.FindAll(ClaimTypes.Role).Select(c => c.Value);
            var roleShares = file.FileShares.Where(fs =>
                userRoles.Contains(fs.SharedWithRoleId) &&
                (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow));

            var allShares = userShares.Union(roleShares);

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

        private string GetCurrentUserId()
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "system";
        }

        #endregion
    }

    #region View Models (Frappe Drive Pattern)
    public class DriveItemViewModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool IsFolder { get; set; }
        public ApplicationUser Owner { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ModifiedAt { get; set; }
        public long Size { get; set; }
        public string MimeType { get; set; }
        public string FileExtension { get; set; }
    }
    public class DriveHomeViewModel
    {
        public Guid? CurrentFolderId { get; set; }
        public string SearchQuery { get; set; }
        public string FileTypeFilter { get; set; }
        public string SortBy { get; set; }
        public string Order { get; set; }
        public List<DriveItemViewModel> FilesAndFolders { get; set; } = new();
        public List<Breadcrumb> Breadcrumbs { get; set; } = new();
        public List<DriveFile> RecentFiles { get; set; } = new();
        public UserStorage StorageInfo { get; set; }
    }

    public class RecentFilesViewModel
    {
        public Guid? CurrentFolderId { get; set; }
        public List<DriveFile> RecentFiles { get; set; } = new();
        public int TotalCount { get; set; }
    }

    public class FavouritesViewModel
    {
        public Guid? CurrentFolderId { get; set; }
        public List<DriveFile> FavouriteFiles { get; set; } = new();
        public int TotalCount { get; set; }
    }

    public class SharedWithMeViewModel
    {
        public Guid? CurrentFolderId { get; set; }
        public List<SharedFileInfo> SharedFiles { get; set; } = new();
        public int TotalCount { get; set; }
    }

    public class TrashViewModel
    {
        public Guid? CurrentFolderId { get; set; }
        public List<DriveFile> DeletedFiles { get; set; } = new();
        public int TotalCount { get; set; }
    }

    public class CreateFolderViewModel
    {
        public Guid? CurrentFolderId { get; set; }
        [Required(ErrorMessage = "Folder name is required")]
        [Display(Name = "Folder Name")]
        [StringLength(500, ErrorMessage = "Folder name cannot exceed 500 characters")]
        [RegularExpression(@"^[^\\/:*?""<>|]*$", ErrorMessage = "Folder name contains invalid characters")]
        public string FolderName { get; set; }

        public Guid? ParentFolderId { get; set; }
    }

    public class UploadFileViewModel
    {
        public Guid? CurrentFolderId { get; set; }
        [Required]
        [Display(Name = "File")]
        public IFormFile File { get; set; }

        public Guid? ParentFolderId { get; set; }
    }

    public class Breadcrumb
    {
        public Guid? CurrentFolderId { get; set; }
        public Guid? Id { get; set; }
        public string Name { get; set; }
    }

    public class SharedFileInfo
    {
        public Guid? CurrentFolderId { get; set; }
        public DriveFile File { get; set; }
        public ApplicationUser SharedBy { get; set; }
        public DateTime SharedAt { get; set; }
        public FilePermissions Permissions { get; set; }
    }

    public class FilePermissions
    {
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
        public bool CanShare { get; set; }
        public bool CanDelete { get; set; }
    }

    public enum FileAccessLevel
    {
        Read,
        Write,
        Share,
        Delete
    }

    #endregion
}
