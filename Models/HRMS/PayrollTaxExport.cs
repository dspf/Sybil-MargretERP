using System;
using System.ComponentModel.DataAnnotations;

namespace Sybil_MargretERP.Models.HRMS
{
    public class PayrollTaxExport
    {
        public Guid Id { get; set; }

        [Required]
        [StringLength(50)]
        public string ExportType { get; set; } // EMP201, EMP501, VAT

        [Required]
        [StringLength(10)]
        public string TaxPeriod { get; set; }

        public DateTime GeneratedAt { get; set; }

        public string Data { get; set; } // JSON data of the export

        [StringLength(20)]
        public string Status { get; set; } = "Generated";

        public Guid CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
    }
}