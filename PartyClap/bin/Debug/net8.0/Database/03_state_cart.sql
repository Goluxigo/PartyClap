-- PartyClap stored procedures: States, Cart
USE partyclapdb;

DROP PROCEDURE IF EXISTS sp_GetAllStates;
DELIMITER $$
CREATE PROCEDURE sp_GetAllStates()
BEGIN
    SELECT s.Id, s.Name, s.Code, s.IsEnabled,
           COUNT(DISTINCT l.City) AS CityCount,
           COUNT(DISTINCT l.PinCode) AS PinCodeCount
    FROM States s
    LEFT JOIN Locations l ON TRIM(UPPER(l.State)) = TRIM(UPPER(s.Name))
    GROUP BY s.Id, s.Name, s.Code, s.IsEnabled
    ORDER BY s.Name;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetEnabledStateNames;
DELIMITER $$
CREATE PROCEDURE sp_GetEnabledStateNames()
BEGIN
    SELECT Name FROM States WHERE IsEnabled = 1 ORDER BY Name;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_SetStateEnabled;
DELIMITER $$
CREATE PROCEDURE sp_SetStateEnabled(IN p_Id INT, IN p_Enabled TINYINT)
BEGIN
    UPDATE States SET IsEnabled = p_Enabled WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_SetAllStatesEnabled;
DELIMITER $$
CREATE PROCEDURE sp_SetAllStatesEnabled(IN p_Enabled TINYINT)
BEGIN
    UPDATE States SET IsEnabled = p_Enabled;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_IsStateEnabled;
DELIMITER $$
CREATE PROCEDURE sp_IsStateEnabled(IN p_Name VARCHAR(100))
BEGIN
    SELECT IsEnabled FROM States WHERE TRIM(UPPER(Name)) = TRIM(UPPER(p_Name)) LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetStateByPinCode;
DELIMITER $$
CREATE PROCEDURE sp_GetStateByPinCode(IN p_PinCode VARCHAR(10))
BEGIN
    SELECT State FROM Locations WHERE PinCode = p_PinCode LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_ImportLocationRow;
DELIMITER $$
CREATE PROCEDURE sp_ImportLocationRow(
    IN p_PinCode VARCHAR(10), IN p_AreaName VARCHAR(100), IN p_City VARCHAR(50), IN p_State VARCHAR(50))
BEGIN
    INSERT IGNORE INTO Locations (PinCode, AreaName, City, State)
    VALUES (p_PinCode, p_AreaName, p_City, p_State);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_RegisterStateFromImport;
DELIMITER $$
CREATE PROCEDURE sp_RegisterStateFromImport(IN p_Name VARCHAR(100))
BEGIN
    INSERT IGNORE INTO States (Name, IsEnabled) VALUES (p_Name, 1);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_SeedStateRow;
DELIMITER $$
CREATE PROCEDURE sp_SeedStateRow(IN p_Name VARCHAR(100), IN p_Code VARCHAR(10))
BEGIN
    INSERT IGNORE INTO States (Name, Code) VALUES (p_Name, p_Code);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddToCartCustomer;
DELIMITER $$
CREATE PROCEDURE sp_AddToCartCustomer(
    IN p_CustomerId VARCHAR(36), IN p_ServiceId VARCHAR(36), IN p_VendorId VARCHAR(36),
    IN p_EventDate DATETIME, IN p_EventEndDate DATETIME, IN p_PartyLocation VARCHAR(500), IN p_PartyPinCode VARCHAR(10),
    IN p_PartyLatitude DECIMAL(10,7), IN p_PartyLongitude DECIMAL(10,7))
