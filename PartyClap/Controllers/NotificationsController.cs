using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartyClap.Services;
using System.Linq;

namespace PartyClap.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;
        private readonly IActivityLogService _activityLog;

        public NotificationsController(INotificationService notificationService, IActivityLogService activityLog)
        {
            _notificationService = notificationService;
            _activityLog = activityLog;
        }

        [HttpGet("unread")]
        public IActionResult GetUnreadNotifications()
        {
            var userId = HttpContext.GetUserId();
            var userType = HttpContext.GetUserRole();

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userType))
            {
                return Unauthorized();
            }

            var notifications = _notificationService.GetUserNotifications(userId, userType)
                .Where(n => !n.IsRead)
                .OrderByDescending(n => n.CreatedAt)
                .Take(5)
                .Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Message,
                    n.Icon,
                    n.ActionUrl,
                    n.CreatedAt,
                    TimeAgo = GetTimeAgo(n.CreatedAt)
                })
                .ToList();

            var count = _notificationService.GetUnreadCount(userId, userType);

            return Ok(new { notifications, count });
        }

        [HttpPost("{id}/read")]
        public IActionResult MarkAsRead(string id)
        {
            var userId = HttpContext.GetUserId();
            var userType = HttpContext.GetUserRole();

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userType))
            {
                return Unauthorized();
            }

            if (!_notificationService.MarkAsRead(id, userId, userType))
            {
                _activityLog.LogSecurity(HttpContext, $"Blocked notification read for id {id}", success: false);
                return NotFound();
            }

            return Ok();
        }

        [HttpPost("mark-all-read")]
        public IActionResult MarkAllAsRead()
        {
            var userId = HttpContext.GetUserId();
            var userType = HttpContext.GetUserRole();

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userType))
            {
                return Unauthorized();
            }

            _notificationService.MarkAllAsRead(userId, userType);
            return Ok();
        }

        private string GetTimeAgo(DateTime dateTime)
        {
            var timeSpan = DateTime.Now - dateTime;

            if (timeSpan.TotalMinutes < 1)
                return "Just now";
            if (timeSpan.TotalMinutes < 60)
                return $"{(int)timeSpan.TotalMinutes}m ago";
            if (timeSpan.TotalHours < 24)
                return $"{(int)timeSpan.TotalHours}h ago";
            if (timeSpan.TotalDays < 7)
                return $"{(int)timeSpan.TotalDays}d ago";
            
            return dateTime.ToString("MMM dd");
        }
    }
}
