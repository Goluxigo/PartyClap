using System.Collections.Generic;
using System.Linq;
using PartyClap.Models;

namespace PartyClap.Services
{
    public class VendorProfileStatus
    {
        public int CompletionPercent { get; set; }
        public List<string> MissingItems { get; set; } = new List<string>();
        public bool IsComplete => MissingItems.Count == 0;
    }

    public static class VendorProfileCompleteness
    {
        public static VendorProfileStatus Evaluate(Vendor vendor, int serviceCount = 0, int portfolioCount = 0)
        {
            var missing = new List<string>();
            if (vendor == null)
            {
                return new VendorProfileStatus { CompletionPercent = 0, MissingItems = new List<string> { "Profile" } };
            }

            if (string.IsNullOrWhiteSpace(vendor.Name))
            {
                missing.Add("Business name");
            }
            else if (VendorRegistrationRules.ValidateName(vendor.Name) != null)
            {
                missing.Add("Valid business name");
            }

            if (string.IsNullOrWhiteSpace(vendor.Email) || EmailRules.IsBlockedTestEmail(vendor.Email))
            {
                missing.Add("Business email");
            }

            if (string.IsNullOrWhiteSpace(vendor.Phone))
            {
                missing.Add("Phone number");
            }

            if (string.IsNullOrWhiteSpace(vendor.Address) || VendorRegistrationRules.ValidateAddress(vendor.Address) != null)
            {
                missing.Add("Business address");
            }

            if (VendorRegistrationRules.ValidatePinCode(vendor.PinCode, out _) != null)
            {
                missing.Add("Primary pin code");
            }

            var pinValid = VendorRegistrationRules.ValidatePinCode(vendor.PinCode, out _) == null;
            var hasServiceAreas = (vendor.ServiceLocations?.Any(p => !string.IsNullOrWhiteSpace(p)) ?? false) || pinValid;
            if (!hasServiceAreas)
            {
                missing.Add("Service areas");
            }

            var hasPayout = !string.IsNullOrWhiteSpace(vendor.UpiId)
                || (!string.IsNullOrWhiteSpace(vendor.AccountHolderName)
                    && !string.IsNullOrWhiteSpace(vendor.AccountNumber)
                    && !string.IsNullOrWhiteSpace(vendor.IfscCode));
            if (!hasPayout)
            {
                missing.Add("Bank or UPI details");
            }

            if (serviceCount == 0)
            {
                missing.Add("At least one service");
            }

            const int totalChecks = 8;
            var done = totalChecks - missing.Count;
            var percent = (int)System.Math.Round(100.0 * done / totalChecks);

            return new VendorProfileStatus
            {
                CompletionPercent = System.Math.Clamp(percent, 0, 100),
                MissingItems = missing
            };
        }
    }
}
