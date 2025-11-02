using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Controllers.Books.SybilDrive;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.Books.FileManagement;
using System.Security.Claims;

namespace Sybil_MargretERP.Controllers.Books
{
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(ApplicationDbContext context, ILogger<DashboardController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Dashboard - Main dashboard like Frappe Drive
        public async Task<IActionResult> Index()
        {
            var currentUserId = GetCurrentUserId();
            var viewModel = new DashboardViewModel();

            try
            {
                // Get user's storage information
                viewModel.StorageInfo = await _context.UserStorages
                    .FirstOrDefaultAsync(us => us.UserId == currentUserId)
                    ?? new UserStorage { UserId = currentUserId, UsedStorage = 0, StorageQuota = 10737418240 }; // 10GB default

                // Get recent files (last 7 days)
                viewModel.RecentFiles = await _context.FileActivityLogs
                    .Include(al => al.File)
                    .Where(al => al.PerformedById == currentUserId &&
                                al.PerformedAt >= DateTime.UtcNow.AddDays(-7) &&
                                !al.File.IsDeleted)
                    .OrderByDescending(al => al.PerformedAt)
                    .Select(al => al.File)
                    .Distinct()
                    .Take(8)
                    .ToListAsync();

                // Get favourite files
                viewModel.FavouriteFiles = await _context.DriveFiles
                    .Where(f => f.IsFavourite && !f.IsDeleted && f.OwnerId == currentUserId)
                    .OrderByDescending(f => f.ModifiedAt)
                    .Take(6)
                    .ToListAsync();

                // Get files shared with user
                viewModel.SharedFiles = await _context.FileShares
                    .Include(fs => fs.File)
                    .Include(fs => fs.SharedBy)
                    .Where(fs => fs.SharedWithUserId == currentUserId &&
                                !fs.File.IsDeleted &&
                                (!fs.ExpiresAt.HasValue || fs.ExpiresAt > DateTime.UtcNow))
                    .OrderByDescending(fs => fs.SharedAt)
                    .Take(6)
                    .Select(fs => new SharedFileInfo
                    {
                        File = fs.File,
                        SharedBy = fs.SharedBy,
                        SharedAt = fs.SharedAt
                    })
                    .ToListAsync();

                // Get quick access folders
                viewModel.QuickAccessFolders = await _context.DriveFiles
                    .Where(f => f.IsFolder && !f.IsDeleted && f.OwnerId == currentUserId)
                    .OrderByDescending(f => f.ModifiedAt)
                    .Take(4)
                    .ToListAsync();

                // Get storage breakdown by file type
                viewModel.StorageBreakdown = await GetStorageBreakdown(currentUserId);

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard data");
                // Return empty view model in case of error
                return View(viewModel);
            }
        }

        // GET: Dashboard/Storage - Storage management view
        public async Task<IActionResult> Storage()
        {
            var currentUserId = GetCurrentUserId();

            var storageInfo = await _context.UserStorages
                .FirstOrDefaultAsync(us => us.UserId == currentUserId);

            var storageBreakdown = await GetStorageBreakdown(currentUserId);

            var largeFiles = await _context.DriveFiles
                .Where(f => f.OwnerId == currentUserId && !f.IsDeleted && !f.IsFolder)
                .OrderByDescending(f => f.FileSize)
                .Take(10)
                .ToListAsync();

            var viewModel = new StorageManagementViewModel
            {
                StorageInfo = storageInfo,
                StorageBreakdown = storageBreakdown,
                LargeFiles = largeFiles,
                TotalFiles = await _context.DriveFiles.CountAsync(f => f.OwnerId == currentUserId && !f.IsDeleted && !f.IsFolder),
                TotalFolders = await _context.DriveFiles.CountAsync(f => f.OwnerId == currentUserId && !f.IsDeleted && f.IsFolder)
            };

            return View(viewModel);
        }

        // GET: Dashboard/Search - Global search results
        public async Task<IActionResult> Search(string q, string type = "", string sort = "relevance")
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                return RedirectToAction(nameof(Index));
            }

            var currentUserId = GetCurrentUserId();
            var viewModel = new SearchResultsViewModel
            {
                Query = q,
                FileType = type,
                SortBy = sort
            };

            var query = _context.DriveFiles
                .Include(f => f.Owner)
                .Where(f => !f.IsDeleted &&
                    (f.OwnerId == currentUserId ||
                     f.FileShares.Any(fs => fs.SharedWithUserId == currentUserId) ||
                     f.FileShares.Any(fs => fs.IsPublic) ||
                     f.FileShares.Any(fs => fs.EveryOne)));

