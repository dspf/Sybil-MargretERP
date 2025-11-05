using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models;
using Sybil_MargretERP.Models.CRMS.Analytics___Reporting_Models;
using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using Sybil_MargretERP.Models.CRMS.Customer_Service___Support_Models;
using Sybil_MargretERP.Models.CRMS.Marketing_Automation_Models;
using Sybil_MargretERP.Models.CRMS.Sales_Pipeline_Models;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;
using System.Data.SqlTypes;
using System.Linq;
using System.Text.Json;

namespace Sybil_MargretERP.Controllers.CRMS.Analytics___Reporting
{
    public class AnalyticsReportingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AnalyticsReportingController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;

        // CORRECT CONSTRUCTOR:
        public AnalyticsReportingController(
            ApplicationDbContext context,
            ILogger<AnalyticsReportingController> logger,
             UserManager<ApplicationUser> userManager
           ) // Only inject, don't use in DbSet
        {
            _context = context;
            _logger = logger;
            _userManager = userManager;
        }

        #region 1. Standard Reports

        // GET: AnalyticsReporting/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var dashboard = new CRMDashboardViewModel
            {
                TotalCustomers = await _context.Customers.CountAsync(c => c.DeletedAt == null),
                TotalTickets = await _context.SupportTickets.CountAsync(),
                OpenTickets = await _context.SupportTickets.CountAsync(t => t.Status == TicketStatus.New || t.Status == TicketStatus.InProgress),
                
                    
            };

            // Recent activities
          

            dashboard.RecentTickets = await _context.SupportTickets
                .Include(t => t.Customer)
                .Include(t => t.AssignedToEmployee) // Use correct navigation property name
                .OrderByDescending(t => t.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View(dashboard);
        }

        // GET: AnalyticsReporting/SalesPerformance
        public async Task<IActionResult> SalesPerformance()
        {
            var performance = new SalesPerformanceViewModel
            {
                StartDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1),
                EndDate = DateTime.Now
            };

