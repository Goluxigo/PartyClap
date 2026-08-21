using System;

namespace PartyClap.Models
{
    public class Booking
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string CustomerId { get; set; }
        public string VendorId { get; set; }
        public string ServiceId { get; set; }
        public DateTime BookingDate { get; set; } = DateTime.Now;
        public DateTime EventDate { get; set; }
        public DateTime? EventEndDate { get; set; }
        public string EventStartTime { get; set; }
        public string EventEndTime { get; set; }
        public string PartyLocation { get; set; }
        public string PartyPinCode { get; set; }
        public decimal? PartyLatitude { get; set; }
        public decimal? PartyLongitude { get; set; }
        
        public decimal VendorCost { get; set; }
        public decimal CustomerTotalCost { get; set; } // VendorCost + 10%
        public decimal AdvancePaid { get; set; } // 20% of VendorCost
        public decimal BalanceAmount { get; set; } // CustomerTotalCost - AdvancePaid
        
        public string Status { get; set; } = "Pending"; // Pending, Confirmed, Completed
        public bool BalancePaidOnApp { get; set; } = false;

        public string CancelledBy { get; set; }
        public DateTime? CancelledAt { get; set; }
        public decimal TotalPaidAtCancel { get; set; }
        public decimal PolicyRefundPercent { get; set; }
        public decimal RefundAmount { get; set; }
        public decimal? AdminRefundAmount { get; set; }
        public string RefundStatus { get; set; }
        public DateTime? RefundProcessedAt { get; set; }
        public string RefundProcessedBy { get; set; }
        public string CancelReason { get; set; }

        public string PendingPartyLocation { get; set; }
        public string PendingPartyPinCode { get; set; }
        public decimal? PendingPartyLatitude { get; set; }
        public decimal? PendingPartyLongitude { get; set; }
        public string LocationChangeStatus { get; set; }
        public DateTime? LocationChangeRequestedAt { get; set; }
        public DateTime? LocationChangeResolvedAt { get; set; }
    }
}
