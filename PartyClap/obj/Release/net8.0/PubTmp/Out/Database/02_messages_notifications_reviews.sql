-- PartyClap stored procedures: Messages, Notifications, Reviews
USE partyclapdb;

DROP PROCEDURE IF EXISTS sp_SendMessage;
DELIMITER $$
CREATE PROCEDURE sp_SendMessage(
    IN p_Id VARCHAR(36), IN p_SenderId VARCHAR(36), IN p_ReceiverId VARCHAR(36),
    IN p_SenderRole VARCHAR(20), IN p_Content TEXT, IN p_Timestamp DATETIME, IN p_IsRead TINYINT)
BEGIN
    INSERT INTO Messages (Id, SenderId, ReceiverId, SenderRole, Content, Timestamp, IsRead)
    VALUES (p_Id, p_SenderId, p_ReceiverId, p_SenderRole, p_Content, p_Timestamp, p_IsRead);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetChatHistory;
DELIMITER $$
CREATE PROCEDURE sp_GetChatHistory(IN p_User1Id VARCHAR(36), IN p_User2Id VARCHAR(36))
BEGIN
    SELECT Id, SenderId, ReceiverId, SenderRole, Content, Timestamp, IsRead
    FROM Messages
    WHERE (SenderId = p_User1Id AND ReceiverId = p_User2Id)
       OR (SenderId = p_User2Id AND ReceiverId = p_User1Id)
    ORDER BY Timestamp ASC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetConversations;
DELIMITER $$
CREATE PROCEDURE sp_GetConversations(IN p_UserId VARCHAR(36))
BEGIN
    SELECT Id, SenderId, ReceiverId, SenderRole, Content, Timestamp, IsRead
    FROM Messages
    WHERE SenderId = p_UserId OR ReceiverId = p_UserId
    ORDER BY Timestamp DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_MarkConversationRead;
DELIMITER $$
CREATE PROCEDURE sp_MarkConversationRead(IN p_UserId VARCHAR(36), IN p_OtherUserId VARCHAR(36))
BEGIN
    UPDATE Messages SET IsRead = 1
    WHERE ReceiverId = p_UserId AND SenderId = p_OtherUserId AND IsRead = 0;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_CreateNotification;
DELIMITER $$
CREATE PROCEDURE sp_CreateNotification(
    IN p_Id VARCHAR(36), IN p_UserId VARCHAR(36), IN p_UserType VARCHAR(20),
    IN p_Title VARCHAR(200), IN p_Message TEXT, IN p_Type VARCHAR(50),
    IN p_RelatedId VARCHAR(36), IN p_Icon VARCHAR(20), IN p_ActionUrl VARCHAR(500),
    IN p_CreatedAt DATETIME, IN p_IsRead TINYINT)
BEGIN
    INSERT INTO Notifications (Id, UserId, UserType, Title, Message, Type, RelatedId, Icon, ActionUrl, CreatedAt, IsRead)
    VALUES (p_Id, p_UserId, p_UserType, p_Title, p_Message, p_Type, p_RelatedId, p_Icon, p_ActionUrl, p_CreatedAt, p_IsRead);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetUserNotifications;
DELIMITER $$
CREATE PROCEDURE sp_GetUserNotifications(IN p_UserId VARCHAR(36), IN p_UserType VARCHAR(20))
BEGIN
    SELECT Id, UserId, UserType, Title, Message, Type, RelatedId, Icon, ActionUrl, CreatedAt, IsRead
    FROM Notifications
    WHERE UserId = p_UserId AND UserType = p_UserType
    ORDER BY CreatedAt DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetNotificationUnreadCount;
DELIMITER $$
CREATE PROCEDURE sp_GetNotificationUnreadCount(IN p_UserId VARCHAR(36), IN p_UserType VARCHAR(20))
BEGIN
    SELECT COUNT(1) FROM Notifications
    WHERE UserId = p_UserId AND UserType = p_UserType AND IsRead = 0;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_MarkNotificationRead;
DELIMITER $$
CREATE PROCEDURE sp_MarkNotificationRead(IN p_Id VARCHAR(36))
BEGIN
    UPDATE Notifications SET IsRead = 1 WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_MarkAllNotificationsRead;
