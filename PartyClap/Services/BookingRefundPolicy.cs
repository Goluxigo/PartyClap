using System;
using PartyClap.Models;

namespace PartyClap.Services
{
    public class BookingRefundQuote
    {
        public decimal TotalPaid { get; set; }
        public decimal RefundPercent { get; set; }
        public decimal RefundAmount { get; set; }
        public string PolicyTier { get; set; }
        public string PolicySummary { get; set; }
    }

    public static class BookingRefundPolicy
    {
        public const decimal BeforeEventDayRefundPercent = 50m;

        public static decimal GetTotalPaid(Booking booking)
        {
            if (booking == null) return 0m;
            var paid = booking.AdvancePaid;
            if (booking.BalancePaidOnApp)
            {
                paid += booking.BalanceAmount;
            }
            return paid;
        }

        public static BookingRefundQuote Calculate(Booking booking, DateTime? cancelledAt = null)
        {
            var cancelDate = (cancelledAt ?? DateTime.Now).Date;
            var eventDate = booking.EventDate.Date;
            var totalPaid = GetTotalPaid(booking);

            if (totalPaid <= 0)
            {
                return new BookingRefundQuote
                {
                    TotalPaid = 0,
                    RefundPercent = 0,
                    RefundAmount = 0,
                    PolicyTier = "NoPayment",
                    PolicySummary = "No payment was made for this booking."
                };
            }

            var daysUntilEvent = (eventDate - cancelDate).Days;
            if (daysUntilEvent <= 0)
            {
                return new BookingRefundQuote
                {
                    TotalPaid = totalPaid,
                    RefundPercent = 0,
                    RefundAmount = 0,
                    PolicyTier = "OnEventDay",
                    PolicySummary = "Cancellations on the event day are not eligible for a refund."
                };
            }

            var refundAmount = Math.Round(totalPaid * BeforeEventDayRefundPercent / 100m, 2, MidpointRounding.AwayFromZero);
            return new BookingRefundQuote
            {
                TotalPaid = totalPaid,
                RefundPercent = BeforeEventDayRefundPercent,
                RefundAmount = refundAmount,
                PolicyTier = "BeforeEventDay",
                PolicySummary = "Cancel at least 1 day before the event to receive a 50% refund. The remaining 50% covers vendor commitment costs."
            };
        }

        public static bool CanCustomerCancel(Booking booking)
        {
            if (booking == null) return false;
            if (booking.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)
                || booking.Status.Equals("Rejected", StringComparison.OrdinalIgnoreCase)
                || booking.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return booking.EventDate.Date >= DateTime.Today;
        }

        public static string GetPolicyText()
        {
            return "Refund policy: cancel at least 1 day before your event for a 50% refund of amounts paid. "
                + "Cancellations on the event day are not refundable. "
                + "Refunds are reviewed and credited by admin to your wallet.";
        }
    }
}
