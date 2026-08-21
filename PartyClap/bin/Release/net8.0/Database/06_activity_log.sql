-- PartyClap activity audit log
USE partyclapdb;

CREATE TABLE IF NOT EXISTS ActivityLogs (
    Id VARCHAR(36) NOT NULL PRIMARY KEY,
    OccurredAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ActorUserId VARCHAR(36) NULL,
    ActorRole VARCHAR(20) NULL,
    ActorName VARCHAR(255) NULL,
    ActionType VARCHAR(50) NOT NULL,
    EntityType VARCHAR(50) NULL,
    EntityId VARCHAR(36) NULL,
    Summary VARCHAR(500) NOT NULL,
    IpAddress VARCHAR(45) NULL,
    RequestPath VARCHAR(500) NULL,
    IsSecurityEvent TINYINT(1) NOT NULL DEFAULT 0,
    Success TINYINT(1) NOT NULL DEFAULT 1,
    INDEX idx_activity_occurred (OccurredAt DESC),
    INDEX idx_activity_actor (ActorUserId, ActorRole),
    INDEX idx_activity_type (ActionType),
    INDEX idx_activity_security (IsSecurityEvent, OccurredAt)
);

DROP PROCEDURE IF EXISTS sp_InsertActivityLog;
DELIMITER $$
CREATE PROCEDURE sp_InsertActivityLog(
    IN p_Id VARCHAR(36), IN p_ActorUserId VARCHAR(36), IN p_ActorRole VARCHAR(20),
    IN p_ActorName VARCHAR(255), IN p_ActionType VARCHAR(50), IN p_EntityType VARCHAR(50),
    IN p_EntityId VARCHAR(36), IN p_Summary VARCHAR(500), IN p_IpAddress VARCHAR(45),
    IN p_RequestPath VARCHAR(500), IN p_IsSecurityEvent TINYINT, IN p_Success TINYINT)
BEGIN
    INSERT INTO ActivityLogs (Id, ActorUserId, ActorRole, ActorName, ActionType, EntityType, EntityId,
        Summary, IpAddress, RequestPath, IsSecurityEvent, Success)
    VALUES (p_Id, p_ActorUserId, p_ActorRole, p_ActorName, p_ActionType, p_EntityType, p_EntityId,
        p_Summary, p_IpAddress, p_RequestPath, p_IsSecurityEvent, p_Success);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetRecentActivityLogs;
DELIMITER $$
CREATE PROCEDURE sp_GetRecentActivityLogs(IN p_Limit INT, IN p_RoleFilter VARCHAR(20))
BEGIN
    SELECT Id, OccurredAt, ActorUserId, ActorRole, ActorName, ActionType, EntityType, EntityId,
           Summary, IpAddress, RequestPath, IsSecurityEvent, Success
    FROM ActivityLogs
    WHERE (p_RoleFilter IS NULL OR TRIM(p_RoleFilter) = '' OR ActorRole = p_RoleFilter)
    ORDER BY OccurredAt DESC
    LIMIT p_Limit;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetSecurityActivityLogs;
DELIMITER $$
CREATE PROCEDURE sp_GetSecurityActivityLogs(IN p_Limit INT)
BEGIN
    SELECT Id, OccurredAt, ActorUserId, ActorRole, ActorName, ActionType, EntityType, EntityId,
           Summary, IpAddress, RequestPath, IsSecurityEvent, Success
    FROM ActivityLogs
    WHERE IsSecurityEvent = 1
    ORDER BY OccurredAt DESC
    LIMIT p_Limit;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_SearchActivityLogs;
DELIMITER $$
CREATE PROCEDURE sp_SearchActivityLogs(
    IN p_FromDate DATETIME, IN p_ToDate DATETIME,
    IN p_RoleFilter VARCHAR(20), IN p_ActionType VARCHAR(50),
    IN p_IsSecurity INT, IN p_Success INT,
    IN p_Search VARCHAR(200), IN p_Offset INT, IN p_Limit INT)