BEGIN
    IF EXISTS (SELECT 1 FROM CartItems WHERE CustomerId = p_CustomerId AND ServiceId = p_ServiceId) THEN
        UPDATE CartItems
        SET EventDate = p_EventDate, EventEndDate = p_EventEndDate, VendorId = p_VendorId,
            PartyLocation = p_PartyLocation, PartyPinCode = p_PartyPinCode,
            PartyLatitude = p_PartyLatitude, PartyLongitude = p_PartyLongitude
        WHERE CustomerId = p_CustomerId AND ServiceId = p_ServiceId;
    ELSE
        INSERT INTO CartItems (CookieId, CustomerId, ServiceId, VendorId, EventDate, EventEndDate, PartyLocation, PartyPinCode, PartyLatitude, PartyLongitude)
        VALUES (NULL, p_CustomerId, p_ServiceId, p_VendorId, p_EventDate, p_EventEndDate, p_PartyLocation, p_PartyPinCode, p_PartyLatitude, p_PartyLongitude);
    END IF;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddToCartGuest;
DELIMITER $$
CREATE PROCEDURE sp_AddToCartGuest(
    IN p_CookieId VARCHAR(64), IN p_ServiceId VARCHAR(36), IN p_VendorId VARCHAR(36),
    IN p_EventDate DATETIME, IN p_EventEndDate DATETIME, IN p_PartyLocation VARCHAR(500), IN p_PartyPinCode VARCHAR(10),
    IN p_PartyLatitude DECIMAL(10,7), IN p_PartyLongitude DECIMAL(10,7))
BEGIN
    INSERT INTO CartItems (CookieId, CustomerId, ServiceId, VendorId, EventDate, EventEndDate, PartyLocation, PartyPinCode, PartyLatitude, PartyLongitude)
    SELECT p_CookieId, NULL, p_ServiceId, p_VendorId, p_EventDate, p_EventEndDate, p_PartyLocation, p_PartyPinCode, p_PartyLatitude, p_PartyLongitude
    FROM DUAL
    WHERE NOT EXISTS (
        SELECT 1 FROM CartItems
        WHERE CookieId = p_CookieId AND ServiceId = p_ServiceId AND CustomerId IS NULL
    );
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCartItemsByCustomer;
DELIMITER $$
CREATE PROCEDURE sp_GetCartItemsByCustomer(IN p_CustomerId VARCHAR(36))
BEGIN
    SELECT ci.Id, ci.CookieId, ci.CustomerId, ci.ServiceId, ci.VendorId, ci.EventDate,
           ci.EventEndDate, ci.EventStartTime, ci.EventEndTime,
           ci.PartyLocation, ci.PartyPinCode, ci.PartyLatitude, ci.PartyLongitude,
           s.ServiceType, s.Cost, s.WeekendCost, s.Unit, s.MediaUrl,
           v.Name AS VendorName
    FROM CartItems ci
    INNER JOIN Services s ON ci.ServiceId = s.Id
    INNER JOIN Vendors v ON ci.VendorId = v.Id
    WHERE ci.CustomerId = p_CustomerId
    ORDER BY ci.Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCartItemsByCookie;
DELIMITER $$
CREATE PROCEDURE sp_GetCartItemsByCookie(IN p_CookieId VARCHAR(64))
BEGIN
    SELECT ci.Id, ci.CookieId, ci.CustomerId, ci.ServiceId, ci.VendorId, ci.EventDate,
           ci.EventEndDate, ci.EventStartTime, ci.EventEndTime,
           ci.PartyLocation, ci.PartyPinCode, ci.PartyLatitude, ci.PartyLongitude,
           s.ServiceType, s.Cost, s.WeekendCost, s.Unit, s.MediaUrl,
           v.Name AS VendorName
    FROM CartItems ci
    INNER JOIN Services s ON ci.ServiceId = s.Id
    INNER JOIN Vendors v ON ci.VendorId = v.Id
    WHERE ci.CookieId = p_CookieId AND ci.CustomerId IS NULL
    ORDER BY ci.Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetGuestCartItemsForMerge;
DELIMITER $$
CREATE PROCEDURE sp_GetGuestCartItemsForMerge(IN p_CookieId VARCHAR(64))
BEGIN
    SELECT Id, ServiceId, VendorId, EventDate
    FROM CartItems
    WHERE CookieId = p_CookieId AND CustomerId IS NULL;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_CartItemExistsForCustomer;
