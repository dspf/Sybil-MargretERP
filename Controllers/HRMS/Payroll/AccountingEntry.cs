
namespace Sybil_MargretERP.Controllers.HRMS.Payroll
{
    public class AccountingEntry
    {
        public Guid Id { get; set; }
        public string ReferenceEntity { get; set; }
        public Guid ReferenceId { get; set; }
        public DateTime EntryDate { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public Guid CreatedBy { get; set; }
        public Guid ModifiedBy { get; set; }
    }
}