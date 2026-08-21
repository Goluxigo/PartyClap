-- PartyClap stored procedures: Vendor, Services, Bookings, Calendar
USE partyclapdb;

CREATE TABLE IF NOT EXISTS PortfolioItems (
    Id VARCHAR(36) NOT NULL PRIMARY KEY,
    VendorId VARCHAR(36) NOT NULL,
    MediaType VARCHAR(20) NOT NULL,
    MediaUrl VARCHAR(500) NOT NULL,
    Description TEXT NULL,
    CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_portfolio_vendor (VendorId)
);

DROP PROCEDURE IF EXISTS sp_RegisterVendor;
DELIMITER $$
CREATE PROCEDURE sp_RegisterVendor(
    IN p_Id VARCHAR(36), IN p_Name VARCHAR(255), IN p_Email VARCHAR(255), IN p_Phone VARCHAR(20),
    IN p_Address VARCHAR(500), IN p_PinCode VARCHAR(10), IN p_IsRegistered TINYINT,
    IN p_TrustScore INT, IN p_WalletBalance DECIMAL(12,2),
    IN p_AccountHolderName VARCHAR(100), IN p_AccountNumber VARCHAR(50), IN p_IfscCode VARCHAR(20), IN p_UpiId VARCHAR(100))
BEGIN
    INSERT INTO Vendors (Id, Name, Email, Phone, Address, PinCode, IsRegistered, TrustScore, WalletBalance,
        AccountHolderName, AccountNumber, IfscCode, UpiId)
    VALUES (p_Id, p_Name, p_Email, p_Phone, p_Address, p_PinCode, p_IsRegistered, p_TrustScore, p_WalletBalance,
        p_AccountHolderName, p_AccountNumber, p_IfscCode, p_UpiId);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddVendorServiceLocation;
