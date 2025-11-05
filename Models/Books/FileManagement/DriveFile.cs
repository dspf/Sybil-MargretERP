using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sybil_MargretERP.Models.Books.FileManagement
{
    

    // Core File Entity
    public class DriveFile
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid? CurrentFolderId { get; set; }
        [Required]
        [MaxLength(500)]
        public string FileName { get; set; }

        [MaxLength(50)]
        public string FileExtension { get; set; }

        public long FileSize { get; set; }

        [Required]
        [MaxLength(100)]
        public string MimeType { get; set; }

        // File content stored as byte array or file path
        public byte[]? FileContent { get; set; }
        public string? FilePath { get; set; } // If storing files on disk

        // Folder structure
        public Guid? ParentFolderId { get; set; }
        public DriveFolder? ParentFolder { get; set; }

        // Ownership and metadata
        [Required]
        public string OwnerId { get; set; }
        public ApplicationUser Owner { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public DateTime? AccessedAt { get; set; }

        // File properties
        public bool IsFolder { get; set; } = false;
        public bool IsPublic { get; set; } = false;
        public bool IsFavourite { get; set; } = false;
        public bool IsDeleted { get; set; } = false;

        // Versioning
        public int Version { get; set; } = 1;
        public Guid? PreviousVersionId { get; set; }
        public DriveFile? PreviousVersion { get; set; }

        // Navigation properties
        public ICollection<FileShare> FileShares { get; set; } = new List<FileShare>();
        public ICollection<FileVersion> FileVersions { get; set; } = new List<FileVersion>();
        public ICollection<FileActivityLog> ActivityLogs { get; set; } = new List<FileActivityLog>();
        public ICollection<FileComment> Comments { get; set; } = new List<FileComment>();
    }

    // Folder entity (inherits from DriveFile but with additional properties)
    public class DriveFolder
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [MaxLength(500)]
        public string FolderName { get; set; }

        public Guid? ParentFolderId { get; set; }
        public DriveFolder? ParentFolder { get; set; }

        [Required]
        public string OwnerId { get; set; }
        public ApplicationUser Owner { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;

        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        public ICollection<DriveFile> Files { get; set; } = new List<DriveFile>();
        public ICollection<DriveFolder> ChildFolders { get; set; } = new List<DriveFolder>();
        public ICollection<FileShare> FolderShares { get; set; } = new List<FileShare>();
    }

    // File Sharing and Permissions
    // In your FileShare entity class, add these properties:
    public class FileShare
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid FileId { get; set; }

        public DriveFile File { get; set; }

        public Guid? FolderId { get; set; }
        public DriveFolder? Folder { get; set; }

        // Sharing with specific user, role, or public
        public string? SharedWithUserId { get; set; }
        public ApplicationUser? SharedWithUser { get; set; }

        public string? SharedWithRoleId { get; set; }
        public ApplicationRole? SharedWithRole { get; set; }

        public bool IsPublic { get; set; } = false;
        public bool EveryOne { get; set; } = false;

        // Permissions
        public bool CanRead { get; set; } = true;
        public bool CanWrite { get; set; } = false;
        public bool CanShare { get; set; } = false;
        public bool CanDelete { get; set; } = false;

        public DateTime SharedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; }

        // ADD THESE MISSING PROPERTIES:
        public string SharedById { get; set; }
        public ApplicationUser SharedBy { get; set; }
    }

    // File Versioning
    public class FileVersion
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid FileId { get; set; }
        public DriveFile File { get; set; }

        public int VersionNumber { get; set; }

        [MaxLength(500)]
        public string? VersionName { get; set; } // Manual version name

        public string? ChangeDescription { get; set; }

        public byte[]? FileContent { get; set; }
        public string? FilePath { get; set; }

        public long FileSize { get; set; }

        public string CreatedById { get; set; }
        public ApplicationUser CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsAutoVersion { get; set; } = true;
    }

    // Activity Logging
    public class FileActivityLog
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid FileId { get; set; }
        public DriveFile File { get; set; }

        [Required]
        [MaxLength(50)]
        public string Action { get; set; } // Created, Modified, Viewed, Downloaded, Shared, etc.

        public string? Description { get; set; }

        public string? OldValues { get; set; } // JSON of previous values
        public string? NewValues { get; set; } // JSON of new values

        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }

        public string PerformedById { get; set; }
        public ApplicationUser PerformedBy { get; set; }

        public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
    }

    // Comments and Collaboration
    public class FileComment
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid FileId { get; set; }
        public DriveFile File { get; set; }

        [Required]
        public string Content { get; set; }

        public Guid? ParentCommentId { get; set; }
        public FileComment? ParentComment { get; set; }

        // For annotations - store position in document
        public string? AnnotationData { get; set; } // JSON for annotation coordinates
        public bool IsResolved { get; set; } = false;

        public string CreatedById { get; set; }
        public ApplicationUser CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ModifiedAt { get; set; }

        // Navigation properties
        public ICollection<FileComment> Replies { get; set; } = new List<FileComment>();
    }

    // Real-time Collaboration
    public class DocumentSession
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid FileId { get; set; }
        public DriveFile File { get; set; }

        public string SessionData { get; set; } // JSON for collaborative editing state

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime? EndedAt { get; set; }

        public string StartedById { get; set; }
        public ApplicationUser StartedBy { get; set; }

        public ICollection<SessionParticipant> Participants { get; set; } = new List<SessionParticipant>();
    }

    public class SessionParticipant
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid SessionId { get; set; }
        public DocumentSession Session { get; set; }

        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LeftAt { get; set; }

        public string? CursorPosition { get; set; } // JSON for user's cursor position
        public bool IsActive { get; set; } = true;
    }

    // Storage Management
    public class UserStorage
    {
        [Key]
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        public long UsedStorage { get; set; } = 0; // in bytes
        public long? StorageQuota { get; set; } // null for unlimited

        public DateTime LastCalculated { get; set; } = DateTime.UtcNow;

        // Pool storage settings
        public bool UsePoolStorage { get; set; } = false;
        public Guid? StoragePoolId { get; set; }
        public StoragePool? StoragePool { get; set; }
    }

    public class StoragePool
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [MaxLength(100)]
        public string PoolName { get; set; }

        public long TotalStorage { get; set; } // Total allocated storage for pool
        public long UsedStorage { get; set; } = 0;

        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<UserStorage> PoolUsers { get; set; } = new List<UserStorage>();
    }

    // Multi-part upload for large files
    public class FileUploadSession
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [MaxLength(500)]
        public string FileName { get; set; }

        public long TotalFileSize { get; set; }
        public int TotalChunks { get; set; }
        public int UploadedChunks { get; set; } = 0;

        public string? DestinationFolderId { get; set; }

        [Required]
        public string OwnerId { get; set; }
        public ApplicationUser Owner { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }

        public UploadStatus Status { get; set; } = UploadStatus.InProgress;

        public ICollection<UploadChunk> Chunks { get; set; } = new List<UploadChunk>();
    }

    public class UploadChunk
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid SessionId { get; set; }
        public FileUploadSession Session { get; set; }

        public int ChunkNumber { get; set; }
        public long ChunkSize { get; set; }
        public byte[] ChunkData { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }

    public enum UploadStatus
    {
        InProgress,
        Completed,
        Failed,
        Cancelled
    }
}
