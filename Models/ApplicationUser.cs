using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Sybil_MargretERP.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
        public bool IsCustomer { get; set; } = false;

        // Navigation properties
        public ICollection<UserRole> UserRoles { get; set; }
        public ICollection<UserSystemAccess> SystemAccesses { get; set; }
      
    }

    public class ApplicationRole : IdentityRole
    {
        public string Description { get; set; }
        public string SystemModule { get; set; } // ATS, HRMS, CRMS, Books, AMS
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<UserRole> UserRoles { get; set; }
    }

    // Junction table for User-Role relationship
    public class UserRole
    {
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        public string RoleId { get; set; }
        public ApplicationRole Role { get; set; }

        public string AssignedBy { get; set; } // Admin who assigned this role
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    }

    // System access control
    public class UserSystemAccess
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        public string SystemModule { get; set; } // ATS, HRMS, CRMS, Books, AMS
        public bool HasAccess { get; set; }
        public DateTime? AccessGrantedAt { get; set; }
        public string GrantedBy { get; set; } // Admin who granted access
    }

    public class LoginViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }

    public class UserRoleViewModel
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public List<RoleSelection> AvailableRoles { get; set; } = new();
        public List<string> SelectedRoles { get; set; } = new();
        public string FullName { get; internal set; }
        public bool IsActive { get; internal set; }
    }

    public class RoleSelection
    {
        public string RoleId { get; set; }
        public string RoleName { get; set; }
        public string SystemModule { get; set; }
        public bool IsSelected { get; set; }
        public string Description { get; internal set; }
    }

    public class SystemAccessViewModel
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public List<SystemAccess> SystemAccesses { get; set; } = new();
        public string FullName { get; internal set; }
        public string? Email { get; internal set; }
    }

    public class SystemAccess
    {
        public string SystemModule { get; set; }
        public string SystemName { get; set; }
        public bool HasAccess { get; set; }
        public int AccessId { get; internal set; }
    }
}