DELIMITER $$
CREATE PROCEDURE sp_MarkAllNotificationsRead(IN p_UserId VARCHAR(36), IN p_UserType VARCHAR(20))
BEGIN
    UPDATE Notifications SET IsRead = 1
    WHERE UserId = p_UserId AND UserType = p_UserType AND IsRead = 0;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetNotificationById;
DELIMITER $$
CREATE PROCEDURE sp_GetNotificationById(IN p_Id VARCHAR(36))
BEGIN
    SELECT Id, UserId, UserType, Title, Message, Type, RelatedId, Icon, ActionUrl, CreatedAt, IsRead
    FROM Notifications WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddReview;
DELIMITER $$
CREATE PROCEDURE sp_AddReview(
    IN p_Id VARCHAR(36), IN p_BookingId VARCHAR(36), IN p_CustomerId VARCHAR(36),
    IN p_VendorId VARCHAR(36), IN p_ServiceId VARCHAR(36), IN p_Rating INT,
    IN p_Comment TEXT, IN p_CreatedAt DATETIME)
BEGIN
    INSERT INTO Reviews (Id, BookingId, CustomerId, VendorId, ServiceId, Rating, Comment, CreatedAt)
    VALUES (p_Id, p_BookingId, p_CustomerId, p_VendorId, p_ServiceId, p_Rating, p_Comment, p_CreatedAt);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_HasReviewForBooking;
DELIMITER $$
CREATE PROCEDURE sp_HasReviewForBooking(IN p_BookingId VARCHAR(36))
BEGIN
    SELECT COUNT(1) FROM Reviews WHERE BookingId = p_BookingId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetReviewedBookingIds;
DELIMITER $$
CREATE PROCEDURE sp_GetReviewedBookingIds(IN p_CustomerId VARCHAR(36))
BEGIN
    SELECT BookingId FROM Reviews WHERE CustomerId = p_CustomerId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetServiceReviewSummaries;
DELIMITER $$
CREATE PROCEDURE sp_GetServiceReviewSummaries(IN p_ServiceIds TEXT)
BEGIN
    SELECT ServiceId, AVG(Rating) AS AverageRating, COUNT(*) AS ReviewCount
    FROM Reviews
    WHERE FIND_IN_SET(ServiceId, p_ServiceIds) > 0
    GROUP BY ServiceId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetReviewSummaryByVendor;
DELIMITER $$
CREATE PROCEDURE sp_GetReviewSummaryByVendor(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT AVG(Rating) AS AverageRating, COUNT(*) AS ReviewCount
    FROM Reviews WHERE VendorId = p_VendorId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetReviewSummaryByService;
DELIMITER $$
CREATE PROCEDURE sp_GetReviewSummaryByService(IN p_ServiceId VARCHAR(36))
BEGIN
    SELECT AVG(Rating) AS AverageRating, COUNT(*) AS ReviewCount
    FROM Reviews WHERE ServiceId = p_ServiceId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetReviewsByService;
DELIMITER $$
CREATE PROCEDURE sp_GetReviewsByService(IN p_ServiceId VARCHAR(36))
BEGIN
    SELECT r.Id, r.BookingId, r.CustomerId, r.VendorId, r.ServiceId, r.Rating, r.Comment, r.CreatedAt,
           c.Name AS CustomerName, s.ServiceType AS ServiceName
    FROM Reviews r
    LEFT JOIN Customers c ON c.Id = r.CustomerId
    LEFT JOIN Services s ON s.Id = r.ServiceId
    WHERE r.ServiceId = p_ServiceId
    ORDER BY r.CreatedAt DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetReviewsByVendor;
DELIMITER $$
CREATE PROCEDURE sp_GetReviewsByVendor(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT r.Id, r.BookingId, r.CustomerId, r.VendorId, r.ServiceId, r.Rating, r.Comment, r.CreatedAt,
           c.Name AS CustomerName, s.ServiceType AS ServiceName
    FROM Reviews r
    LEFT JOIN Customers c ON c.Id = r.CustomerId
    LEFT JOIN Services s ON s.Id = r.ServiceId
    WHERE r.VendorId = p_VendorId
    ORDER BY r.CreatedAt DESC;
END$$
DELIMITER ;