            // Apply search query
            query = query.Where(f => f.FileName.Contains(q) ||
                                   f.MimeType.Contains(q));

            // Apply file type filter
            if (!string.IsNullOrEmpty(type))
            {
                query = query.Where(f => f.FileExtension == type);
            }

            // Apply sorting
            query = sort.ToLower() switch
            {
                "name" => query.OrderBy(f => f.FileName),
                "size" => query.OrderByDescending(f => f.FileSize),
                "modified" => query.OrderByDescending(f => f.ModifiedAt),
                "created" => query.OrderByDescending(f => f.CreatedAt),
                _ => query.OrderByDescending(f => f.ModifiedAt) // relevance - default
            };

            viewModel.Results = await query.ToListAsync();
            viewModel.TotalResults = viewModel.Results.Count;

            // Log search activity
            await LogActivity("Search", $"Searched for: {q}");

            return View(viewModel);
        }

        // POST: Dashboard/ToggleTheme - Toggle dark/light mode
        [HttpPost]
        public IActionResult ToggleTheme(string theme)
        {
            Response.Cookies.Append("theme", theme, new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddYears(1),
                HttpOnly = true,
                IsEssential = true
            });

            return Json(new { success = true, theme = theme });
        }

        // GET: Dashboard/GetStorageUsage - API endpoint for storage usage
        public async Task<JsonResult> GetStorageUsage()
        {
            var currentUserId = GetCurrentUserId();
            var storageInfo = await _context.UserStorages
                .FirstOrDefaultAsync(us => us.UserId == currentUserId);

            var usagePercentage = storageInfo?.StorageQuota > 0
                ? (double)storageInfo.UsedStorage / storageInfo.StorageQuota * 100
                : 0;

            return Json(new
            {
                used = storageInfo?.UsedStorage ?? 0,
                quota = storageInfo?.StorageQuota ?? 10737418240,
                percentage = Math.Round((double)usagePercentage, 1),
                usedFormatted = FormatFileSize(storageInfo?.UsedStorage ?? 0),
                quotaFormatted = FormatFileSize(storageInfo?.StorageQuota ?? 10737418240)
            });
        }

        #region Helper Methods

        private async Task<List<StorageBreakdown>> GetStorageBreakdown(string userId)
        {
            var breakdown = await _context.DriveFiles
                .Where(f => f.OwnerId == userId && !f.IsDeleted && !f.IsFolder)
                .GroupBy(f => f.FileExtension)
                .Select(g => new StorageBreakdown
                {
                    FileType = g.Key,
                    Count = g.Count(),
                    TotalSize = g.Sum(f => f.FileSize)
                })
                .OrderByDescending(s => s.TotalSize)
                .ToListAsync();

            var totalSize = breakdown.Sum(s => s.TotalSize);
            foreach (var item in breakdown)
            {
                item.Percentage = totalSize > 0 ? (double)item.TotalSize / totalSize * 100 : 0;
            }

            return breakdown;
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

        private async Task LogActivity(string action, string description)
        {
            var activity = new FileActivityLog
            {
                Id = Guid.NewGuid(),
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

    #region View Models

    public class DashboardViewModel
    {
        public Guid? CurrentFolderId { get; set; }
        public UserStorage StorageInfo { get; set; }
        public List<DriveFile> RecentFiles { get; set; } = new();
        public List<DriveFile> FavouriteFiles { get; set; } = new();
        public List<SharedFileInfo> SharedFiles { get; set; } = new();
        public List<DriveFile> QuickAccessFolders { get; set; } = new();
        public List<StorageBreakdown> StorageBreakdown { get; set; } = new();
    }

    public class StorageManagementViewModel
    {
        public UserStorage StorageInfo { get; set; }
        public List<StorageBreakdown> StorageBreakdown { get; set; } = new();
        public List<DriveFile> LargeFiles { get; set; } = new();
        public int TotalFiles { get; set; }
        public int TotalFolders { get; set; }
    }

    public class SearchResultsViewModel
    {
        public string Query { get; set; }
        public string FileType { get; set; }
        public string SortBy { get; set; }
        public List<DriveFile> Results { get; set; } = new();
        public int TotalResults { get; set; }
    }

    public class StorageBreakdown
    {
        public string FileType { get; set; }
        public int Count { get; set; }
        public long TotalSize { get; set; }
        public double Percentage { get; set; }
    }

    #endregion
}