DELIMITER $$
CREATE PROCEDURE sp_AddVendorServiceLocation(IN p_VendorId VARCHAR(36), IN p_PinCode VARCHAR(10))
BEGIN
    INSERT IGNORE INTO VendorServiceLocations (VendorId, PinCode) VALUES (p_VendorId, p_PinCode);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorServiceLocations;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorServiceLocations(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT PinCode FROM VendorServiceLocations WHERE VendorId = p_VendorId ORDER BY PinCode;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_ClearVendorServiceLocations;
DELIMITER $$
CREATE PROCEDURE sp_ClearVendorServiceLocations(IN p_VendorId VARCHAR(36))
BEGIN
    DELETE FROM VendorServiceLocations WHERE VendorId = p_VendorId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendor;
DELIMITER $$
CREATE PROCEDURE sp_GetVendor(IN p_Id VARCHAR(36))
BEGIN
    SELECT * FROM Vendors WHERE Id = p_Id LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorByEmail;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorByEmail(IN p_Email VARCHAR(255))
BEGIN
    SELECT * FROM Vendors WHERE Email = p_Email LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddPortfolioItem;
DELIMITER $$
CREATE PROCEDURE sp_AddPortfolioItem(
    IN p_Id VARCHAR(36), IN p_VendorId VARCHAR(36), IN p_MediaType VARCHAR(20),
    IN p_MediaUrl VARCHAR(500), IN p_Description TEXT)
BEGIN
    INSERT INTO PortfolioItems (Id, VendorId, MediaType, MediaUrl, Description)
    VALUES (p_Id, p_VendorId, p_MediaType, p_MediaUrl, p_Description);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorPortfolio;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorPortfolio(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT Id, VendorId, MediaType, MediaUrl, Description FROM PortfolioItems WHERE VendorId = p_VendorId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorBookings;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorBookings(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT Id, CustomerId, VendorId, ServiceId, BookingDate, EventDate, VendorCost, CustomerTotalCost,
           AdvancePaid, BalanceAmount, Status, BalancePaidOnApp
    FROM Bookings WHERE VendorId = p_VendorId ORDER BY BookingDate DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddBooking;
DELIMITER $$
CREATE PROCEDURE sp_AddBooking(
    IN p_Id VARCHAR(36), IN p_CustomerId VARCHAR(36), IN p_VendorId VARCHAR(36), IN p_ServiceId VARCHAR(36),
    IN p_BookingDate DATETIME, IN p_EventDate DATETIME, IN p_VendorCost DECIMAL(12,2),
    IN p_CustomerTotalCost DECIMAL(12,2), IN p_AdvancePaid DECIMAL(12,2), IN p_BalanceAmount DECIMAL(12,2),
    IN p_Status VARCHAR(50), IN p_BalancePaidOnApp TINYINT)
BEGIN
    INSERT INTO Bookings (Id, CustomerId, VendorId, ServiceId, BookingDate, EventDate, VendorCost, CustomerTotalCost,
        AdvancePaid, BalanceAmount, Status, BalancePaidOnApp)
    VALUES (p_Id, p_CustomerId, p_VendorId, p_ServiceId, p_BookingDate, p_EventDate, p_VendorCost, p_CustomerTotalCost,
        p_AdvancePaid, p_BalanceAmount, p_Status, p_BalancePaidOnApp);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateBookingStatus;
DELIMITER $$
CREATE PROCEDURE sp_UpdateBookingStatus(
    IN p_Id VARCHAR(36), IN p_Status VARCHAR(50), IN p_BalancePaidOnApp TINYINT,
    IN p_VendorCost DECIMAL(12,2), IN p_CustomerTotalCost DECIMAL(12,2))
BEGIN
    UPDATE Bookings
    SET Status = p_Status, BalancePaidOnApp = p_BalancePaidOnApp,
        VendorCost = COALESCE(p_VendorCost, VendorCost),
        CustomerTotalCost = COALESCE(p_CustomerTotalCost, CustomerTotalCost)
    WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetAllVendors;
DELIMITER $$
CREATE PROCEDURE sp_GetAllVendors()
BEGIN
    SELECT v.Id, v.Name, v.Email, v.Phone, v.Address, v.PinCode, v.IsRegistered, v.TrustScore, v.WalletBalance, v.ProfilePicture,
           (SELECT COUNT(*) FROM Services s WHERE s.VendorId = v.Id AND s.Cost > 0) AS ServiceCount
    FROM Vendors v ORDER BY v.Name;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorActiveServiceCount;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorActiveServiceCount(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT COUNT(*) FROM Services WHERE VendorId = p_VendorId AND Cost > 0;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateVendorContactDraft;
DELIMITER $$
CREATE PROCEDURE sp_UpdateVendorContactDraft(IN p_Id VARCHAR(36), IN p_Name VARCHAR(255), IN p_Email VARCHAR(255))
BEGIN
    UPDATE Vendors SET Name = p_Name, Email = p_Email WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_InsertVendorContactDraft;
DELIMITER $$
CREATE PROCEDURE sp_InsertVendorContactDraft(
    IN p_Id VARCHAR(36), IN p_Name VARCHAR(255), IN p_Email VARCHAR(255), IN p_Phone VARCHAR(20),
    IN p_IsRegistered TINYINT, IN p_TrustScore INT, IN p_WalletBalance DECIMAL(12,2))
BEGIN
    INSERT INTO Vendors (Id, Name, Email, Phone, Address, PinCode, IsRegistered, TrustScore, WalletBalance)
    VALUES (p_Id, p_Name, p_Email, p_Phone, NULL, NULL, p_IsRegistered, p_TrustScore, p_WalletBalance);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorByPhone;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorByPhone(IN p_Phone VARCHAR(20))
BEGIN
    SELECT Id, Name, Email, Phone, IsRegistered, TrustScore, WalletBalance, ProfilePicture, Address, PinCode,
           AccountHolderName, AccountNumber, IfscCode, UpiId
    FROM Vendors WHERE Phone = p_Phone LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddService;
DELIMITER $$
CREATE PROCEDURE sp_AddService(
    IN p_Id VARCHAR(36), IN p_VendorId VARCHAR(36), IN p_ServiceType VARCHAR(100), IN p_Description TEXT,
    IN p_Cost DECIMAL(12,2), IN p_Unit VARCHAR(50), IN p_MediaUrl VARCHAR(500), IN p_Attributes TEXT, IN p_WeekendCost DECIMAL(12,2))
BEGIN
    INSERT INTO Services (Id, VendorId, ServiceType, Description, Cost, Unit, MediaUrl, Attributes, WeekendCost)
    VALUES (p_Id, p_VendorId, p_ServiceType, p_Description, p_Cost, p_Unit, p_MediaUrl, p_Attributes, p_WeekendCost);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorServices;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorServices(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT Id, VendorId, ServiceType, Description, Cost, Unit, MediaUrl, Attributes, WeekendCost
    FROM Services WHERE VendorId = p_VendorId ORDER BY ServiceType, Cost, Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorServicesUncleaned;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorServicesUncleaned(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT Id, VendorId, ServiceType, Description, Cost, Unit, MediaUrl, Attributes, WeekendCost
    FROM Services WHERE VendorId = p_VendorId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_PurgeDuplicateServices;
DELIMITER $$
CREATE PROCEDURE sp_PurgeDuplicateServices(IN p_VendorId VARCHAR(36), IN p_KeepIds TEXT)
BEGIN
    DELETE FROM Services
    WHERE VendorId = p_VendorId AND FIND_IN_SET(Id, p_KeepIds) = 0;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetService;
DELIMITER $$
CREATE PROCEDURE sp_GetService(IN p_Id VARCHAR(36))
BEGIN
    SELECT Id, VendorId, ServiceType, Description, Cost, Unit, MediaUrl, Attributes, WeekendCost
    FROM Services WHERE Id = p_Id LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateService;
DELIMITER $$
CREATE PROCEDURE sp_UpdateService(
    IN p_Id VARCHAR(36), IN p_ServiceType VARCHAR(100), IN p_Description TEXT, IN p_Cost DECIMAL(12,2),
    IN p_Unit VARCHAR(50), IN p_MediaUrl VARCHAR(500), IN p_Attributes TEXT, IN p_WeekendCost DECIMAL(12,2))
BEGIN
    UPDATE Services
    SET ServiceType = p_ServiceType, Description = p_Description, Cost = p_Cost, Unit = p_Unit,
        MediaUrl = p_MediaUrl, Attributes = p_Attributes, WeekendCost = p_WeekendCost
    WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_DeleteService;
DELIMITER $$
CREATE PROCEDURE sp_DeleteService(IN p_Id VARCHAR(36))
BEGIN
    DELETE FROM Services WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorCalendarBlocks;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorCalendarBlocks(IN p_VendorId VARCHAR(36), IN p_FromDate DATE, IN p_ToDate DATE)
BEGIN
    SELECT Id, VendorId, BlockDate, StartTime, EndTime, IsAvailable, IsHourly, Label, CreatedDate
    FROM VendorCalendarBlocks
    WHERE VendorId = p_VendorId AND BlockDate BETWEEN p_FromDate AND p_ToDate
    ORDER BY BlockDate, StartTime;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddVendorCalendarBlock;
DELIMITER $$
CREATE PROCEDURE sp_AddVendorCalendarBlock(
    IN p_VendorId VARCHAR(36), IN p_BlockDate DATE, IN p_StartTime VARCHAR(10), IN p_EndTime VARCHAR(10),
    IN p_IsAvailable TINYINT, IN p_IsHourly TINYINT, IN p_Label VARCHAR(120), IN p_CreatedDate DATETIME)
BEGIN
    INSERT INTO VendorCalendarBlocks (VendorId, BlockDate, StartTime, EndTime, IsAvailable, IsHourly, Label, CreatedDate)
    VALUES (p_VendorId, p_BlockDate, p_StartTime, p_EndTime, p_IsAvailable, p_IsHourly, p_Label, p_CreatedDate);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateVendorCalendarBlock;
DELIMITER $$
CREATE PROCEDURE sp_UpdateVendorCalendarBlock(
    IN p_Id INT, IN p_VendorId VARCHAR(36), IN p_BlockDate DATE, IN p_StartTime VARCHAR(10), IN p_EndTime VARCHAR(10),
    IN p_IsAvailable TINYINT, IN p_IsHourly TINYINT, IN p_Label VARCHAR(120))
BEGIN
    UPDATE VendorCalendarBlocks
    SET BlockDate = p_BlockDate, StartTime = p_StartTime, EndTime = p_EndTime,
        IsAvailable = p_IsAvailable, IsHourly = p_IsHourly, Label = p_Label
    WHERE Id = p_Id AND VendorId = p_VendorId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorCalendarBlock;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorCalendarBlock(IN p_Id INT, IN p_VendorId VARCHAR(36))
BEGIN
    SELECT Id, VendorId, BlockDate, StartTime, EndTime, IsAvailable, IsHourly, Label, CreatedDate
    FROM VendorCalendarBlocks WHERE Id = p_Id AND VendorId = p_VendorId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_DeleteVendorCalendarBlock;
DELIMITER $$
CREATE PROCEDURE sp_DeleteVendorCalendarBlock(IN p_Id INT, IN p_VendorId VARCHAR(36))
BEGIN
    DELETE FROM VendorCalendarBlocks WHERE Id = p_Id AND VendorId = p_VendorId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorSchedule;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorSchedule(IN p_VendorId VARCHAR(36), IN p_FromDate DATE, IN p_ToDate DATE)
BEGIN
    SELECT DATE(b.EventDate) AS EventDay,
           DATE(COALESCE(b.EventEndDate, b.EventDate)) AS EventEndDay,
           DATE_FORMAT(b.EventDate, '%Y-%m-%d') AS RangeStart,
           DATE_FORMAT(COALESCE(b.EventEndDate, b.EventDate), '%Y-%m-%d') AS RangeEnd,
           b.Status, 'Booking' AS Source,
           COALESCE(c.Name, 'Customer') AS CustomerName,
           COALESCE(c.Phone, '') AS CustomerPhone,
           COALESCE(c.Email, '') AS CustomerEmail,
           COALESCE(s.ServiceType, '') AS ServiceType,
           '' AS EventType,
           b.EventStartTime AS StartTime, b.EventEndTime AS EndTime,
           b.PartyLocation, b.PartyPinCode,
           b.CustomerTotalCost AS TotalCost,
           b.Id AS RelatedId,
           0 AS GuestCount,
           CASE WHEN b.EventEndDate IS NOT NULL AND DATE(b.EventEndDate) > DATE(b.EventDate)
                THEN DATEDIFF(DATE(b.EventEndDate), DATE(b.EventDate)) + 1 ELSE 1 END AS DayCount,
           b.AdvancePaid AS AdvancePaid, b.CustomerTotalCost AS CustomerTotalCost,
           b.BalancePaidOnApp AS BalancePaidOnApp
    FROM Bookings b
    LEFT JOIN Customers c ON c.Id = b.CustomerId
    LEFT JOIN Services s ON s.Id = b.ServiceId
    WHERE b.VendorId = p_VendorId
      AND b.EventDate IS NOT NULL
      AND DATE(b.EventDate) <= p_ToDate
      AND DATE(COALESCE(b.EventEndDate, b.EventDate)) >= p_FromDate
      AND b.Status NOT IN ('Cancelled', 'Rejected', 'Completed')
    UNION ALL
    SELECT DATE(sr.EventDate) AS EventDay,
           DATE(COALESCE(sr.EventEndDate, sr.EventDate)) AS EventEndDay,
           DATE_FORMAT(sr.EventDate, '%Y-%m-%d') AS RangeStart,
           DATE_FORMAT(COALESCE(sr.EventEndDate, sr.EventDate), '%Y-%m-%d') AS RangeEnd,
           sr.Status, 'Service Request' AS Source,
           COALESCE(c.Name, 'Customer') AS CustomerName,
           COALESCE(c.Phone, '') AS CustomerPhone,
           COALESCE(c.Email, '') AS CustomerEmail,
           COALESCE(s.ServiceType, '') AS ServiceType,
           COALESCE(sr.EventType, '') AS EventType,
           sr.EventStartTime AS StartTime, sr.EventEndTime AS EndTime,
           sr.PartyLocation, sr.PartyPinCode,
           sr.TotalCost AS TotalCost,
           sr.Id AS RelatedId,
           COALESCE(sr.GuestCount, 0) AS GuestCount,
           COALESCE(sr.DayCount, 1) AS DayCount,
           0 AS AdvancePaid, 0 AS CustomerTotalCost,
           FALSE AS BalancePaidOnApp
    FROM ServiceRequests sr
    LEFT JOIN Customers c ON c.Id = sr.CustomerId
    LEFT JOIN Services s ON s.Id = sr.ServiceId
    WHERE sr.VendorId = p_VendorId
      AND sr.EventDate IS NOT NULL
      AND DATE(sr.EventDate) <= p_ToDate
      AND DATE(COALESCE(sr.EventEndDate, sr.EventDate)) >= p_FromDate
      AND sr.Status NOT IN ('Rejected', 'Cancelled', 'Paid', 'Expired');
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorBookingsWithCustomerDetails;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorBookingsWithCustomerDetails(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT b.*, c.Name AS CustomerName, c.Email AS CustomerEmail, c.Phone AS CustomerPhone, s.ServiceType
    FROM Bookings b
    LEFT JOIN Customers c ON b.CustomerId = c.Id
    LEFT JOIN Services s ON b.ServiceId = s.Id
    WHERE b.VendorId = p_VendorId
    ORDER BY b.BookingDate DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetBooking;
DELIMITER $$
CREATE PROCEDURE sp_GetBooking(IN p_Id VARCHAR(36))
BEGIN
    SELECT * FROM Bookings WHERE Id = p_Id LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_MarkAdvanceAsPaid;
DELIMITER $$
CREATE PROCEDURE sp_MarkAdvanceAsPaid(IN p_BookingId VARCHAR(36))
BEGIN
    UPDATE Bookings
    SET AdvancePaid = CustomerTotalCost, BalanceAmount = 0, BalancePaidOnApp = TRUE, Status = 'Confirmed'
    WHERE Id = p_BookingId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_MarkBalanceAsPaid;
DELIMITER $$
CREATE PROCEDURE sp_MarkBalanceAsPaid(IN p_BookingId VARCHAR(36))
BEGIN
    UPDATE Bookings SET BalancePaidOnApp = TRUE, Status = 'Confirmed' WHERE Id = p_BookingId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateVendor;
DELIMITER $$
CREATE PROCEDURE sp_UpdateVendor(
    IN p_Id VARCHAR(36), IN p_Name VARCHAR(255), IN p_Email VARCHAR(255), IN p_Phone VARCHAR(20),
    IN p_ProfilePicture VARCHAR(500), IN p_Address VARCHAR(500), IN p_PinCode VARCHAR(10),
    IN p_IsRegistered TINYINT, IN p_TrustScore INT, IN p_WalletBalance DECIMAL(12,2),
    IN p_AccountHolderName VARCHAR(100), IN p_AccountNumber VARCHAR(50), IN p_IfscCode VARCHAR(20), IN p_UpiId VARCHAR(100))
BEGIN
    UPDATE Vendors
    SET Name = p_Name, Email = p_Email, Phone = p_Phone, ProfilePicture = p_ProfilePicture,
        Address = p_Address, PinCode = p_PinCode, IsRegistered = p_IsRegistered, TrustScore = p_TrustScore,
        WalletBalance = p_WalletBalance, AccountHolderName = p_AccountHolderName, AccountNumber = p_AccountNumber,
        IfscCode = p_IfscCode, UpiId = p_UpiId
    WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_RequestPayout;
DELIMITER $$
CREATE PROCEDURE sp_RequestPayout(
    IN p_VendorId VARCHAR(36), IN p_Amount DECIMAL(12,2), IN p_Description VARCHAR(500),
    IN p_TransactionId VARCHAR(36), OUT p_Success TINYINT)
BEGIN
    DECLARE v_rows INT DEFAULT 0;
    SET p_Success = 0;
    START TRANSACTION;
    UPDATE Vendors SET WalletBalance = WalletBalance - p_Amount
    WHERE Id = p_VendorId AND WalletBalance >= p_Amount;
    SET v_rows = ROW_COUNT();
    IF v_rows = 0 THEN
        ROLLBACK;
    ELSE
        INSERT INTO WalletTransactions (Id, VendorId, TransactionType, Amount, Description, TransactionDate)
        VALUES (p_TransactionId, p_VendorId, 'Debit', p_Amount, p_Description, NOW());
        COMMIT;
        SET p_Success = 1;
    END IF;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_IsVendorServingPinCode;
DELIMITER $$
CREATE PROCEDURE sp_IsVendorServingPinCode(IN p_VendorId VARCHAR(36), IN p_PartyPinCode VARCHAR(10))
BEGIN
    SELECT COUNT(1)
    FROM (
        SELECT PinCode FROM Vendors WHERE Id = p_VendorId
        UNION
        SELECT PinCode FROM VendorServiceLocations WHERE VendorId = p_VendorId
    ) served
    WHERE PinCode = p_PartyPinCode;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_CancelBookingByCustomer;
DELIMITER $$
CREATE PROCEDURE sp_CancelBookingByCustomer(
    IN p_Id VARCHAR(36), IN p_CustomerId VARCHAR(36), IN p_TotalPaid DECIMAL(12,2),
    IN p_PolicyPercent DECIMAL(5,2), IN p_RefundAmount DECIMAL(12,2), IN p_CancelReason VARCHAR(500),
    OUT p_Success TINYINT)
BEGIN
    DECLARE v_rows INT DEFAULT 0;
    SET p_Success = 0;
    UPDATE Bookings
    SET Status = 'Cancelled',
        CancelledBy = 'Customer',
        CancelledAt = NOW(),
        TotalPaidAtCancel = p_TotalPaid,
        PolicyRefundPercent = p_PolicyPercent,
        RefundAmount = p_RefundAmount,
        RefundStatus = CASE WHEN p_RefundAmount > 0 THEN 'Pending' ELSE 'None' END,
        CancelReason = p_CancelReason
    WHERE Id = p_Id
      AND CustomerId = p_CustomerId
      AND Status NOT IN ('Cancelled', 'Rejected', 'Completed');
    SET v_rows = ROW_COUNT();
    IF v_rows > 0 THEN
        SET p_Success = 1;
    END IF;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetBookingRefundsForAdmin;
DELIMITER $$
CREATE PROCEDURE sp_GetBookingRefundsForAdmin(IN p_RefundStatus VARCHAR(20))
BEGIN
    SELECT b.Id AS BookingId, b.CustomerId, c.Name AS CustomerName, c.Email AS CustomerEmail,
           b.VendorId, v.Name AS VendorName, s.ServiceType,
           b.EventDate, b.CancelledAt, b.CancelledBy, b.CancelReason,
           b.TotalPaidAtCancel, b.PolicyRefundPercent, b.RefundAmount, b.AdminRefundAmount,
           b.RefundStatus, b.RefundProcessedAt, b.RefundProcessedBy, b.Status AS BookingStatus
    FROM Bookings b
    LEFT JOIN Customers c ON b.CustomerId = c.Id
    LEFT JOIN Vendors v ON b.VendorId = v.Id
    LEFT JOIN Services s ON b.ServiceId = s.Id
    WHERE b.CancelledBy = 'Customer'
      AND (
          p_RefundStatus IS NULL OR p_RefundStatus = '' OR p_RefundStatus = 'All'
          OR b.RefundStatus = p_RefundStatus
      )
    ORDER BY
        CASE WHEN b.RefundStatus = 'Pending' THEN 0 ELSE 1 END,
        b.CancelledAt DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_ProcessBookingRefund;
DELIMITER $$
CREATE PROCEDURE sp_ProcessBookingRefund(
    IN p_BookingId VARCHAR(36), IN p_AdminId VARCHAR(36), IN p_AdminAmount DECIMAL(12,2),
    IN p_RefundStatus VARCHAR(20), OUT p_Success TINYINT)
BEGIN
    DECLARE v_rows INT DEFAULT 0;
    SET p_Success = 0;
    UPDATE Bookings
    SET AdminRefundAmount = p_AdminAmount,
        RefundStatus = p_RefundStatus,
        RefundProcessedAt = NOW(),
        RefundProcessedBy = p_AdminId
    WHERE Id = p_BookingId
      AND RefundStatus = 'Pending';
    SET v_rows = ROW_COUNT();
    IF v_rows > 0 THEN
        SET p_Success = 1;
    END IF;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_RequestBookingLocationChange;
DELIMITER $$
CREATE PROCEDURE sp_RequestBookingLocationChange(
    IN p_BookingId VARCHAR(36), IN p_CustomerId VARCHAR(36), IN p_PartyLocation VARCHAR(500),
    IN p_PartyPinCode VARCHAR(10), IN p_PartyLatitude DECIMAL(10,7), IN p_PartyLongitude DECIMAL(10,7),
    OUT p_Success TINYINT)
BEGIN
    DECLARE v_rows INT DEFAULT 0;
    SET p_Success = 0;
    UPDATE Bookings
    SET PendingPartyLocation = p_PartyLocation,
        PendingPartyPinCode = p_PartyPinCode,
        PendingPartyLatitude = p_PartyLatitude,
        PendingPartyLongitude = p_PartyLongitude,
        LocationChangeStatus = 'Pending',
        LocationChangeRequestedAt = NOW(),
        LocationChangeResolvedAt = NULL
    WHERE Id = p_BookingId
      AND CustomerId = p_CustomerId
      AND Status IN ('Requested', 'Approved', 'Confirmed')
      AND DATE(EventDate) >= CURDATE()
      AND (LocationChangeStatus IS NULL OR LocationChangeStatus <> 'Pending');
    SET v_rows = ROW_COUNT();
    IF v_rows > 0 THEN
        SET p_Success = 1;
    END IF;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_ApproveBookingLocationChange;
DELIMITER $$
CREATE PROCEDURE sp_ApproveBookingLocationChange(
    IN p_BookingId VARCHAR(36), IN p_VendorId VARCHAR(36), OUT p_Success TINYINT)
BEGIN
    DECLARE v_rows INT DEFAULT 0;
    SET p_Success = 0;
    UPDATE Bookings
    SET PartyLocation = PendingPartyLocation,
        PartyPinCode = PendingPartyPinCode,
        PartyLatitude = PendingPartyLatitude,
        PartyLongitude = PendingPartyLongitude,
        PendingPartyLocation = NULL,
        PendingPartyPinCode = NULL,
        PendingPartyLatitude = NULL,
        PendingPartyLongitude = NULL,
        LocationChangeStatus = 'Approved',
        LocationChangeResolvedAt = NOW()
    WHERE Id = p_BookingId
      AND VendorId = p_VendorId
      AND LocationChangeStatus = 'Pending';
    SET v_rows = ROW_COUNT();
    IF v_rows > 0 THEN
        SET p_Success = 1;
    END IF;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_RejectBookingLocationChange;
DELIMITER $$
CREATE PROCEDURE sp_RejectBookingLocationChange(
    IN p_BookingId VARCHAR(36), IN p_VendorId VARCHAR(36), OUT p_Success TINYINT)
BEGIN
    DECLARE v_rows INT DEFAULT 0;
    SET p_Success = 0;
    UPDATE Bookings
    SET PendingPartyLocation = NULL,
        PendingPartyPinCode = NULL,
        PendingPartyLatitude = NULL,
        PendingPartyLongitude = NULL,
        LocationChangeStatus = 'Rejected',
        LocationChangeResolvedAt = NOW()
    WHERE Id = p_BookingId
      AND VendorId = p_VendorId
      AND LocationChangeStatus = 'Pending';
    SET v_rows = ROW_COUNT();
    IF v_rows > 0 THEN
        SET p_Success = 1;
    END IF;
END$$
DELIMITER ;