BEGIN
    SELECT Id, OccurredAt, ActorUserId, ActorRole, ActorName, ActionType, EntityType, EntityId,
           Summary, IpAddress, RequestPath, IsSecurityEvent, Success,
           COUNT(*) OVER() AS TotalCount
    FROM ActivityLogs
    WHERE (p_FromDate IS NULL OR OccurredAt >= p_FromDate)
      AND (p_ToDate IS NULL OR OccurredAt <= p_ToDate)
      AND (p_RoleFilter IS NULL OR TRIM(p_RoleFilter) = '' OR ActorRole = p_RoleFilter)
      AND (p_ActionType IS NULL OR TRIM(p_ActionType) = '' OR ActionType = p_ActionType)
      AND (p_IsSecurity < 0 OR IsSecurityEvent = p_IsSecurity)
      AND (p_Success < 0 OR Success = p_Success)
      AND (p_Search IS NULL OR TRIM(p_Search) = '' OR
           Summary LIKE CONCAT('%', p_Search, '%') OR
           ActorName LIKE CONCAT('%', p_Search, '%') OR
           IpAddress LIKE CONCAT('%', p_Search, '%') OR
           ActorUserId LIKE CONCAT('%', p_Search, '%') OR
           EntityId LIKE CONCAT('%', p_Search, '%') OR
           RequestPath LIKE CONCAT('%', p_Search, '%') OR
           ActionType LIKE CONCAT('%', p_Search, '%'))
    ORDER BY OccurredAt DESC
    LIMIT p_Offset, p_Limit;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetActivityLogById;
DELIMITER $$
CREATE PROCEDURE sp_GetActivityLogById(IN p_Id VARCHAR(36))
BEGIN
    SELECT Id, OccurredAt, ActorUserId, ActorRole, ActorName, ActionType, EntityType, EntityId,
           Summary, IpAddress, RequestPath, IsSecurityEvent, Success
    FROM ActivityLogs
    WHERE Id = p_Id
    LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetAdminDashboardStats;
DELIMITER $$
CREATE PROCEDURE sp_GetAdminDashboardStats()
BEGIN
    SELECT
        (SELECT COUNT(*) FROM Customers) AS TotalCustomers,
        (SELECT COUNT(*) FROM Vendors) AS TotalVendors,
        (SELECT COUNT(*) FROM Vendors WHERE IsRegistered = 0 OR IsRegistered IS NULL) AS PendingVendors,
        (SELECT COUNT(*) FROM ServiceRequests WHERE Status IN ('Pending', 'Under Review', 'Approved')) AS PendingServiceRequests,
        (SELECT COUNT(*) FROM ActivityLogs WHERE ActorRole = 'Customer' AND DATE(OccurredAt) = CURDATE()) AS TodayCustomerActivities,
        (SELECT COUNT(*) FROM ActivityLogs WHERE ActorRole = 'Vendor' AND DATE(OccurredAt) = CURDATE()) AS TodayVendorActivities,
        (SELECT COUNT(*) FROM ActivityLogs WHERE IsSecurityEvent = 1 AND DATE(OccurredAt) = CURDATE()) AS TodaySecurityEvents,
        (SELECT COALESCE(SUM(CustomerTotalCost), 0) FROM Bookings WHERE Status IN ('Confirmed', 'Completed') AND AdvancePaid > 0) AS TotalRevenue,
        (SELECT COUNT(*) FROM Bookings WHERE Status NOT IN ('Cancelled', 'Rejected')) AS TotalBookings;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_RemoveFromCartScoped;
DELIMITER $$
CREATE PROCEDURE sp_RemoveFromCartScoped(
    IN p_CartItemId INT, IN p_CustomerId VARCHAR(36), IN p_CookieId VARCHAR(64))
BEGIN
    DELETE FROM CartItems
    WHERE Id = p_CartItemId
      AND (
          (p_CustomerId IS NOT NULL AND TRIM(p_CustomerId) <> '' AND CustomerId = p_CustomerId)
          OR (p_CookieId IS NOT NULL AND TRIM(p_CookieId) <> '' AND CookieId = p_CookieId AND CustomerId IS NULL)
      );
    SELECT ROW_COUNT() AS AffectedRows;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_MarkNotificationReadScoped;
DELIMITER $$
CREATE PROCEDURE sp_MarkNotificationReadScoped(IN p_Id VARCHAR(36), IN p_UserId VARCHAR(36), IN p_UserType VARCHAR(20))
BEGIN
    UPDATE Notifications SET IsRead = 1
    WHERE Id = p_Id AND UserId = p_UserId AND UserType = p_UserType;
    SELECT ROW_COUNT() AS AffectedRows;
END$$
DELIMITER ;
