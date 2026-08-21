using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PartyClap.Models;
using PartyClap.Services;
using Microsoft.AspNetCore.Http;

namespace PartyClap.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IDataService _dataService;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IAppSettingsService _appSettings;
        private readonly IActivityLogService _activityLog;

        public AdminController(IDataService dataService, IPasswordHasher passwordHasher, IAppSettingsService appSettings, IActivityLogService activityLog)
        {
            _dataService = dataService;
            _passwordHasher = passwordHasher;
            _appSettings = appSettings;
            _activityLog = activityLog;
        }

        /// <summary>
        /// Defense-in-depth: block customers/vendors even if cookie/session state is inconsistent.
        /// </summary>
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var allowsAnonymous = context.ActionDescriptor.EndpointMetadata
                .Any(metadata => metadata is IAllowAnonymous);
            if (allowsAnonymous)
            {
                base.OnActionExecuting(context);
                return;
            }

            if (!User.IsInRole("Admin"))
            {
                if (User.IsInRole("Customer"))
                {
                    _activityLog.LogSecurity(context.HttpContext, "Customer attempted to access admin area", success: false);
                    TempData["ErrorMessage"] = "You do not have permission to access the admin area.";
                    context.Result = RedirectToAction("Dashboard", "Customer");
                    return;
                }
                if (User.IsInRole("Vendor"))
                {
                    _activityLog.LogSecurity(context.HttpContext, "Vendor attempted to access admin area", success: false);
                    TempData["ErrorMessage"] = "You do not have permission to access the admin area.";
                    context.Result = RedirectToAction("Dashboard", "Vendor");
                    return;
                }
                context.Result = RedirectToAction("Login", "Account");
                return;
            }

            base.OnActionExecuting(context);
        }

        public IActionResult Settings()
        {
            ViewBag.PlatformFeePercent = _appSettings.GetPlatformFeePercent();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Settings(decimal platformFeePercent)
        {
            if (platformFeePercent < 0 || platformFeePercent > 100)
            {
                TempData["ErrorMessage"] = "Platform fee must be between 0 and 100.";
            }
            else
            {
                _appSettings.SetPlatformFeePercent(platformFeePercent);
                TempData["SuccessMessage"] = $"Platform fee updated to {platformFeePercent}%.";
            }
            return RedirectToAction("Settings");
        }

        public IActionResult Dashboard(string vendorId = null)
        {
            var vendors = _dataService.GetAllVendors();
            var scheduleFrom = DateTime.Today;
            var scheduleTo = DateTime.Today.AddDays(60);
            var calendarSummaries = _dataService.GetVendorCalendarSummaries(scheduleFrom, scheduleTo);
            var stats = _activityLog.GetDashboardStats();

            ViewBag.TotalVendors = stats.TotalVendors > 0 ? stats.TotalVendors : (vendors?.Count ?? 0);
            ViewBag.TotalCustomers = stats.TotalCustomers;
            ViewBag.TotalBookings = stats.TotalBookings > 0 ? stats.TotalBookings : calendarSummaries.Sum(s => s.BookedDays);
            ViewBag.TotalRevenue = stats.TotalRevenue;
            ViewBag.PendingVendors = stats.PendingVendors;
            ViewBag.PendingServiceRequests = stats.PendingServiceRequests;
            ViewBag.TodayCustomerActivities = stats.TodayCustomerActivities;
            ViewBag.TodayVendorActivities = stats.TodayVendorActivities;
            ViewBag.TodaySecurityEvents = stats.TodaySecurityEvents;
            ViewBag.RecentActivities = _activityLog.GetRecent(40);
            ViewBag.SecurityEvents = _activityLog.GetSecurityEvents(15);
            ViewBag.PendingVendorList = vendors?.Where(v => !v.IsRegistered).ToList() ?? new List<Vendor>();
            ViewBag.PlatformFeePercent = _appSettings.GetPlatformFeePercent();
            ViewBag.VendorCalendarSummaries = calendarSummaries;
            ViewBag.ScheduleFrom = scheduleFrom;
            ViewBag.ScheduleTo = scheduleTo;

            var selectedVendorId = vendorId;
            if (string.IsNullOrWhiteSpace(selectedVendorId) && calendarSummaries.Any())
            {
                selectedVendorId = calendarSummaries.First().VendorId;
            }

            ViewBag.SelectedVendorId = selectedVendorId;
            if (!string.IsNullOrWhiteSpace(selectedVendorId))
            {
                var vendor = _dataService.GetVendor(selectedVendorId);
                var schedule = _dataService.GetVendorSchedule(selectedVendorId, scheduleFrom, scheduleTo);
                var blocks = _dataService.GetVendorCalendarBlocks(selectedVendorId, scheduleFrom, scheduleTo);
                ViewBag.SelectedVendor = vendor;
                ViewBag.SelectedVendorSchedule = schedule;
                ViewBag.SelectedVendorBlocks = blocks;
            }

            var allowedPinCodes = _dataService.GetAllowedPinCodes();
            ViewBag.AllowedPinCount = allowedPinCodes != null ? allowedPinCodes.Count : 0;

            var states = _dataService.GetAllStates();
            ViewBag.TotalStateCount = states?.Count ?? 0;
            ViewBag.EnabledStateCount = states?.Count(s => s.IsEnabled) ?? 0;

            return View();
        }

        [HttpGet]
        public IActionResult GetActivityFeedJson(string role = null, int limit = 30)
        {
            var activities = _activityLog.GetRecent(Math.Min(limit, 100), role);
            return Json(new
            {
                success = true,
                activities = activities.Select(a => ToAuditJson(a))
            });
        }

        [HttpGet]
        public IActionResult AuditLogs(DateTime? from, DateTime? to, string role, string actionType,
            bool? isSecurity, bool? success, string search, int page = 1, int pageSize = 25)
        {
            var criteria = BuildAuditCriteria(from, to, role, actionType, isSecurity, success, search, page, pageSize);
            var result = _activityLog.Search(criteria);
            ViewBag.Criteria = criteria;
            ViewBag.ActionTypes = GetAuditActionTypes();
            return View(result);
        }

        [HttpGet]
        public IActionResult GetAuditLogsJson(DateTime? from, DateTime? to, string role, string actionType,
            bool? isSecurity, bool? success, string search, int page = 1, int pageSize = 25)
        {
            var criteria = BuildAuditCriteria(from, to, role, actionType, isSecurity, success, search, page, pageSize);
            var result = _activityLog.Search(criteria);
            return Json(new
            {
                success = true,
                totalCount = result.TotalCount,
                page = result.Page,
                pageSize = result.PageSize,
                totalPages = result.TotalPages,
                items = result.Items.Select(ToAuditJson)
            });
        }

        [HttpGet]
        public IActionResult GetAuditLogJson(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return Json(new { success = false, message = "Log id is required." });
            }

            var entry = _activityLog.GetById(id);
            if (entry == null)
            {
                return Json(new { success = false, message = "Audit entry not found." });
            }

            return Json(new { success = true, entry = ToAuditJson(entry) });
        }

        [HttpGet]
        public IActionResult ExportAuditLogsCsv(DateTime? from, DateTime? to, string role, string actionType,
            bool? isSecurity, bool? success, string search)
        {
            var criteria = BuildAuditCriteria(from, to, role, actionType, isSecurity, success, search, 1, 5000);
            var result = _activityLog.Search(criteria);
            _activityLog.Log(HttpContext, ActivityActionTypes.AdminSettings,
                $"Admin exported audit log CSV ({result.Items.Count} rows, filters applied)",
                entityType: "AuditLog");

            var csv = new StringBuilder();
            csv.AppendLine("Id,OccurredAt,ActorUserId,ActorRole,ActorName,ActionType,EntityType,EntityId,Summary,IpAddress,RequestPath,IsSecurityEvent,Success");
            foreach (var row in result.Items)
            {
                csv.Append(CsvField(row.Id)).Append(',')
                    .Append(CsvField(row.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))).Append(',')
                    .Append(CsvField(row.ActorUserId)).Append(',')
                    .Append(CsvField(row.ActorRole)).Append(',')
                    .Append(CsvField(row.ActorName)).Append(',')
                    .Append(CsvField(row.ActionType)).Append(',')
                    .Append(CsvField(row.EntityType)).Append(',')
                    .Append(CsvField(row.EntityId)).Append(',')
                    .Append(CsvField(row.Summary)).Append(',')
                    .Append(CsvField(row.IpAddress)).Append(',')
                    .Append(CsvField(row.RequestPath)).Append(',')
                    .Append(row.IsSecurityEvent ? "Yes" : "No").Append(',')
                    .Append(row.Success ? "Yes" : "No")
                    .AppendLine();
            }

            var fileName = $"partyclap-audit-{DateTime.Now:yyyyMMdd-HHmmss}.csv";
            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", fileName);
        }

        [HttpGet]
        public IActionResult GetVendorScheduleJson(string vendorId)
        {
            if (string.IsNullOrWhiteSpace(vendorId))
            {
                return Json(new { success = false, message = "Vendor is required." });
            }

            var vendor = _dataService.GetVendor(vendorId);
            if (vendor == null)
            {
                return Json(new { success = false, message = "Vendor not found." });
            }

            var from = DateTime.Today;
            var to = DateTime.Today.AddDays(60);
            var schedule = _dataService.GetVendorSchedule(vendorId, from, to);
            var blocks = _dataService.GetVendorCalendarBlocks(vendorId, from, to);

            return Json(new
            {
                success = true,
                vendor = new
                {
                    id = vendor.Id,
                    name = vendor.Name,
                    phone = vendor.Phone,
                    pinCode = vendor.PinCode,
                    address = vendor.Address,
                    isRegistered = vendor.IsRegistered
                },
                schedule = VendorScheduleHelper.ToCalendarPayload(schedule),
                blocks = blocks.Select(b => new
                {
                    id = b.Id,
                    date = b.BlockDate.ToString("yyyy-MM-dd"),
                    startTime = b.StartTime,
                    endTime = b.EndTime,
                    isAvailable = b.IsAvailable,
                    label = b.Label
                }),
                stats = new
                {
                    booked = schedule.Count(e => e.Date >= DateTime.Today && e.IsBooked),
                    underProcess = schedule.Count(e => e.Date >= DateTime.Today && e.IsUnderProcess),
                    available = schedule.Count(e => !e.IsBooked && !e.IsUnderProcess && e.Date >= DateTime.Today),
                    manual = blocks.Count(b => !b.IsAvailable)
                }
            });
        }

        public IActionResult ManagePinCodes()
        {
            var codes = _dataService.GetAllowedPinCodes();
            return View(codes);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddPinCode(string pinCode, string cityName)
        {
            if (!string.IsNullOrEmpty(pinCode))
            {
                _dataService.AddAllowedPinCode(pinCode, cityName);
                TempData["SuccessMessage"] = $"PIN code {pinCode} added successfully.";
            }
            return RedirectToAction("ManagePinCodes");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeletePinCode(string pinCode)
        {
            if (!string.IsNullOrEmpty(pinCode))
            {
                _dataService.DeleteAllowedPinCode(pinCode);
                TempData["SuccessMessage"] = $"PIN code {pinCode} removed.";
            }
            return RedirectToAction("ManagePinCodes");
        }

        // ----- State (serviceable-area) management -----

        public IActionResult ManageStates()
        {
            var states = _dataService.GetAllStates();
            return View(states);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleState(int id, bool enabled)
        {
            _dataService.SetStateEnabled(id, enabled);
            TempData["SuccessMessage"] = enabled
                ? "State enabled. Services are now available there."
                : "State disabled. Services are now blocked there.";
            return RedirectToAction("ManageStates");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetAllStates(bool enabled)
        {
            _dataService.SetAllStatesEnabled(enabled);
            TempData["SuccessMessage"] = enabled ? "All states enabled." : "All states disabled.";
            return RedirectToAction("ManageStates");
        }

        // Bulk import of India city/PIN-code data (e.g. the India Post pincode CSV).
        // Recognises columns by header name (any order); falls back to
        // PinCode, AreaName, City, State column order when no header is detected.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(104_857_600)] // 100 MB
        public IActionResult ImportLocations(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["ErrorMessage"] = "Please choose a non-empty CSV file to import.";
                return RedirectToAction("ManageStates");
            }

            try
            {
                var rows = ParseLocationCsv(file);
                int imported = _dataService.ImportLocations(rows);
                TempData["SuccessMessage"] = $"Imported {imported:N0} location rows. New states (if any) were added and enabled.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Import failed: " + ex.Message;
            }
            return RedirectToAction("ManageStates");
        }

        private static List<Location> ParseLocationCsv(IFormFile file)
        {
            var rows = new List<Location>();
            using (var reader = new System.IO.StreamReader(file.OpenReadStream()))
            {
                string headerLine = reader.ReadLine();
                if (headerLine == null) return rows;

                var header = SplitCsvLine(headerLine);
                int pinIdx = FindColumn(header, "pincode", "pin code", "pin");
                int areaIdx = FindColumn(header, "officename", "office name", "areaname", "area name", "area");
                int cityIdx = FindColumn(header, "district", "city", "taluk");
                int stateIdx = FindColumn(header, "statename", "state name", "state");

                bool hasHeader = pinIdx >= 0 || stateIdx >= 0;
                if (!hasHeader)
                {
                    // Treat the first line as data using the default column order.
                    pinIdx = 0; areaIdx = 1; cityIdx = 2; stateIdx = 3;
                    AddRow(rows, header, pinIdx, areaIdx, cityIdx, stateIdx);
                }

                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var cols = SplitCsvLine(line);
                    AddRow(rows, cols, pinIdx, areaIdx, cityIdx, stateIdx);
                }
            }
            return rows;
        }

        private static void AddRow(List<Location> rows, List<string> cols, int pinIdx, int areaIdx, int cityIdx, int stateIdx)
        {
            string pin = Get(cols, pinIdx);
            if (string.IsNullOrWhiteSpace(pin)) return;
            rows.Add(new Location
            {
                PinCode = pin.Trim(),
                AreaName = Get(cols, areaIdx),
                City = Get(cols, cityIdx),
                State = Get(cols, stateIdx)
            });
        }

        private static string Get(List<string> cols, int idx)
            => idx >= 0 && idx < cols.Count ? cols[idx].Trim() : "";

        private static int FindColumn(List<string> header, params string[] names)
        {
            for (int i = 0; i < header.Count; i++)
            {
                var h = header[i].Trim().Trim('"').ToLowerInvariant();
                foreach (var name in names)
                {
                    if (h == name) return i;
                }
            }
            return -1;
        }

        private static List<string> SplitCsvLine(string line)
        {
            var result = new List<string>();
            var sb = new System.Text.StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(sb.ToString());
                    sb.Clear();
                }
                else
                {
                    sb.Append(c);
                }
            }
            result.Add(sb.ToString());
            return result;
        }

        // Admin self-registration is only open for the very first admin (bootstrap).
        // Once an admin exists, only an authenticated admin may create more.
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (_dataService.GetAdminCount() > 0 && !User.IsInRole("Admin"))
            {
                return RedirectToAction("Login", "Account");
            }
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult Register(Admin admin)
        {
            if (_dataService.GetAdminCount() > 0 && !User.IsInRole("Admin"))
            {
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                admin.Id = Guid.NewGuid().ToString();
                admin.PasswordHash = _passwordHasher.Hash(admin.PasswordHash);
                _dataService.RegisterAdmin(admin);
                return RedirectToAction("Login", "Account");
            }
            return View(admin);
        }

        private static ActivityLogSearchCriteria BuildAuditCriteria(DateTime? from, DateTime? to, string role,
            string actionType, bool? isSecurity, bool? success, string search, int page, int pageSize)
        {
            var criteria = new ActivityLogSearchCriteria
            {
                From = from ?? DateTime.Today.AddDays(-30),
                To = to.HasValue ? to.Value.Date.AddDays(1).AddSeconds(-1) : DateTime.Today.AddDays(1).AddSeconds(-1),
                Role = role,
                ActionType = actionType,
                IsSecurity = isSecurity,
                Success = success,
                Search = search,
                Page = page < 1 ? 1 : page,
                PageSize = pageSize < 1 ? 25 : Math.Min(pageSize, 200)
            };
            return criteria;
        }

        private static IReadOnlyList<string> GetAuditActionTypes()
        {
            return new[]
            {
                ActivityActionTypes.Login,
                ActivityActionTypes.Logout,
                ActivityActionTypes.Register,
                ActivityActionTypes.ProfileUpdate,
                ActivityActionTypes.CartAdd,
                ActivityActionTypes.CartRemove,
                ActivityActionTypes.ServiceRequest,
                ActivityActionTypes.Payment,
                ActivityActionTypes.BookingUpdate,
                ActivityActionTypes.Wallet,
                ActivityActionTypes.Message,
                ActivityActionTypes.Review,
                ActivityActionTypes.ServiceManage,
                ActivityActionTypes.Calendar,
                ActivityActionTypes.Payout,
                ActivityActionTypes.AdminSettings,
                ActivityActionTypes.AdminLocation,
                ActivityActionTypes.SecurityDenied,
                ActivityActionTypes.SecurityFailedLogin,
                ActivityActionTypes.Other
            };
        }

        private static object ToAuditJson(ActivityLogEntry a) => new
        {
            a.Id,
            occurredAt = a.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss"),
            a.ActorUserId,
            a.ActorRole,
            a.ActorName,
            a.ActionType,
            a.EntityType,
            a.EntityId,
            a.Summary,
            a.IpAddress,
            a.RequestPath,
            a.IsSecurityEvent,
            a.Success
        };

        private static string CsvField(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }

        public IActionResult BookingRefunds(string status = "Pending")
        {
            var filter = string.IsNullOrWhiteSpace(status) ? "Pending" : status.Trim();
            ViewBag.StatusFilter = filter;
            return View(_dataService.GetBookingRefundsForAdmin(filter));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ProcessBookingRefund(string bookingId, decimal refundAmount, string action)
        {
            var adminId = HttpContext.GetUserId();
            if (string.IsNullOrWhiteSpace(adminId))
            {
                return RedirectToAction("Login", "Account");
            }

            var booking = _dataService.GetBooking(bookingId);
            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking not found.";
                return RedirectToAction("BookingRefunds");
            }

            if (!string.Equals(booking.RefundStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "This refund request has already been processed.";
                return RedirectToAction("BookingRefunds");
            }

            if (string.Equals(action, "reject", StringComparison.OrdinalIgnoreCase))
            {
                if (!_dataService.ProcessBookingRefund(bookingId, adminId, 0m, "Rejected"))
                {
                    TempData["ErrorMessage"] = "Unable to reject this refund request.";
                    return RedirectToAction("BookingRefunds");
                }

                _activityLog.Log(HttpContext, ActivityActionTypes.Wallet,
                    $"Admin rejected refund for booking #{bookingId.Substring(0, 8)}",
                    entityType: "Booking", entityId: bookingId);
                TempData["SuccessMessage"] = "Refund request rejected.";
                return RedirectToAction("BookingRefunds");
            }

            if (refundAmount < 0)
            {
                TempData["ErrorMessage"] = "Refund amount cannot be negative.";
                return RedirectToAction("BookingRefunds", new { status = "Pending" });
            }

            var maxRefund = booking.TotalPaidAtCancel > 0 ? booking.TotalPaidAtCancel : BookingRefundPolicy.GetTotalPaid(booking);
            if (refundAmount > maxRefund)
            {
                TempData["ErrorMessage"] = $"Refund amount cannot exceed total paid (₹{maxRefund:N2}).";
                return RedirectToAction("BookingRefunds", new { status = "Pending" });
            }

            if (!_dataService.ProcessBookingRefund(bookingId, adminId, refundAmount, "Processed"))
            {
                TempData["ErrorMessage"] = "Unable to process this refund request.";
                return RedirectToAction("BookingRefunds");
            }

            if (refundAmount > 0)
            {
                _dataService.AddMoneyToWallet(booking.CustomerId, refundAmount,
                    $"Refund for cancelled booking #{bookingId.Substring(0, 8)} (admin approved)");
            }

            _activityLog.Log(HttpContext, ActivityActionTypes.Wallet,
                $"Admin processed refund ₹{refundAmount:N2} for booking #{bookingId.Substring(0, 8)}",
                entityType: "Booking", entityId: bookingId);
            TempData["SuccessMessage"] = refundAmount > 0
                ? $"Refund of ₹{refundAmount:N2} credited to customer wallet."
                : "Refund marked as processed with ₹0 credited.";
            return RedirectToAction("BookingRefunds", new { status = "Processed" });
        }
    }
}
