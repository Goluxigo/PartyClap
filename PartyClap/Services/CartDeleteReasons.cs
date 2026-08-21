using System;
using System.Collections.Generic;
using System.Linq;

namespace PartyClap.Services
{
    public static class CartDeleteReasons
    {
        public const string RequirementsChanged = "requirements_changed";
        public const string NoLongerRequired = "no_longer_required";
        public const string BetterPrice = "better_price";
        public const string ChangedPlan = "changed_plan";
        public const string BookedMistake = "booked_mistake";
        public const string Others = "others";

        private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
        {
            [RequirementsChanged] = "My event requirements have changed",
            [NoLongerRequired] = "No longer required",
            [BetterPrice] = "Found a better price",
            [ChangedPlan] = "Changed event plan",
            [BookedMistake] = "Booked by mistake",
            [Others] = "Others"
        };

        public static IReadOnlyList<(string Code, string Label)> All => Labels
            .Select(kv => (kv.Key, kv.Value))
            .ToList();

        public static bool TryResolve(string reasonCode, string otherText, out string resolvedReason, out string error)
        {
            resolvedReason = null;
            error = null;

            if (string.IsNullOrWhiteSpace(reasonCode))
            {
                error = "Please select a reason for removal.";
                return false;
            }

            var code = reasonCode.Trim();
            if (!Labels.TryGetValue(code, out var label))
            {
                error = "Invalid removal reason.";
                return false;
            }

            if (code.Equals(Others, StringComparison.OrdinalIgnoreCase))
            {
                var detail = otherText?.Trim();
                if (string.IsNullOrWhiteSpace(detail))
                {
                    error = "Please describe your reason under Others.";
                    return false;
                }

                if (detail.Length > 500)
                {
                    error = "Reason is too long (max 500 characters).";
                    return false;
                }

                resolvedReason = detail;
                return true;
            }

            resolvedReason = label;
            return true;
        }
    }
}