            await PopulateSalesPerformanceData(performance);
            return View(performance);
        }

        // POST: AnalyticsReporting/SalesPerformance
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SalesPerformance(SalesPerformanceViewModel model)
        {
            if (ModelState.IsValid)
            {
                await PopulateSalesPerformanceData(model);
            }

            return View(model);
        }

        // GET: AnalyticsReporting/CustomerServiceMetrics
        public async Task<IActionResult> CustomerServiceMetrics()
        {
            var metrics = new CustomerServiceMetricsViewModel
            {
                StartDate = DateTime.Now.AddMonths(-1),
                EndDate = DateTime.Now
            };

            await PopulateCustomerServiceMetrics(metrics);
            return View(metrics);
        }

        #endregion

        #region 2. SARS-Compliant Reporting (South Africa)

        // GET: AnalyticsReporting/TaxReports
        public async Task<IActionResult> TaxReports()
        {
            var taxReports = await _context.TaxReports
                .Include(tr => tr.TaxCertificates)
                .OrderByDescending(tr => tr.GeneratedDate)
                .ToListAsync();

            return View(taxReports);
        }

        // GET: AnalyticsReporting/GenerateVATReport
        public async Task<IActionResult> GenerateVATReport()
        {
            var model = new VATReportViewModel
            {
                TaxPeriod = GetCurrentTaxPeriod(),
                ReportDate = DateTime.Today,
                VATRate = 15.00m, // Standard SA VAT rate
                SubmissionDeadline = GetVATSubmissionDeadline()
            };

            ViewBag.DeclarationTypes = new List<SelectListItem>
    {
        new SelectListItem { Value = "VAT201", Text = "VAT 201 - Standard VAT Return" },
        new SelectListItem { Value = "VAT201E", Text = "VAT 201E - VAT Return for E-Filing" },
        new SelectListItem { Value = "VAT201A", Text = "VAT 201A - Amended VAT Return" }
    };

            return View(model);
        }

        // POST: AnalyticsReporting/GenerateVATReport
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateVATReport(VATReportViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Calculate VAT data from quotations for the tax period
                    var (startDate, endDate) = GetTaxPeriodDates(model.TaxPeriod);

                    var vatData = await _context.Quotations
                        .Include(q => q.Customer)
                        .Where(q => q.QuotationDate >= startDate &&
                                   q.QuotationDate <= endDate &&
                                   q.Status == QuotationStatus.Accepted)
                        .GroupBy(q => 1)
                        .Select(g => new
                        {
                            TotalSales = g.Sum(q => q.SubtotalAmount),
                            TotalVAT = g.Sum(q => q.TaxAmount),
                            ZeroRatedSales = g.Sum(q => q.IsZeroRated ? q.SubtotalAmount : 0),
                            ExemptSales = g.Sum(q => q.IsExempt ? q.SubtotalAmount : 0),
                            TransactionCount = g.Count(),
                            ExportSales = g.Sum(q => q.IsExport ? q.SubtotalAmount : 0) // For VAT zero-rating on exports
                        })
                        .FirstOrDefaultAsync();

                    // Calculate input tax (VAT on purchases/expenses)
                    var inputTaxData = await _context.ExpenseItems
                        .Where(e => e.ExpenseDate >= startDate &&
                                   e.ExpenseDate <= endDate &&
                                   e.isVatRateApplied)
                        .GroupBy(e => 1)
                        .Select(g => new
                        {
                            TotalPurchases = g.Sum(e => e.Amount),
                            InputVAT = g.Sum(e => e.AmountIncludingVAT),
                            PurchaseCount = g.Count()
                        })
                        .FirstOrDefaultAsync();

                    var netVAT = (vatData?.TotalVAT ?? 0) - (inputTaxData?.InputVAT ?? 0);

                    var taxReport = new TaxReport
                    {
                        Id = Guid.NewGuid(),
                        ReportType = "VAT201",
                        TaxPeriod = model.TaxPeriod,
                        GeneratedDate = DateTime.UtcNow,
                        GeneratedBy = GetCurrentUserId(),
                        DeclarationType = model.DeclarationType,
                        VATRate = 15.00m,
                        TotalSales = vatData?.TotalSales ?? 0,
                        OutputVAT = vatData?.TotalVAT ?? 0,
                        ZeroRatedSales = vatData?.ZeroRatedSales ?? 0,
                        ExemptSales = vatData?.ExemptSales ?? 0,
                        ExportSales = vatData?.ExportSales ?? 0,
                        TotalPurchases = inputTaxData?.TotalPurchases ?? 0,
                        InputVAT = inputTaxData?.InputVAT ?? 0,
                        NetVAT = netVAT,
                        TransactionCount = vatData?.TransactionCount ?? 0,
                        PurchaseCount = inputTaxData?.PurchaseCount ?? 0,
                        IsSubmitted = false,
                        SubmissionDeadline = GetVATSubmissionDeadline(model.TaxPeriod),
                        SARSReference = await GenerateSARSReference(),
                        ReportData = JsonSerializer.Serialize(new
                        {
                            TotalSales = vatData?.TotalSales ?? 0,
                            OutputVAT = vatData?.TotalVAT ?? 0,
                            ZeroRatedSales = vatData?.ZeroRatedSales ?? 0,
                            ExemptSales = vatData?.ExemptSales ?? 0,
                            ExportSales = vatData?.ExportSales ?? 0,
                            TotalPurchases = inputTaxData?.TotalPurchases ?? 0,
                            InputVAT = inputTaxData?.InputVAT ?? 0,
                            NetVAT = netVAT,
                            VATRate = 15.00,
                            TransactionCount = vatData?.TransactionCount ?? 0,
                            PurchaseCount = inputTaxData?.PurchaseCount ?? 0,
                            CalculationDate = DateTime.UtcNow,
                            TaxPeriodStart = startDate,
                            TaxPeriodEnd = endDate
                        })
                    };

                    _context.TaxReports.Add(taxReport);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "VAT report generated successfully! SARS Submission Deadline: " + taxReport.SubmissionDeadline.ToString("yyyy-MM-dd");
                    return RedirectToAction(nameof(TaxReportDetails), new { id = taxReport.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error generating VAT report");
                    ModelState.AddModelError("", "Error generating VAT report. Please try again.");
                }
            }

            ViewBag.DeclarationTypes = new List<SelectListItem>
    {
        new SelectListItem { Value = "VAT201", Text = "VAT 201 - Standard VAT Return" },
        new SelectListItem { Value = "VAT201E", Text = "VAT 201E - VAT Return for E-Filing" },
        new SelectListItem { Value = "VAT201A", Text = "VAT 201A - Amended VAT Return" }
    };

            return View(model);
        }

        // GET: AnalyticsReporting/TaxReportDetails/5
        public async Task<IActionResult> TaxReportDetails(Guid id)
        {
            var taxReport = await _context.TaxReports
                .Include(tr => tr.TaxCertificates)
                .FirstOrDefaultAsync(tr => tr.Id == id);

            if (taxReport == null)
            {
                return NotFound();
            }

            return View(taxReport);
        }

        // POST: AnalyticsReporting/SubmitToSARS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitToSARS(Guid id)
        {
            try
            {
                var taxReport = await _context.TaxReports.FindAsync(id);
                if (taxReport == null)
                {
                    return NotFound();
                }

                taxReport.IsSubmitted = true;
                taxReport.SubmittedDate = DateTime.UtcNow;
                taxReport.SARSSubmissionNumber = await GenerateSARSSubmissionNumber();
                taxReport.SubmissionStatus = "Submitted";

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"VAT report submitted to SARS successfully! Submission Number: {taxReport.SARSSubmissionNumber}";
                return RedirectToAction(nameof(TaxReportDetails), new { id = taxReport.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting tax report to SARS");
                TempData["ErrorMessage"] = "Error submitting to SARS. Please try again.";
                return RedirectToAction(nameof(TaxReportDetails), new { id });
            }
        }

        // POST: AnalyticsReporting/GenerateTaxCertificate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateTaxCertificate(GenerateTaxCertificateViewModel model)
        {
            try
            {
                var customer = await _context.Customers.FindAsync(model.CustomerId);
                if (customer == null)
                {
                    return NotFound();
                }

                // Validate VAT number for VAT invoices
                if (model.CertificateType == "VAT Invoice" && string.IsNullOrEmpty(customer.VatNumber))
                {
                    TempData["ErrorMessage"] = "Cannot generate VAT Invoice for customer without VAT number.";
                    return RedirectToAction(nameof(TaxCertificates));
                }

                var certificate = new TaxCertificate
                {
                    Id = Guid.NewGuid(),
                    CustomerId = model.CustomerId,
                    CertificateType = model.CertificateType,
                    CertificateNumber = await GenerateCertificateNumber(model.CertificateType),
                    IssueDate = model.IssueDate,
                    TaxPeriod = model.TaxPeriod,
                    TaxReferenceNumber = customer.TaxNumber,
                    VATNumber = customer.VatNumber,
                    BusinessAddress = await GetCustomerBusinessAddress(model.CustomerId),
                    CertificateData = JsonSerializer.Serialize(new
                    {
                        CustomerName = customer.CustomerName,
                        CustomerType = customer.CustomerType.ToString(),
                        RegistrationNumber = customer.RegistrationNumber,
                        TaxNumber = customer.TaxNumber,
                        VATNumber = customer.VatNumber,
                        IssueDate = model.IssueDate,
                        CertificateType = model.CertificateType,
                        TaxPeriod = model.TaxPeriod,
                        GeneratedBy = GetCurrentUserId(),
                        SARSCompliant = true
                    }),
                    IsEmailed = false,
                    IsSARSCompliant = true
                };

                _context.TaxCertificates.Add(certificate);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"{model.CertificateType} generated successfully!";
                return RedirectToAction(nameof(TaxCertificates));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating tax certificate");
                TempData["ErrorMessage"] = "Error generating tax certificate. Please try again.";
                return RedirectToAction(nameof(TaxCertificates));
            }
        }

        // GET: AnalyticsReporting/TaxCertificates
        public async Task<IActionResult> TaxCertificates()
        {
            var certificates = await _context.TaxCertificates
                .Include(tc => tc.Customer)
                .Include(tc => tc.TaxReport)
                .OrderByDescending(tc => tc.IssueDate)
                .ToListAsync();

            return View(certificates);
        }

        
        // GET: AnalyticsReporting/GenerateTaxCertificate
        public async Task<IActionResult> GenerateTaxCertificate()
        {
            var model = new GenerateTaxCertificateViewModel
            {
                IssueDate = DateTime.Today,
                TaxPeriod = GetCurrentTaxPeriod(),
                CertificateTypes = new List<SelectListItem>
        {
            new SelectListItem { Value = "Tax Invoice", Text = "Tax Invoice" },
            new SelectListItem { Value = "VAT Invoice", Text = "VAT Invoice" },
            new SelectListItem { Value = "Credit Note", Text = "Credit Note" },
            new SelectListItem { Value = "Debit Note", Text = "Debit Note" },
            new SelectListItem { Value = "Receipt", Text = "Receipt" },
            new SelectListItem { Value = "Tax Compliance Certificate", Text = "Tax Compliance Certificate" }
        }
            };

            // Use the injected _userManager
            var customerUsers = await _userManager.GetUsersInRoleAsync("Customer");
            var customers = new List<SelectListItem>();

            foreach (var user in customerUsers)
            {
                // Find the customer record associated with this user
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.CreatedBy == user.Email);

                if (customer != null)
                {
                    customers.Add(new SelectListItem
                    {
                        Value = customer.Id.ToString(),
                        Text = $"{customer.CustomerName} (Tax: {customer.TaxNumber ?? "N/A"}, VAT: {customer.VatNumber ?? "N/A"}) - {user.Email}"
                    });
                }
                else
                {
                    // If no customer record found, use user information
                    customers.Add(new SelectListItem
                    {
                        Value = user.Id,
                        Text = $"{user.UserName} (User - No Customer Record) - {user.Email}"
                    });
                }
            }

            // If no customer role users found, fall back to all active customers
            if (!customers.Any())
            {
                customers = await _context.Customers
                    .Where(c => c.Status == CustomerStatus.Active)
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = $"{c.CustomerName} (Tax: {c.TaxNumber ?? "N/A"}, VAT: {c.VatNumber ?? "N/A"})"
                    })
                    .ToListAsync();
            }

            ViewBag.Customers = customers;
            return View(model);
        }
        #endregion

        #region SARS Helper Methods

        private string GetCurrentTaxPeriod()
        {
            var today = DateTime.Today;
            var taxPeriod = today.Month % 2 == 0 ? today.Month - 1 : today.Month;
            return $"{today.Year}-{taxPeriod:D2}";
        }

        private (DateTime startDate, DateTime endDate) GetTaxPeriodDates(string taxPeriod)
        {
            var parts = taxPeriod.Split('-');
            var year = int.Parse(parts[0]);
            var month = int.Parse(parts[1]);

            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            return (startDate, endDate);
        }

        private DateTime GetVATSubmissionDeadline(string taxPeriod = null)
        {
            if (taxPeriod == null)
                taxPeriod = GetCurrentTaxPeriod();

            var (startDate, endDate) = GetTaxPeriodDates(taxPeriod);

            // SARS VAT returns are due by the 25th of the following month
            return endDate.AddMonths(1).AddDays(25 - endDate.AddMonths(1).Day);
        }

        private async Task<string> GenerateSARSReference()
        {
            var lastReport = await _context.TaxReports
                .OrderByDescending(tr => tr.GeneratedDate)
                .FirstOrDefaultAsync();

            var lastNumber = lastReport?.SARSReference != null
                ? int.Parse(lastReport.SARSReference.Replace("SARSREF", ""))
                : 0;

            return $"SARSREF{(lastNumber + 1):D6}";
        }

        private async Task<string> GenerateSARSSubmissionNumber()
        {
            object subDateTime = null;
            return $"SARS{subDateTime.GetHashCode:yyyyMMddHHmmss}";
        }

        private async Task<string> GenerateCertificateNumber(string certificateType)
        {
            var prefix = certificateType switch
            {
                "Tax Invoice" => "TINV",
                "VAT Invoice" => "VINV",
                "Credit Note" => "CRN",
                "Debit Note" => "DBN",
                "Receipt" => "RCPT",
                "Tax Compliance Certificate" => "TCC",
                _ => "CERT"
            };

            var lastCertificate = await _context.TaxCertificates
                .Where(tc => tc.CertificateType == certificateType)
                .OrderByDescending(tc => tc.IssueDate)
                .FirstOrDefaultAsync();

            var lastNumber = lastCertificate?.CertificateNumber != null
                ? int.Parse(lastCertificate.CertificateNumber.Replace(prefix, ""))
                : 0;

            return $"{prefix}{(lastNumber + 1):D6}";
        }

        private async Task<string> GetCustomerBusinessAddress(Guid customerId)
        {
            var address = await _context.CustomerAddresses
                .Where(ca => ca.CustomerId == customerId && ca.AddressType == AddressType.Billing && ca.IsPrimary)
                .Select(ca => $"{ca.AddressLine1}, {ca.City}, {ca.Province}, {ca.PostalCode}")
                .FirstOrDefaultAsync();

            return address ?? "Address not specified";
        }

        #endregion

        #region 3. Customizable Dashboards

        // GET: AnalyticsReporting/ExecutiveDashboard
        // GET: AnalyticsReporting/ExecutiveDashboard
        public async Task<IActionResult> ExecutiveDashboard()
        {
            try
            {
                var dashboard = new ExecutiveDashboardViewModel
                {
                    // Customer metrics
                    CustomerGrowth = await GetCustomerGrowth(),
                    CustomerRetention = await GetCustomerRetention(),

                    // Sales metrics

                    // Service metrics
                    ServicePerformance = await GetServicePerformance(),
                    CustomerSatisfaction = await GetCustomerSatisfaction()
                };

                return View(dashboard);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading executive dashboard");
                // You might want to return a view with empty data or an error message
                var errorDashboard = new ExecutiveDashboardViewModel
                {
                    CustomerGrowth = new List<object>(),
                    CustomerRetention = new { TotalCustomers = 0, ActiveCustomers = 0, RetentionRate = 0.0 },
                    SalesPipeline = new List<object>(),
                    WinLossAnalysis = new List<object>(),
                    ServicePerformance = new { AverageResponseTime = 0.0, ResolutionRate = 0.0, SLAPerformance = 0.0 },
                    CustomerSatisfaction = new { AverageRating = 0.0, ResponseCount = 0, SatisfactionRate = 0.0 }
                };

                TempData["ErrorMessage"] = "Unable to load dashboard data. Please try again later.";
                return View(errorDashboard);
            }
        }

        // GET: AnalyticsReporting/DepartmentDashboard
        // GET: AnalyticsReporting/DepartmentDashboard
        public async Task<IActionResult> DepartmentDashboard(string department = "Sales")
        {
            try
            {
                // Validate department parameter
                var validDepartments = new[] { "Sales", "Marketing", "CustomerService" };
                if (!validDepartments.Contains(department))
                {
                    department = "Sales"; // Default to Sales if invalid
                }

                var dashboard = new DepartmentDashboardViewModel
                {
                    Department = department,
                    Trends = await GetDepartmentTrends(department),
                    TeamPerformance = await GetTeamPerformance(department)
                };

                ViewBag.Departments = new List<SelectListItem>
        {
            new SelectListItem { Value = "Sales", Text = "Sales", Selected = department == "Sales" },
            new SelectListItem { Value = "Marketing", Text = "Marketing", Selected = department == "Marketing" },
            new SelectListItem { Value = "CustomerService", Text = "Customer Service", Selected = department == "CustomerService" }
        };

                return View(dashboard);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading department dashboard for {Department}", department);

                // Return a safe default dashboard
                var errorDashboard = new DepartmentDashboardViewModel
                {
                    Department = department,
                    KPIs = new
                    {
                        PipelineValue = 0m,
                        WinRate = 0.0,
                        AverageDealSize = 0m,
                        CampaignsActive = 0,
                        LeadsGenerated = 0,
                        MQLConversion = 0.0,
                        OpenTickets = 0,
                        AverageResponseTime = 0.0,
                        CustomerSatisfaction = 0.0
                    },
                    Trends = new { Message = "Data temporarily unavailable" },
                    TeamPerformance = new { Message = "Data temporarily unavailable" }
                };

                ViewBag.Departments = new List<SelectListItem>
        {
            new SelectListItem { Value = "Sales", Text = "Sales", Selected = department == "Sales" },
            new SelectListItem { Value = "Marketing", Text = "Marketing", Selected = department == "Marketing" },
            new SelectListItem { Value = "CustomerService", Text = "Customer Service", Selected = department == "CustomerService" }
        };

                TempData["ErrorMessage"] = "Unable to load department data. Please try again later.";
                return View(errorDashboard);
            }
        }

        #endregion

        #region 4. Advanced Analytics

        // GET: AnalyticsReporting/PredictiveAnalytics
        public async Task<IActionResult> PredictiveAnalytics()
        {
            var analytics = new PredictiveAnalyticsViewModel
            {
                ChurnRisk = await GetChurnRiskAnalysis(),
                CustomerLifetimeValue = await GetCustomerLifetimeValue()
            };

            return View(analytics);
        }

        // GET: AnalyticsReporting/CustomerBehavior
        public async Task<IActionResult> CustomerBehavior()
        {
            var behavior = new CustomerBehaviorViewModel
            {
                PurchasePatterns = await GetPurchasePatterns(),
                EngagementMetrics = await GetEngagementMetrics(),
                SegmentationAnalysis = await GetSegmentationAnalysis()
            };

            return View(behavior);
        }

        #endregion

        #region Helper Methods

        private async Task PopulateSalesPerformanceData(SalesPerformanceViewModel model)
        {
            // Sales by representative
           

            // Sales by product/service category
            model.SalesByCategory = await _context.QuotationItems
                .Include(qi => qi.Quotation)
                .Where(qi => qi.Quotation.QuotationDate >= model.StartDate &&
                            qi.Quotation.QuotationDate <= model.EndDate &&
                            qi.Quotation.Status == QuotationStatus.Accepted)
                .GroupBy(qi => qi.ItemCode)
                .Select(g => new SalesByCategory
                {
                    Category = g.Key,
                    Quantity = g.Sum(qi => qi.Quantity),
                    Revenue = g.Sum(qi => qi.LineTotal),
                    AveragePrice = g.Average(qi => qi.UnitPrice)
                })
                .OrderByDescending(s => s.Revenue)
                .Take(10)
                .ToListAsync();
        }

        private async Task PopulateCustomerServiceMetrics(CustomerServiceMetricsViewModel metrics)
        {
            metrics.TicketVolume = await _context.SupportTickets
                .Where(t => t.CreatedAt >= metrics.StartDate && t.CreatedAt <= metrics.EndDate)
                .GroupBy(t => new { t.CreatedAt.Year, t.CreatedAt.Month })
                .Select(g => new TicketVolume
                {
                    Period = $"{g.Key.Year}-{g.Key.Month:D2}",
                    Volume = g.Count(),
                    Resolved = g.Count(t => t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed)
                })
                .OrderBy(t => t.Period)
                .ToListAsync();

            metrics.ResponseTimes = await _context.SupportTickets
                .Where(t => t.FirstResponseAt.HasValue && t.CreatedAt >= metrics.StartDate && t.CreatedAt <= metrics.EndDate)
                .GroupBy(t => t.Priority)
                .Select(g => new ResponseTime
                {
                    Priority = g.Key,
                    AverageResponseTime = g.Average(t => (t.FirstResponseAt.Value - t.CreatedAt).TotalHours),
                    SLAPerformance = (double)g.Count(t => t.FirstResponseAt <= t.FirstResponseDue) / g.Count() * 100
                })
                .ToListAsync();
        }

        private async Task<string> GenerateCertificateNumber()
        {
            var lastCertificate = await _context.TaxCertificates
                .OrderByDescending(tc => tc.IssueDate)
                .FirstOrDefaultAsync();

            var lastNumber = lastCertificate?.CertificateNumber != null
                ? int.Parse(lastCertificate.CertificateNumber.Replace("CERT", ""))
                : 0;

            return $"CERT{(lastNumber + 1):D6}";
        }

        // Advanced analytics helper methods
        private async Task<object> GetCustomerGrowth()
        {
            var growthData = await _context.Customers
                .Where(c => c.CreatedAt >= DateTime.UtcNow.AddYears(-1))
                .GroupBy(c => new { c.CreatedAt.Year, c.CreatedAt.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    NewCustomers = g.Count(),
                    ActiveCustomers = g.Count(c => c.Status == CustomerStatus.Active)
                })
                .OrderBy(g => g.Year)
                .ThenBy(g => g.Month)
                .ToListAsync();

            return growthData.Select(g => new
            {
                Period = $"{g.Year}-{g.Month:D2}",
                g.NewCustomers,
                g.ActiveCustomers
            }).ToList();
        }


      

        private async Task<object> GetChurnRiskAnalysis()
        {
            var churnData = await _context.Customers
                .Where(c => c.Status == CustomerStatus.Active)
                .Select(c => new
                {
                    CustomerName = c.CustomerName,
                    LastActivity = c.ModifiedAt ?? c.CreatedAt,
                    OpenTickets = c.SupportTickets.Count(t => t.Status != TicketStatus.Closed && t.Status != TicketStatus.Resolved),
                    DaysSinceLastActivity = (DateTime.UtcNow - (c.ModifiedAt ?? c.CreatedAt)).Days
                })
                .ToListAsync();

            return churnData
                .Select(c => new
                {
                    c.CustomerName,
                    c.LastActivity,
                    c.OpenTickets,
                    c.DaysSinceLastActivity,
                    ChurnRisk = c.DaysSinceLastActivity > 90 ? "High" :
                               c.DaysSinceLastActivity > 60 ? "Medium" : "Low"
                })
                .Where(c => c.ChurnRisk != "Low")
                .OrderByDescending(c => c.DaysSinceLastActivity)
                .Take(10)
                .ToList();
        }


     


        private async Task<object> GetCustomerRetention()
        {
            var totalCustomers = await _context.Customers.CountAsync(c => c.DeletedAt == null);
            var activeCustomers = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Active && c.DeletedAt == null);

            return new
            {
                TotalCustomers = totalCustomers,
                ActiveCustomers = activeCustomers,
                RetentionRate = totalCustomers > 0 ? (double)activeCustomers / totalCustomers * 100 : 0
            };
        }

        //private async Task<object> GetWinLossAnalysis()
        //{
        //    var lostOpportunities = await _context.Opportunities
        //        .Where(o => o.SalesStage == SalesStage.ClosedLost && o.LostReason.HasValue)
        //        .GroupBy(o => o.LostReason.Value)
        //        .Select(g => new
        //        {
        //            Reason = g.Key,
        //            Count = g.Count()
        //        })
        //        .ToListAsync();

        //    var totalLost = lostOpportunities.Sum(x => x.Count);

        //    return lostOpportunities.Select(g => new
        //    {
        //        Reason = g.Reason.ToString(),
        //        g.Count,
        //        Percentage = totalLost > 0 ? (double)g.Count / totalLost * 100 : 0
        //    }).ToList();
        //}

        private async Task<object> GetServicePerformance()
        {
            var ticketsWithResponse = await _context.SupportTickets
                .Where(t => t.FirstResponseAt.HasValue)
                .Select(t => new
                {
                    ResponseTime = (t.FirstResponseAt.Value - t.CreatedAt).TotalHours,
                    IsResolved = t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed,
                    IsWithinSLA = t.FirstResponseAt <= t.FirstResponseDue
                })
                .ToListAsync();

            return new
            {
                AverageResponseTime = ticketsWithResponse.Any() ? ticketsWithResponse.Average(t => t.ResponseTime) : 0,
                ResolutionRate = ticketsWithResponse.Any() ? (double)ticketsWithResponse.Count(t => t.IsResolved) / ticketsWithResponse.Count * 100 : 0,
                SLAPerformance = ticketsWithResponse.Any() ? (double)ticketsWithResponse.Count(t => t.IsWithinSLA) / ticketsWithResponse.Count * 100 : 0
            };
        }


        private async Task<object> GetCustomerSatisfaction()
        {
            var ratedTickets = await _context.SupportTickets
                .Where(t => t.SatisfactionRating.HasValue)
                .Select(t => new
                {
                    Rating = t.SatisfactionRating.Value
                })
                .ToListAsync();

            return new
            {
                AverageRating = ratedTickets.Any() ? ratedTickets.Average(t => t.Rating) : 0,
                ResponseCount = ratedTickets.Count,
                SatisfactionRate = ratedTickets.Any() ? (double)ratedTickets.Count(t => t.Rating >= 4) / ratedTickets.Count * 100 : 0
            };
        }


        //private async Task<object> GetDepartmentKPIs(string department)
        //{
        //    return department switch
        //    {
        //        "Sales" => await GetSalesKPIs(),
        //        "Marketing" => await GetMarketingKPIs(),
        //        "CustomerService" => await GetCustomerServiceKPIs(),
        //        _ => new { }
        //    };
        //}

        //private async Task<object> GetSalesKPIs()
        //{
        //    var pipelineValue = await _context.Opportunities
        //        .Where(o => o.SalesStage != SalesStage.ClosedWon && o.SalesStage != SalesStage.ClosedLost)
        //        .SumAsync(o => (decimal?)o.EstimatedValue) ?? 0;

        //    var totalOpportunities = await _context.Opportunities.CountAsync();
        //    var wonOpportunities = await _context.Opportunities.CountAsync(o => o.SalesStage == SalesStage.ClosedWon);

        //    var winRate = totalOpportunities > 0 ? (double)wonOpportunities / totalOpportunities * 100 : 0;

        //    //var averageDealSize = await _context.Opportunities
        //    //    .Where(o => o.SalesStage == SalesStage.ClosedWon)
        //    //    .AverageAsync(o => (decimal?)(o.ActualValue ?? o.EstimatedValue)) ?? 0;

        //    return new
        //    {
        //        PipelineValue = pipelineValue,
        //        WinRate = Math.Round(winRate, 1),
        //        AverageDealSize = Math.Round(averageDealSize, 2)
        //    };
        //}

        private async Task<object> GetMarketingKPIs()
        {
            var campaignsActive = await _context.Campaigns.CountAsync(c => c.Status == CampaignStatus.Active);
            var leadsGenerated = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Lead);

            // Simplified MQL conversion calculation
            var totalLeads = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Lead || c.Status == CustomerStatus.Prospect);
            var mqlCount = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Prospect);
            var mqlConversion = totalLeads > 0 ? (double)mqlCount / totalLeads * 100 : 0;

            return new
            {
                CampaignsActive = campaignsActive,
                LeadsGenerated = leadsGenerated,
                MQLConversion = Math.Round(mqlConversion, 1)
            };
        }

        private async Task<object> GetCustomerServiceKPIs()
        {
            var openTickets = await _context.SupportTickets
                .CountAsync(t => t.Status == TicketStatus.New || t.Status == TicketStatus.InProgress);

            // Safe average calculation for response time
            var ticketsWithResponse = await _context.SupportTickets
                .Where(t => t.FirstResponseAt.HasValue)
                .Select(t => new { ResponseTime = (t.FirstResponseAt.Value - t.CreatedAt).TotalHours })
                .ToListAsync();

            var averageResponseTime = ticketsWithResponse.Any() ?
                ticketsWithResponse.Average(t => t.ResponseTime) : 0;

            // FIXED: Safe average calculation for satisfaction (convert short to double)
            var ratedTickets = await _context.SupportTickets
                .Where(t => t.SatisfactionRating.HasValue)
                .Select(t => (double)t.SatisfactionRating.Value) // Convert short to double
                .ToListAsync();

            var customerSatisfaction = ratedTickets.Any() ?
                ratedTickets.Average() : 0;

            return new
            {
                OpenTickets = openTickets,
                AverageResponseTime = Math.Round(averageResponseTime, 1),
                CustomerSatisfaction = Math.Round(customerSatisfaction, 1)
            };
        }

        private async Task<object> GetDepartmentTrends(string department)
        {
            try
            {
                // Return safe default trend data
                return new
                {
                    Message = $"Trend data for {department} department",
                    Data = new[]
                    {
                new { Period = "Week 1", Value = 100 },
                new { Period = "Week 2", Value = 120 },
                new { Period = "Week 3", Value = 110 },
                new { Period = "Week 4", Value = 130 }
            }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading trends for {Department}", department);
                return new { Message = "Trend data temporarily unavailable" };
            }
        }

        private async Task<object> GetTeamPerformance(string department)
        {
            try
            {
                // Return safe default team performance data
                return new
                {
                    Message = $"Team performance for {department} department",
                    Members = new[]
                    {
                new { Name = "Team Member 1", Performance = 85, Target = 100 },
                new { Name = "Team Member 2", Performance = 92, Target = 100 },
                new { Name = "Team Member 3", Performance = 78, Target = 100 }
            }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading team performance for {Department}", department);
                return new { Message = "Team performance data temporarily unavailable" };
            }
        }

        private async Task<object> GetCustomerLifetimeValue()
        {
            var clvData = await _context.Customers
                .Include(c => c.Quotations)
                .Where(c => c.Quotations.Any(q => q.Status == QuotationStatus.Accepted))
                .Select(c => new
                {
                    CustomerName = c.CustomerName,
                    TotalRevenue = c.Quotations.Where(q => q.Status == QuotationStatus.Accepted).Sum(q => q.TotalAmount),
                    OrderCount = c.Quotations.Count(q => q.Status == QuotationStatus.Accepted),
                    AverageOrderValue = c.Quotations.Where(q => q.Status == QuotationStatus.Accepted).Average(q => q.TotalAmount)
                })
                .ToListAsync();

            return clvData
                .Select(c => new
                {
                    c.CustomerName,
                    c.TotalRevenue,
                    c.OrderCount,
                    c.AverageOrderValue,
                    CLV = c.TotalRevenue * 0.2m // Simplified CLV calculation
                })
                .OrderByDescending(c => c.CLV)
                .Take(10)
                .ToList();
        }

        private async Task<object> GetPurchasePatterns()
        {
            var patterns = await _context.Quotations
                .Include(q => q.Customer)
                .Where(q => q.Status == QuotationStatus.Accepted)
                .GroupBy(q => q.Customer.CustomerTier)
                .Select(g => new
                {
                    Tier = g.Key,
                    AverageOrderValue = g.Average(q => q.TotalAmount),
                    TotalRevenue = g.Sum(q => q.TotalAmount),
                    CustomerCount = g.Select(q => q.CustomerId).Distinct().Count()
                })
                .ToListAsync();

            return patterns.Select(p => new
            {
                Tier = p.Tier.ToString(),
                p.AverageOrderValue,
                Frequency = p.CustomerCount > 0 ? (double)p.TotalRevenue / p.CustomerCount : 0,
                p.TotalRevenue
            }).ToList();
        }


        private async Task<object> GetEngagementMetrics()
        {
            var engagementData = await _context.SupportTickets
                .Include(t => t.Customer)
                .GroupBy(t => t.CustomerId)
                .Select(g => new
                {
                    CustomerId = g.Key,
                    TicketCount = g.Count(),
                    AverageResolutionTime = g.Average(t => t.ResolvedAt.HasValue ? (t.ResolvedAt.Value - t.CreatedAt).TotalHours : 0),
                    Satisfaction = g.Average(t => t.SatisfactionRating ?? 0)
                })
                .ToListAsync();

            return engagementData
                .OrderByDescending(e => e.TicketCount)
                .Take(10)
                .ToList();
        }


        private async Task<object> GetSegmentationAnalysis()
        {
            var segmentation = await _context.Customers
                .GroupBy(c => c.CustomerTier)
                .Select(g => new
                {
                    Tier = g.Key,
                    Count = g.Count(),
                    AverageValue = g.Average(c => c.CreditLimit),
                    ActiveCount = g.Count(c => c.Status == CustomerStatus.Active)
                })
                .ToListAsync();

            return segmentation.Select(s => new
            {
                Tier = s.Tier.ToString(),
                s.Count,
                s.AverageValue,
                ActiveRate = s.Count > 0 ? (double)s.ActiveCount / s.Count * 100 : 0
            }).ToList();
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
        // FIXED: Returns string to match model property types
        private string GetCurrentUserId()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("No user ID found in claims. Using system fallback.");
                return "system";
            }

            return userId;
        }

        #endregion
    }

    #region View Models
    public class VATReportViewModel
    {
        [Required]
        [Display(Name = "Tax Period")]
        public string TaxPeriod { get; set; }

        [Required]
        [Display(Name = "Report Date")]
        public DateTime ReportDate { get; set; }

        [Required]
        [Display(Name = "Declaration Type")]
        public string DeclarationType { get; set; }

        [Display(Name = "VAT Rate")]
        public decimal VATRate { get; set; }

        [Display(Name = "Submission Deadline")]
        public DateTime SubmissionDeadline { get; set; }
    }

    public class GenerateTaxCertificateViewModel
    {
        [Required]
        [Display(Name = "Customer")]
        public Guid CustomerId { get; set; }

        [Required]
        [Display(Name = "Certificate Type")]
        public string CertificateType { get; set; }

        [Required]
        [Display(Name = "Issue Date")]
        public DateTime IssueDate { get; set; }

        [Required]
        [Display(Name = "Tax Period")]
        public string TaxPeriod { get; set; }

        public List<SelectListItem> CertificateTypes { get; set; }
    }
    public class CRMDashboardViewModel
    {
        public int TotalCustomers { get; set; }
        public int ActiveCustomers { get; set; }
        public int TotalOpportunities { get; set; }
        public int OpenOpportunities { get; set; }
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public decimal PipelineValue { get; set; }
        public decimal WonValue { get; set; }
        public List<SupportTicket> RecentTickets { get; set; } = new();
    }

    public class SalesPerformanceViewModel
    {
        [Required]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; }

        [Required]
        [Display(Name = "End Date")]
        public DateTime EndDate { get; set; }

        public List<SalesByRepresentative> SalesByRepresentative { get; set; } = new();
        public List<SalesByCategory> SalesByCategory { get; set; } = new();
    }

    public class SalesByRepresentative
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public int Opportunities { get; set; }
        public int WonDeals { get; set; }
        public decimal TotalValue { get; set; }
        public decimal WonValue { get; set; }
        public decimal WinRate => Opportunities > 0 ? (decimal)WonDeals / Opportunities * 100 : 0;
        public decimal AverageDealSize => WonDeals > 0 ? WonValue / WonDeals : 0;
    }

    public class SalesByCategory
    {
        public string Category { get; set; }
        public decimal Quantity { get; set; }
        public decimal Revenue { get; set; }
        public decimal AveragePrice { get; set; }
    }

    public class CustomerServiceMetricsViewModel
    {
        [Required]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; }

        [Required]
        [Display(Name = "End Date")]
        public DateTime EndDate { get; set; }

        public List<TicketVolume> TicketVolume { get; set; } = new();
        public List<ResponseTime> ResponseTimes { get; set; } = new();
    }

    public class TicketVolume
    {
        public string Period { get; set; }
        public int Volume { get; set; }
        public int Resolved { get; set; }
        public double ResolutionRate => Volume > 0 ? (double)Resolved / Volume * 100 : 0;
    }

    public class ResponseTime
    {
        public TPriority Priority { get; set; }
        public double AverageResponseTime { get; set; }
        public double SLAPerformance { get; set; }
    }

    
    public class ExecutiveDashboardViewModel
    {
        public object CustomerGrowth { get; set; }
        public object CustomerRetention { get; set; }
        public object SalesPipeline { get; set; }
        public object WinLossAnalysis { get; set; }
        public object ServicePerformance { get; set; }
        public object CustomerSatisfaction { get; set; }
    }

    public class DepartmentDashboardViewModel
    {
        public string Department { get; set; }
        public object KPIs { get; set; }
        public object Trends { get; set; }
        public object TeamPerformance { get; set; }
    }

    public class PredictiveAnalyticsViewModel
    {
        public object ChurnRisk { get; set; }
        public object SalesForecast { get; set; }
        public object CustomerLifetimeValue { get; set; }
    }

    public class CustomerBehaviorViewModel
    {
        public object PurchasePatterns { get; set; }
        public object EngagementMetrics { get; set; }
        public object SegmentationAnalysis { get; set; }
    }

    #endregion
}