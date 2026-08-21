-- PartyClap stored procedures: Customer
USE partyclapdb;

DROP PROCEDURE IF EXISTS sp_SearchServices;
DELIMITER $$
CREATE PROCEDURE sp_SearchServices(
    IN p_SearchTerm VARCHAR(255), IN p_PinCode VARCHAR(10),
    IN p_MinPrice DECIMAL(12,2), IN p_MaxPrice DECIMAL(12,2),
    IN p_Category VARCHAR(50), IN p_EventDate DATE)
BEGIN
    SET @sql = '
        SELECT s.Id, s.VendorId, s.ServiceType, s.Description, s.Cost, s.Unit, s.MediaUrl, s.Attributes,
               v.Name AS VendorName, v.PinCode, v.Address
        FROM Services s
        JOIN Vendors v ON s.VendorId = v.Id
        WHERE s.Cost > 0
          AND v.PinCode IS NOT NULL AND TRIM(v.PinCode) <> ''''
          AND (
              v.PinCode IN (SELECT PinCode FROM AllowedPinCodes)
              OR v.PinCode IN (SELECT DISTINCT PinCode FROM Locations WHERE PinCode IS NOT NULL)
              OR EXISTS (
                  SELECT 1 FROM VendorServiceLocations vsl
                  WHERE vsl.VendorId = v.Id
                    AND (
                        vsl.PinCode IN (SELECT PinCode FROM AllowedPinCodes)
                        OR vsl.PinCode IN (SELECT DISTINCT PinCode FROM Locations WHERE PinCode IS NOT NULL)
                    )
              )
          )';

    IF p_SearchTerm IS NOT NULL AND TRIM(p_SearchTerm) <> '' THEN
        SET @sql = CONCAT(@sql, ' AND (v.Name LIKE ', QUOTE(CONCAT('%', p_SearchTerm, '%')),
            ' OR s.ServiceType LIKE ', QUOTE(CONCAT('%', p_SearchTerm, '%')),
            ' OR s.Description LIKE ', QUOTE(CONCAT('%', p_SearchTerm, '%')),
            ' OR v.Address LIKE ', QUOTE(CONCAT('%', p_SearchTerm, '%')), ')');
    END IF;

    IF p_PinCode IS NOT NULL AND TRIM(p_PinCode) <> '' THEN
        SET @sql = CONCAT(@sql, ' AND v.PinCode = ', QUOTE(p_PinCode));
    END IF;

    IF p_MinPrice IS NOT NULL THEN
        SET @sql = CONCAT(@sql, ' AND s.Cost >= ', p_MinPrice);
    END IF;

    IF p_MaxPrice IS NOT NULL THEN
        SET @sql = CONCAT(@sql, ' AND s.Cost <= ', p_MaxPrice);
    END IF;

    IF p_Category IS NOT NULL AND TRIM(p_Category) <> '' AND LOWER(TRIM(p_Category)) <> 'all' THEN
        SET @cat = LOWER(TRIM(p_Category));
        SET @catClause = CASE @cat
            WHEN 'singer' THEN '(LOWER(s.ServiceType) LIKE ''%sing%'' OR LOWER(s.ServiceType) LIKE ''%music%'' OR LOWER(s.ServiceType) LIKE ''%dj%'')'
            WHEN 'chef' THEN '(LOWER(s.ServiceType) LIKE ''%chef%'' OR LOWER(s.ServiceType) LIKE ''%cater%'')'
            WHEN 'decorator' THEN '(LOWER(s.ServiceType) LIKE ''%decor%'')'
            WHEN 'magician' THEN '(LOWER(s.ServiceType) LIKE ''%magic%'')'
            WHEN 'photographer' THEN '(LOWER(s.ServiceType) LIKE ''%photo%'')'
            WHEN 'event-manager' THEN '(LOWER(s.ServiceType) LIKE ''%event%'' OR LOWER(s.ServiceType) LIKE ''%plan%'')'
            WHEN 'casino' THEN '(LOWER(s.ServiceType) LIKE ''%casino%'')'
            ELSE CONCAT('(LOWER(s.ServiceType) LIKE ', QUOTE(CONCAT('%', REPLACE(@cat, '-', '%'), '%')), ')')
        END;
        SET @sql = CONCAT(@sql, ' AND ', @catClause);
    END IF;

    IF p_EventDate IS NOT NULL THEN
        SET @sql = CONCAT(@sql, ' AND v.Id NOT IN (
            SELECT b.VendorId FROM Bookings b
            WHERE b.EventDate IS NOT NULL AND DATE(b.EventDate) = ', QUOTE(p_EventDate), '
              AND b.Status NOT IN (''Cancelled'', ''Rejected'', ''Completed'')
            UNION
            SELECT sr.VendorId FROM ServiceRequests sr
            WHERE sr.EventDate IS NOT NULL AND DATE(sr.EventDate) = ', QUOTE(p_EventDate), '
              AND sr.Status NOT IN (''Rejected'', ''Cancelled'', ''Paid'', ''Expired'')
        )');
    END IF;

    PREPARE stmt FROM @sql;
    EXECUTE stmt;
    DEALLOCATE PREPARE stmt;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_CreateServiceRequest;
DELIMITER $$
CREATE PROCEDURE sp_CreateServiceRequest(
    IN p_Id VARCHAR(36), IN p_CustomerId VARCHAR(36), IN p_VendorId VARCHAR(36), IN p_ServiceId VARCHAR(36),
    IN p_EventDate DATETIME, IN p_EventEndDate DATETIME, IN p_EventStartTime VARCHAR(8), IN p_EventEndTime VARCHAR(8),
    IN p_DayCount INT, IN p_TotalCost DECIMAL(12,2), IN p_EventType VARCHAR(100), IN p_GuestCount INT,
    IN p_AdditionalDetails TEXT, IN p_PartyLocation VARCHAR(500), IN p_PartyPinCode VARCHAR(10),
    IN p_PartyLatitude DECIMAL(10,7), IN p_PartyLongitude DECIMAL(10,7),
    IN p_Status VARCHAR(50), IN p_CreatedDate DATETIME)
BEGIN
    INSERT INTO ServiceRequests (Id, CustomerId, VendorId, ServiceId, EventDate, EventEndDate, EventStartTime, EventEndTime,
        DayCount, TotalCost, EventType, GuestCount, AdditionalDetails, PartyLocation, PartyPinCode, PartyLatitude, PartyLongitude, Status, CreatedDate)
    VALUES (p_Id, p_CustomerId, p_VendorId, p_ServiceId, p_EventDate, p_EventEndDate, p_EventStartTime, p_EventEndTime,
        p_DayCount, p_TotalCost, p_EventType, p_GuestCount, p_AdditionalDetails, p_PartyLocation, p_PartyPinCode, p_PartyLatitude, p_PartyLongitude, p_Status, p_CreatedDate);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorServiceRequests;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorServiceRequests(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT sr.*, c.Name AS CustomerName, c.Email AS CustomerEmail, c.Phone AS CustomerPhone, s.ServiceType
    FROM ServiceRequests sr
    LEFT JOIN Customers c ON sr.CustomerId = c.Id
    LEFT JOIN Services s ON sr.ServiceId = s.Id
    WHERE sr.VendorId = p_VendorId
    ORDER BY sr.CreatedDate DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCustomerServiceRequestsWithDetails;
DELIMITER $$
CREATE PROCEDURE sp_GetCustomerServiceRequestsWithDetails(IN p_CustomerId VARCHAR(36))
BEGIN
    SELECT sr.*, v.Name AS VendorName, v.Email AS VendorEmail, v.Phone AS VendorPhone, s.ServiceType,
           s.Cost AS DailyCost,
           COALESCE(NULLIF(sr.TotalCost, 0), s.Cost * COALESCE(sr.DayCount, 1)) AS ServiceCost
    FROM ServiceRequests sr
    LEFT JOIN Vendors v ON sr.VendorId = v.Id
    LEFT JOIN Services s ON sr.ServiceId = s.Id
    WHERE sr.CustomerId = p_CustomerId
    ORDER BY sr.CreatedDate DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetVendorServiceRequestsWithDetails;
DELIMITER $$
CREATE PROCEDURE sp_GetVendorServiceRequestsWithDetails(IN p_VendorId VARCHAR(36))
BEGIN
    SELECT sr.*, c.Name AS CustomerName, c.Email AS CustomerEmail, c.Phone AS CustomerPhone, s.ServiceType,
           COALESCE(NULLIF(sr.TotalCost, 0), s.Cost * COALESCE(sr.DayCount, 1)) AS ServiceCost
    FROM ServiceRequests sr
    LEFT JOIN Customers c ON sr.CustomerId = c.Id
    LEFT JOIN Services s ON sr.ServiceId = s.Id
    WHERE sr.VendorId = p_VendorId
    ORDER BY sr.CreatedDate DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateServiceRequestStatus;
DELIMITER $$
CREATE PROCEDURE sp_UpdateServiceRequestStatus(IN p_Id VARCHAR(36), IN p_Status VARCHAR(50))
BEGIN
    UPDATE ServiceRequests SET Status = p_Status, ResponseDate = NOW() WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCustomerBookings;
DELIMITER $$
CREATE PROCEDURE sp_GetCustomerBookings(IN p_CustomerId VARCHAR(36))
BEGIN
    SELECT Id, CustomerId, VendorId, ServiceId, BookingDate, EventDate, EventEndDate,
           EventStartTime, EventEndTime, VendorCost, CustomerTotalCost, AdvancePaid, BalanceAmount, Status, BalancePaidOnApp,
           CancelledBy, CancelledAt, TotalPaidAtCancel, PolicyRefundPercent, RefundAmount, AdminRefundAmount,
           RefundStatus, RefundProcessedAt, RefundProcessedBy, CancelReason,
           PartyLocation, PartyPinCode, PartyLatitude, PartyLongitude,
           PendingPartyLocation, PendingPartyPinCode, PendingPartyLatitude, PendingPartyLongitude,
           LocationChangeStatus, LocationChangeRequestedAt, LocationChangeResolvedAt
    FROM Bookings WHERE CustomerId = p_CustomerId ORDER BY BookingDate DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_RegisterCustomer;
DELIMITER $$
CREATE PROCEDURE sp_RegisterCustomer(
    IN p_Id VARCHAR(36), IN p_Name VARCHAR(255), IN p_Email VARCHAR(255), IN p_Phone VARCHAR(20),
    IN p_PasswordHash VARCHAR(255), IN p_WalletBalance DECIMAL(12,2))
BEGIN
    INSERT INTO Customers (Id, Name, Email, Phone, PasswordHash, WalletBalance)
    VALUES (p_Id, p_Name, p_Email, p_Phone, p_PasswordHash, p_WalletBalance);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCustomerByEmail;
DELIMITER $$
CREATE PROCEDURE sp_GetCustomerByEmail(IN p_Email VARCHAR(255))
BEGIN
    SELECT Id, Name, Email, Phone, PasswordHash, WalletBalance, ProfilePicture, SecondaryPhone, DateOfBirth, Gender, JoinedDate
    FROM Customers WHERE Email = p_Email LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCustomerByPhone;
DELIMITER $$
CREATE PROCEDURE sp_GetCustomerByPhone(IN p_Phone VARCHAR(20))
BEGIN
    SELECT Id, Name, Email, Phone, PasswordHash, WalletBalance, ProfilePicture, SecondaryPhone, DateOfBirth, Gender, JoinedDate
    FROM Customers WHERE Phone = p_Phone LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCustomerLocationsFromVendors;
DELIMITER $$
CREATE PROCEDURE sp_GetCustomerLocationsFromVendors()
BEGIN
    SELECT PinCode, MAX(Address) AS Address FROM Vendors WHERE PinCode IS NOT NULL GROUP BY PinCode;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCustomerById;
DELIMITER $$
CREATE PROCEDURE sp_GetCustomerById(IN p_Id VARCHAR(36))
BEGIN
    SELECT Id, Name, Email, Phone, PasswordHash, WalletBalance, ProfilePicture, SecondaryPhone, DateOfBirth, Gender, JoinedDate
    FROM Customers WHERE Id = p_Id LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddMoneyToWallet;
DELIMITER $$
CREATE PROCEDURE sp_AddMoneyToWallet(
    IN p_CustomerId VARCHAR(36), IN p_Amount DECIMAL(12,2), IN p_Description VARCHAR(500), IN p_TransactionId VARCHAR(36))
BEGIN
    START TRANSACTION;
    UPDATE Customers SET WalletBalance = WalletBalance + p_Amount WHERE Id = p_CustomerId;
    INSERT INTO WalletTransactions (Id, CustomerId, TransactionType, Amount, Description, TransactionDate)
    VALUES (p_TransactionId, p_CustomerId, 'Credit', p_Amount, p_Description, NOW());
    COMMIT;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetWalletTransactions;
DELIMITER $$
CREATE PROCEDURE sp_GetWalletTransactions(IN p_OwnerId VARCHAR(36), IN p_OwnerType VARCHAR(20), IN p_Limit INT)
BEGIN
    IF p_OwnerType = 'Vendor' THEN
        SELECT Id, CustomerId, VendorId, TransactionType, Amount, Description, TransactionDate, BookingId
        FROM WalletTransactions WHERE VendorId = p_OwnerId ORDER BY TransactionDate DESC LIMIT p_Limit;
    ELSE
        SELECT Id, CustomerId, VendorId, TransactionType, Amount, Description, TransactionDate, BookingId
        FROM WalletTransactions WHERE CustomerId = p_OwnerId ORDER BY TransactionDate DESC LIMIT p_Limit;
    END IF;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateCustomerProfile;
DELIMITER $$
CREATE PROCEDURE sp_UpdateCustomerProfile(
    IN p_Id VARCHAR(36), IN p_Name VARCHAR(255), IN p_Phone VARCHAR(20), IN p_SecondaryPhone VARCHAR(20),
    IN p_DateOfBirth DATE, IN p_Gender VARCHAR(20), IN p_ProfilePicture VARCHAR(500))
BEGIN
    UPDATE Customers
    SET Name = p_Name, Phone = p_Phone, SecondaryPhone = p_SecondaryPhone,
        DateOfBirth = p_DateOfBirth, Gender = p_Gender, ProfilePicture = p_ProfilePicture
    WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCustomerAddresses;
DELIMITER $$
CREATE PROCEDURE sp_GetCustomerAddresses(IN p_CustomerId VARCHAR(36))
BEGIN
    SELECT * FROM CustomerAddresses WHERE CustomerId = p_CustomerId ORDER BY IsDefault DESC, CreatedDate DESC;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_ClearDefaultAddresses;
DELIMITER $$
CREATE PROCEDURE sp_ClearDefaultAddresses(IN p_CustomerId VARCHAR(36))
BEGIN
    UPDATE CustomerAddresses SET IsDefault = 0 WHERE CustomerId = p_CustomerId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddCustomerAddress;
DELIMITER $$
CREATE PROCEDURE sp_AddCustomerAddress(
    IN p_Id VARCHAR(36), IN p_CustomerId VARCHAR(36), IN p_Label VARCHAR(50), IN p_RecipientName VARCHAR(100),
    IN p_Phone VARCHAR(20), IN p_AddressLine1 VARCHAR(255), IN p_AddressLine2 VARCHAR(255),
    IN p_City VARCHAR(100), IN p_State VARCHAR(100), IN p_PinCode VARCHAR(10), IN p_IsDefault TINYINT)
BEGIN
    INSERT INTO CustomerAddresses (Id, CustomerId, Label, RecipientName, Phone, AddressLine1, AddressLine2, City, State, PinCode, IsDefault, CreatedDate)
    VALUES (p_Id, p_CustomerId, p_Label, p_RecipientName, p_Phone, p_AddressLine1, p_AddressLine2, p_City, p_State, p_PinCode, p_IsDefault, NOW());
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_DeleteCustomerAddress;
DELIMITER $$
CREATE PROCEDURE sp_DeleteCustomerAddress(IN p_Id VARCHAR(36), IN p_CustomerId VARCHAR(36))
BEGIN
    DELETE FROM CustomerAddresses WHERE Id = p_Id AND CustomerId = p_CustomerId;
END$$
DELIMITER ;