DELIMITER $$
CREATE PROCEDURE sp_CartItemExistsForCustomer(IN p_CustomerId VARCHAR(36), IN p_ServiceId VARCHAR(36))
BEGIN
    SELECT COUNT(1) FROM CartItems WHERE CustomerId = p_CustomerId AND ServiceId = p_ServiceId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_DeleteCartItemById;
DELIMITER $$
CREATE PROCEDURE sp_DeleteCartItemById(IN p_Id INT)
BEGIN
    DELETE FROM CartItems WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AssignGuestCartItemToCustomer;
DELIMITER $$
CREATE PROCEDURE sp_AssignGuestCartItemToCustomer(IN p_Id INT, IN p_CustomerId VARCHAR(36))
BEGIN
    UPDATE CartItems SET CustomerId = p_CustomerId, CookieId = NULL WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_RemoveFromCart;
DELIMITER $$
CREATE PROCEDURE sp_RemoveFromCart(IN p_CartItemId INT)
BEGIN
    DELETE FROM CartItems WHERE Id = p_CartItemId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_ClearCartByCustomer;
DELIMITER $$
CREATE PROCEDURE sp_ClearCartByCustomer(IN p_CustomerId VARCHAR(36))
BEGIN
    DELETE FROM CartItems WHERE CustomerId = p_CustomerId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_ClearCartByCookie;
DELIMITER $$
CREATE PROCEDURE sp_ClearCartByCookie(IN p_CookieId VARCHAR(64))
BEGIN
    DELETE FROM CartItems WHERE CookieId = p_CookieId AND CustomerId IS NULL;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateCartItemDate;
DELIMITER $$
CREATE PROCEDURE sp_UpdateCartItemDate(IN p_CartItemId INT, IN p_EventDate DATETIME)
BEGIN
    UPDATE CartItems SET EventDate = p_EventDate WHERE Id = p_CartItemId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateCartItemSchedule;
DELIMITER $$
CREATE PROCEDURE sp_UpdateCartItemSchedule(
    IN p_CartItemId INT, IN p_EventDate DATETIME, IN p_EventEndDate DATETIME,
    IN p_StartTime VARCHAR(8), IN p_EndTime VARCHAR(8),
    IN p_PartyLocation VARCHAR(500), IN p_PartyPinCode VARCHAR(10),
    IN p_PartyLatitude DECIMAL(10,7), IN p_PartyLongitude DECIMAL(10,7))
BEGIN
    UPDATE CartItems
    SET EventDate = p_EventDate, EventEndDate = p_EventEndDate,
        EventStartTime = p_StartTime, EventEndTime = p_EndTime,
        PartyLocation = p_PartyLocation, PartyPinCode = p_PartyPinCode,
        PartyLatitude = p_PartyLatitude, PartyLongitude = p_PartyLongitude
    WHERE Id = p_CartItemId;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateBookingSchedule;
DELIMITER $$
CREATE PROCEDURE sp_UpdateBookingSchedule(
    IN p_BookingId VARCHAR(36), IN p_StartTime VARCHAR(8), IN p_EndTime VARCHAR(8),
    IN p_EventEndDate DATETIME, IN p_PartyLocation VARCHAR(500), IN p_PartyPinCode VARCHAR(10),
    IN p_PartyLatitude DECIMAL(10,7), IN p_PartyLongitude DECIMAL(10,7))
BEGIN
    UPDATE Bookings
    SET EventStartTime = p_StartTime, EventEndTime = p_EndTime, EventEndDate = p_EventEndDate,
        PartyLocation = p_PartyLocation, PartyPinCode = p_PartyPinCode,
        PartyLatitude = p_PartyLatitude, PartyLongitude = p_PartyLongitude
    WHERE Id = p_BookingId;
END$$
DELIMITER ;
