using System;
using PartyClap.Models;

namespace PartyClap.Services
{
    public static class BookingLocationChange
    {
        public static bool CanRequestLocationChange(Booking booking)
        {
            if (booking == null) return false;
            if (booking.EventDate.Date < DateTime.Today) return false;
            if (string.Equals(booking.LocationChangeStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return booking.Status.Equals("Requested", StringComparison.OrdinalIgnoreCase)
                || booking.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase)
                || booking.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsSameLocation(Booking booking, string location, string pinCode)
        {
            var currentLocation = (booking.PartyLocation ?? "").Trim();
            var currentPin = (booking.PartyPinCode ?? "").Trim();
            var newLocation = (location ?? "").Trim();
            var newPin = (pinCode ?? "").Trim();
            return string.Equals(currentLocation, newLocation, StringComparison.OrdinalIgnoreCase)
                && string.Equals(currentPin, newPin, StringComparison.OrdinalIgnoreCase);
        }
    }
}
