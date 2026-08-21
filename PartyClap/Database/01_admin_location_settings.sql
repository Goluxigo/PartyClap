-- PartyClap stored procedures: Admin, Location, Settings
-- Run against partyclapdb after backup.

USE partyclapdb;

DROP PROCEDURE IF EXISTS sp_GetAdminByEmail;
DELIMITER $$
CREATE PROCEDURE sp_GetAdminByEmail(IN p_Email VARCHAR(255))
BEGIN
    SELECT Id, Email, PasswordHash FROM Admins WHERE Email = p_Email LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_RegisterAdmin;
DELIMITER $$
CREATE PROCEDURE sp_RegisterAdmin(IN p_Id VARCHAR(36), IN p_Email VARCHAR(255), IN p_PasswordHash VARCHAR(255))
BEGIN
    INSERT INTO Admins (Id, Email, PasswordHash) VALUES (p_Id, p_Email, p_PasswordHash);
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetAdminCount;
DELIMITER $$
CREATE PROCEDURE sp_GetAdminCount()
BEGIN
    SELECT COUNT(*) FROM Admins;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_UpdateAdminPasswordHash;
DELIMITER $$
CREATE PROCEDURE sp_UpdateAdminPasswordHash(IN p_Id VARCHAR(36), IN p_PasswordHash VARCHAR(255))
BEGIN
    UPDATE Admins SET PasswordHash = p_PasswordHash WHERE Id = p_Id;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetAllowedPinCodes;
DELIMITER $$
CREATE PROCEDURE sp_GetAllowedPinCodes()
BEGIN
    SELECT PinCode, CityName FROM AllowedPinCodes ORDER BY PinCode;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_AddAllowedPinCode;
DELIMITER $$
CREATE PROCEDURE sp_AddAllowedPinCode(IN p_PinCode VARCHAR(10), IN p_CityName VARCHAR(100))
BEGIN
    INSERT INTO AllowedPinCodes (PinCode, CityName) VALUES (p_PinCode, p_CityName)
    ON DUPLICATE KEY UPDATE CityName = p_CityName;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_DeleteAllowedPinCode;
DELIMITER $$
CREATE PROCEDURE sp_DeleteAllowedPinCode(IN p_PinCode VARCHAR(10))
BEGIN
    DELETE FROM AllowedPinCodes WHERE PinCode = p_PinCode;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetLocations;
DELIMITER $$
CREATE PROCEDURE sp_GetLocations()
BEGIN
    SELECT PinCode, AreaName, City, State FROM Locations ORDER BY State, City, PinCode;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetStates;
DELIMITER $$
CREATE PROCEDURE sp_GetStates()
BEGIN
    SELECT DISTINCT State FROM Locations ORDER BY State;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetCitiesByState;
DELIMITER $$
CREATE PROCEDURE sp_GetCitiesByState(IN p_State VARCHAR(100))
BEGIN
    SELECT DISTINCT City
    FROM Locations
    WHERE TRIM(UPPER(State)) = TRIM(UPPER(p_State))
       OR State LIKE CONCAT('%', TRIM(p_State), '%')
    ORDER BY City;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetPinCodesByCity;
DELIMITER $$
CREATE PROCEDURE sp_GetPinCodesByCity(IN p_City VARCHAR(100), IN p_State VARCHAR(100))
BEGIN
    IF p_State IS NULL OR TRIM(p_State) = '' THEN
        SELECT PinCode, AreaName, City, State
        FROM Locations
        WHERE TRIM(UPPER(City)) = TRIM(UPPER(p_City))
        ORDER BY PinCode;
    ELSE
        SELECT PinCode, AreaName, City, State
        FROM Locations
        WHERE TRIM(UPPER(City)) = TRIM(UPPER(p_City))
          AND TRIM(UPPER(State)) = TRIM(UPPER(p_State))
        ORDER BY PinCode;
    END IF;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_SearchPinCodes;
DELIMITER $$
CREATE PROCEDURE sp_SearchPinCodes(IN p_SearchTerm VARCHAR(100))
BEGIN
    SELECT PinCode, AreaName, City, State
    FROM Locations
    WHERE PinCode LIKE p_SearchTerm
       OR AreaName LIKE p_SearchTerm
       OR City LIKE p_SearchTerm
    ORDER BY PinCode
    LIMIT 50;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_GetAppSetting;
DELIMITER $$
CREATE PROCEDURE sp_GetAppSetting(IN p_Key VARCHAR(64))
BEGIN
    SELECT SettingValue FROM AppSettings WHERE SettingKey = p_Key LIMIT 1;
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_SetAppSetting;
DELIMITER $$
CREATE PROCEDURE sp_SetAppSetting(IN p_Key VARCHAR(64), IN p_Value VARCHAR(255))
BEGIN
    INSERT INTO AppSettings (SettingKey, SettingValue) VALUES (p_Key, p_Value)
    ON DUPLICATE KEY UPDATE SettingValue = p_Value, UpdatedDate = NOW();
END$$
DELIMITER ;

DROP PROCEDURE IF EXISTS sp_SeedAppSetting;
DELIMITER $$
CREATE PROCEDURE sp_SeedAppSetting(IN p_Key VARCHAR(64), IN p_Value VARCHAR(255))
BEGIN
    INSERT IGNORE INTO AppSettings (SettingKey, SettingValue) VALUES (p_Key, p_Value);
END$$
DELIMITER ;
