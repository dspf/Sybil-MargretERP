using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using Sybil_MargretERP.Models.CRMS.POPIA_Compliance_Models;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Sybil_MargretERP.Controllers.CRMS.Customer_Management
{
    public class CustomerManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CustomerManagementController> _logger;

        public CustomerManagementController(ApplicationDbContext context, ILogger<CustomerManagementController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Customer Master Data Management

        // GET: CustomerManagement/Customers
        public async Task<IActionResult> Customers()
        {
            var customers = await _context.Customers
                .Include(c => c.CustomerContacts)
                .Include(c => c.CustomerAddresses)
                .Where(c => c.DeletedAt == null)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(customers);
        }

        // GET: CustomerManagement/CustomerDetails/5
        public async Task<IActionResult> CustomerDetails(Guid id)
        {
            var customer = await _context.Customers
                .Include(c => c.CustomerContacts)
                .Include(c => c.CustomerAddresses)
                .Include(c => c.Quotations)
                .Include(c => c.SupportTickets)
                .FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // GET: CustomerManagement/CreateCustomer
        public async Task<IActionResult> CreateCustomer()
        {
            await PopulateCustomerViewData();
            return View();
        }

        // POST: CustomerManagement/CreateCustomer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCustomer(CustomerViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var customer = new Customer
                    {
                        Id = Guid.NewGuid(),
                        CustomerNumber = await GenerateCustomerNumber(),
                        CustomerName = model.CustomerName,
                        CustomerType = model.CustomerType,
                        Status = CustomerStatus.Lead,
                        Industry = model.Industry,
                        BusinessSegment = model.BusinessSegment,
                        CustomerTier = model.CustomerTier,
                        TaxNumber = model.TaxNumber,
                        VatNumber = model.VatNumber,
                        CreditLimit = model.CreditLimit,
                        PaymentTerms = model.PaymentTerms,
                        Source = model.Source,
                        AssignedTo = model.AssignedTo,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = GetCurrentUserId()
                    };

                    _context.Add(customer);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Customer created successfully!";
                    return RedirectToAction(nameof(CustomerDetails), new { id = customer.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating customer");
                    ModelState.AddModelError("", "Error creating customer. Please try again.");
                }
            }

            await PopulateCustomerViewData();
            return View(model);
        }

        // GET: CustomerManagement/EditCustomer/5
        public async Task<IActionResult> EditCustomer(Guid id)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null);

            if (customer == null)
            {
                return NotFound();
            }

            var model = new CustomerViewModel
            {
                Id = customer.Id,
                CustomerName = customer.CustomerName,
                CustomerType = customer.CustomerType,
                Industry = customer.Industry,
                BusinessSegment = customer.BusinessSegment,
                CustomerTier = customer.CustomerTier,
                TaxNumber = customer.TaxNumber,
                VatNumber = customer.VatNumber,
                CreditLimit = customer.CreditLimit,
                PaymentTerms = customer.PaymentTerms,
                Source = customer.Source,
                AssignedTo = customer.AssignedTo
            };

            await PopulateCustomerViewData();
            return View(model);
        }

        // POST: CustomerManagement/EditCustomer/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCustomer(Guid id, CustomerViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var customer = await _context.Customers
                        .FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null);

                    if (customer == null)
                    {
                        return NotFound();
                    }

                    customer.CustomerName = model.CustomerName;
                    customer.CustomerType = model.CustomerType;
                    customer.Industry = model.Industry;
                    customer.BusinessSegment = model.BusinessSegment;
                    customer.CustomerTier = model.CustomerTier;
                    customer.TaxNumber = model.TaxNumber;
                    customer.VatNumber = model.VatNumber;
                    customer.CreditLimit = model.CreditLimit;
                    customer.PaymentTerms = model.PaymentTerms;
                    customer.Source = model.Source;
                    customer.AssignedTo = model.AssignedTo;
                    customer.ModifiedAt = DateTime.UtcNow;
                    customer.ModifiedBy = GetCurrentUserId();

                    _context.Update(customer);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Customer updated successfully!";
                    return RedirectToAction(nameof(CustomerDetails), new { id = customer.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating customer");
                    ModelState.AddModelError("", "Error updating customer. Please try again.");
                }
            }

            await PopulateCustomerViewData();
            return View(model);
        }

        #endregion

        #region 2. Customer Contact Management

        // GET: CustomerManagement/CustomerContacts/5
        public async Task<IActionResult> CustomerContacts(Guid customerId)
        {
            var customer = await _context.Customers
                .Include(c => c.CustomerContacts)
                .FirstOrDefaultAsync(c => c.Id == customerId && c.DeletedAt == null);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // GET: CustomerManagement/CreateContact/5
        public async Task<IActionResult> CreateContact(Guid customerId)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == customerId && c.DeletedAt == null);

            if (customer == null)
            {
                return NotFound();
            }

            var model = new CustomerContactViewModel
            {
                CustomerId = customerId,
                CustomerName = customer.CustomerName
            };

            await PopulateContactViewData();
            return View(model);
        }

        // POST: CustomerManagement/CreateContact
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateContact(CustomerContactViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var contact = new CustomerContact
                    {
                        Id = Guid.NewGuid(),
                        CustomerId = model.CustomerId,
                        Salutation = model.Salutation,
                        FirstName = model.FirstName,
                        LastName = model.LastName,
                        JobTitle = model.JobTitle,
                        Department = model.Department,
                        Email = model.Email,
                        MobilePhone = model.MobilePhone,
                        WorkPhone = model.WorkPhone,
                        IsPrimaryContact = model.IsPrimaryContact,
                        DecisionMakerLevel = model.DecisionMakerLevel,
                        PreferredContactMethod = model.PreferredContactMethod,
                        MarketingCommunicationsOptIn = model.MarketingCommunicationsOptIn,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = GetCurrentUserId()
                    };

                    _context.Add(contact);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Contact created successfully!";
                    return RedirectToAction(nameof(CustomerContacts), new { customerId = model.CustomerId });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating contact");
                    ModelState.AddModelError("", "Error creating contact. Please try again.");
                }
            }

            await PopulateContactViewData();
            return View(model);
        }

        #endregion

        #region 3. POPIA Compliance Management

        // GET: CustomerManagement/CustomerConsents/5
        public async Task<IActionResult> CustomerConsents(Guid customerId)
        {
            var customer = await _context.Customers
                .Include(c => c.CustomerContacts)
                .Include(c => c.CustomerConsents)
                .FirstOrDefaultAsync(c => c.Id == customerId && c.DeletedAt == null);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // GET: CustomerManagement/RecordConsent/5
        public async Task<IActionResult> RecordConsent(Guid customerId)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == customerId && c.DeletedAt == null);

            if (customer == null)
            {
                return NotFound();
            }

            var model = new CustomerConsentViewModel
            {
                CustomerId = customerId,
                CustomerName = customer.CustomerName,
                ConsentGivenAt = DateTime.UtcNow,
                ConsentExpiryDate = DateTime.UtcNow.AddYears(1)
            };

            return View(model);
        }

        // POST: CustomerManagement/RecordConsent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordConsent(CustomerConsentViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var consent = new CustomerConsent
                    {
                        Id = Guid.NewGuid(),
                        CustomerId = model.CustomerId,
                        ConsentType = model.ConsentType,
                        ConsentGiven = model.ConsentGiven,
                        ConsentGivenAt = model.ConsentGivenAt,
                        ConsentExpiryDate = model.ConsentExpiryDate,
                        ConsentMethod = model.ConsentMethod,
                        ConsentText = model.ConsentText
                    };

                    _context.Add(consent);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Consent recorded successfully!";
                    return RedirectToAction(nameof(CustomerConsents), new { customerId = model.CustomerId });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error recording consent");
                    ModelState.AddModelError("", "Error recording consent. Please try again.");
                }
            }

            return View(model);
        }

        // GET: CustomerManagement/ComplianceAudit
        public async Task<IActionResult> ComplianceAudit()
        {
            var auditLogs = await _context.ComplianceAudits
                .OrderByDescending(ca => ca.PerformedAt)
                .Take(100)
                .ToListAsync();

            return View(auditLogs);
        }

        #endregion

        #region 4. Analytics and Reporting

        // GET: CustomerManagement/CustomerAnalytics
        public async Task<IActionResult> CustomerAnalytics()
        {
            var analytics = new CustomerAnalyticsViewModel
            {
                TotalCustomers = await _context.Customers.CountAsync(c => c.DeletedAt == null),
                ActiveCustomers = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Active && c.DeletedAt == null),
                LeadCustomers = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Lead && c.DeletedAt == null),
                ProspectCustomers = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Prospect && c.DeletedAt == null)
            };

            // Customer type distribution
            var typeDistribution = await _context.Customers
                .Where(c => c.DeletedAt == null)
                .GroupBy(c => c.CustomerType)
                .Select(g => new CustomerTypeStat
                {
                    CustomerType = g.Key,
                    Count = g.Count(),
                    Percentage = (double)g.Count() / analytics.TotalCustomers * 100
                })
                .ToListAsync();

            analytics.TypeDistribution = typeDistribution;

            // Industry distribution
            var industryDistribution = await _context.Customers
                .Where(c => c.DeletedAt == null && !string.IsNullOrEmpty(c.Industry))
                .GroupBy(c => c.Industry)
                .Select(g => new IndustryStat
                {
                    Industry = g.Key,
                    Count = g.Count(),
                    Percentage = (double)g.Count() / analytics.TotalCustomers * 100
                })
                .OrderByDescending(s => s.Count)
                .Take(10)
                .ToListAsync();

            analytics.IndustryDistribution = industryDistribution;

            return View(analytics);
        }

        // GET: CustomerManagement/CustomerGrowth
        public async Task<IActionResult> CustomerGrowth()
        {
            var growthData = await _context.Customers
                .Where(c => c.CreatedAt >= DateTime.UtcNow.AddMonths(-12))
                .GroupBy(c => new { Year = c.CreatedAt.Year, Month = c.CreatedAt.Month })
                .Select(g => new CustomerGrowth
                {
                    Period = $"{g.Key.Year}-{g.Key.Month:D2}",
                    NewCustomers = g.Count(),
                    ActiveCustomers = g.Count(c => c.Status == CustomerStatus.Active)
                })
                .OrderBy(g => g.Period)
                .ToListAsync();

            return View(growthData);
        }

        #endregion

        #region Helper Methods

        private async Task PopulateCustomerViewData()
        {
            ViewBag.CustomerTypes = new SelectList(Enum.GetValues(typeof(CustomerType)).Cast<CustomerType>());
            ViewBag.CustomerTiers = new SelectList(Enum.GetValues(typeof(CustomerTier)).Cast<CustomerTier>());
            ViewBag.PaymentTerms = new SelectList(Enum.GetValues(typeof(PaymentTerms)).Cast<PaymentTerms>());
            ViewBag.Industries = new SelectList(Enum.GetValues(typeof(SAIndustry)).Cast<SAIndustry>());

            ViewBag.Employees = new SelectList(
                await _context.Employees
                    .Where(e => e.Status == EmployeeStatus.Active)
                    .Select(e => new { e.Id, Display = $"{e.FullName} - {e.EmployeeNumber}" })
                    .ToListAsync(),
                "Id", "Display");
        }

        private async Task PopulateContactViewData()
        {
            ViewBag.Salutations = new SelectList(Enum.GetValues(typeof(Salutation)).Cast<Salutation>());
            ViewBag.DecisionMakerLevels = new SelectList(Enum.GetValues(typeof(DecisionMakerLevel)).Cast<DecisionMakerLevel>());
            ViewBag.ContactMethods = new SelectList(Enum.GetValues(typeof(ContactMethod)).Cast<ContactMethod>());
        }

        private async Task<string> GenerateCustomerNumber()
        {
            var lastCustomer = await _context.Customers
                .OrderByDescending(c => c.CreatedAt)
                .FirstOrDefaultAsync();

            var lastNumber = lastCustomer?.CustomerNumber != null
                ? int.Parse(lastCustomer.CustomerNumber.Replace("CUST", ""))
                : 0;

            return $"CUST{(lastNumber + 1):D6}";
        }

        private Guid GetCurrentUserIdGuid()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("No user ID found in claims. Using system fallback.");
                return Guid.Empty;
            }

            if (Guid.TryParse(userId, out Guid result))
            {
                return result;
            }

            _logger.LogWarning("Invalid GUID format in user claims. Using system fallback.");
            return Guid.Empty;
        }

        private string GetCurrentUserId()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                // For development/demo purposes - in production, you might want to throw an exception
                _logger.LogWarning("No user ID found in claims. Using system fallback.");
                return "system";
            }

            return userId; // This returns the string representation of the GUID
        }

        #endregion
    }

    #region View Models

    public class CustomerViewModel
    {
        public Guid? Id { get; set; }

        [Required]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Required]
        [Display(Name = "Customer Type")]
        public CustomerType CustomerType { get; set; }

        [Display(Name = "Industry")]
        public string Industry { get; set; }

        [Display(Name = "Business Segment")]
        public string BusinessSegment { get; set; }

        [Required]
        [Display(Name = "Customer Tier")]
        public CustomerTier CustomerTier { get; set; }

        [Display(Name = "Tax Number")]
        public string TaxNumber { get; set; }

        [Display(Name = "VAT Number")]
        public string VatNumber { get; set; }

        [Display(Name = "Credit Limit")]
        [Range(0, double.MaxValue)]
        public decimal CreditLimit { get; set; }

        [Required]
        [Display(Name = "Payment Terms")]
        public PaymentTerms PaymentTerms { get; set; }

        [Display(Name = "Source")]
        public string Source { get; set; }

        [Display(Name = "Assigned To")]
        public Guid? AssignedTo { get; set; }
    }

    public class CustomerContactViewModel
    {
        public Guid CustomerId { get; set; }
        public string CustomerName { get; set; }

        [Required]
        [Display(Name = "Salutation")]
        public Salutation Salutation { get; set; }

        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; }

        [Display(Name = "Job Title")]
        public string JobTitle { get; set; }

        [Display(Name = "Department")]
        public string Department { get; set; }

        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Display(Name = "Mobile Phone")]
        public string MobilePhone { get; set; }

        [Display(Name = "Work Phone")]
        public string WorkPhone { get; set; }

        [Display(Name = "Primary Contact")]
        public bool IsPrimaryContact { get; set; }

        [Display(Name = "Decision Maker Level")]
        public DecisionMakerLevel DecisionMakerLevel { get; set; }

        [Display(Name = "Preferred Contact Method")]
        public ContactMethod PreferredContactMethod { get; set; }

        [Display(Name = "Marketing Communications Opt-in")]
        public bool MarketingCommunicationsOptIn { get; set; }
    }

    public class CustomerConsentViewModel
    {
        public Guid CustomerId { get; set; }
        public string CustomerName { get; set; }

        [Required]
        [Display(Name = "Consent Type")]
        public string ConsentType { get; set; }

        [Required]
        [Display(Name = "Consent Given")]
        public bool ConsentGiven { get; set; }

        [Required]
        [Display(Name = "Consent Given At")]
        public DateTime ConsentGivenAt { get; set; }

        [Required]
        [Display(Name = "Consent Expiry Date")]
        public DateTime ConsentExpiryDate { get; set; }

        [Required]
        [Display(Name = "Consent Method")]
        public string ConsentMethod { get; set; }

        [Display(Name = "Consent Text")]
        public string ConsentText { get; set; }
    }

    public class CustomerAnalyticsViewModel
    {
        public int TotalCustomers { get; set; }
        public int ActiveCustomers { get; set; }
        public int LeadCustomers { get; set; }
        public int ProspectCustomers { get; set; }
        public List<CustomerTypeStat> TypeDistribution { get; set; } = new();
        public List<IndustryStat> IndustryDistribution { get; set; } = new();
    }

    public class CustomerTypeStat
    {
        public CustomerType CustomerType { get; set; }
        public int Count { get; set; }
        public double Percentage { get; set; }
    }

    public class IndustryStat
    {
        public string Industry { get; set; }
        public int Count { get; set; }
        public double Percentage { get; set; }
    }

    public class CustomerGrowth
    {
        public string Period { get; set; }
        public int NewCustomers { get; set; }
        public int ActiveCustomers { get; set; }
    }

    #endregion
}

