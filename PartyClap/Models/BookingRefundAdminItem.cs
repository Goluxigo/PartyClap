using System;

namespace PartyClap.Models
{
    public class BookingRefundAdminItem
    {
        public string BookingId { get; set; }
        public string CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string VendorId { get; set; }
        public string VendorName { get; set; }
        public string ServiceType { get; set; }
        public DateTime EventDate { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string CancelledBy { get; set; }
        public string CancelReason { get; set; }
        public decimal TotalPaidAtCancel { get; set; }
        public decimal PolicyRefundPercent { get; set; }
        public decimal RefundAmount { get; set; }
        public decimal? AdminRefundAmount { get; set; }
        public string RefundStatus { get; set; }
        public DateTime? RefundProcessedAt { get; set; }
        public string RefundProcessedBy { get; set; }
        public string BookingStatus { get; set; }
    }
}
