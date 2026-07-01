-- ============================================
-- SEED SALES 2025 - phpMyAdmin Compatible
-- ============================================
-- This version works better with phpMyAdmin
-- Run this ENTIRE file in one go
-- ============================================

USE ricemill_db;

DROP PROCEDURE IF EXISTS SeedSalesYear2025;

DELIMITER $$

CREATE PROCEDURE SeedSalesYear2025()
BEGIN
    DECLARE m INT;
    DECLARE i INT;
    DECLARE j INT;
    DECLARE idx INT;
    DECLARE salesPerDay INT;
    
    DECLARE customerName VARCHAR(255);
    DECLARE contactNo VARCHAR(20);
    DECLARE address VARCHAR(255);
    DECLARE salesDate DATE;
    DECLARE dayInMonth INT;
    
    DECLARE riceName VARCHAR(255);
    DECLARE itemPrice DECIMAL(10,2);
    DECLARE itemQuantity DECIMAL(10,2);
    DECLARE itemTotal DECIMAL(10,2);
    DECLARE customerTotal DECIMAL(10,2);
    
    DECLARE customerID INT;
    DECLARE itemsPerCustomer INT;
    DECLARE phoneTail VARCHAR(7);
    DECLARE city VARCHAR(100);
    DECLARE firstName VARCHAR(50);
    DECLARE lastName VARCHAR(50);
    DECLARE sackSize DECIMAL(5,2);
    DECLARE pricePerKg DECIMAL(10,2);
    DECLARE streetName VARCHAR(100);
    
    SET m = 1;
    
    WHILE m <= 12 DO
        SET salesPerDay = 3 + FLOOR(RAND() * 6);
        SET i = 1;
        
        WHILE i <= salesPerDay DO
            SET dayInMonth = LEAST(1 + (i-1)*10, DAY(LAST_DAY(CONCAT('2025-',LPAD(m,2,'0'),'-01'))));
            SET salesDate = STR_TO_DATE(CONCAT('2025-',LPAD(m,2,'0'),'-',LPAD(dayInMonth,2,'0')), '%Y-%m-%d');
            
            SET idx = ((m-1)*salesPerDay + i - 1) MOD 20 + 1;
            
            CASE (idx MOD 10)
                WHEN 0 THEN SET firstName = 'Maria';
                WHEN 1 THEN SET firstName = 'Juan';
                WHEN 2 THEN SET firstName = 'Jose';
                WHEN 3 THEN SET firstName = 'Ana';
                WHEN 4 THEN SET firstName = 'Carlos';
                WHEN 5 THEN SET firstName = 'Rosa';
                WHEN 6 THEN SET firstName = 'Pedro';
                WHEN 7 THEN SET firstName = 'Carmen';
                WHEN 8 THEN SET firstName = 'Miguel';
                WHEN 9 THEN SET firstName = 'Elena';
            END CASE;
            
            CASE (FLOOR(idx / 10))
                WHEN 0 THEN SET lastName = 'Santos';
                WHEN 1 THEN SET lastName = 'Reyes';
                WHEN 2 THEN SET lastName = 'Cruz';
                WHEN 3 THEN SET lastName = 'Bautista';
                WHEN 4 THEN SET lastName = 'Garcia';
                WHEN 5 THEN SET lastName = 'Torres';
                WHEN 6 THEN SET lastName = 'Villanueva';
                WHEN 7 THEN SET lastName = 'Fernandez';
                WHEN 8 THEN SET lastName = 'Ramos';
                WHEN 9 THEN SET lastName = 'Mendoza';
            END CASE;
            
            SET customerName = CONCAT(firstName, ' ', lastName);
            
            SET phoneTail = LPAD(FLOOR(RAND() * 10000000), 7, '0');
            SET contactNo = CONCAT('09', LPAD(FLOOR(RAND() * 2) + 17, 2, '0'), phoneTail);
            
            CASE (FLOOR(RAND() * 10))
                WHEN 0 THEN SET city = 'Cabanatuan City';
                WHEN 1 THEN SET city = 'Gapan City';
                WHEN 2 THEN SET city = 'San Jose City';
                WHEN 3 THEN SET city = 'Science City of Muñoz';
                WHEN 4 THEN SET city = 'Talavera';
                WHEN 5 THEN SET city = 'Guimba';
                WHEN 6 THEN SET city = 'Aliaga';
                WHEN 7 THEN SET city = 'San Leonardo';
                WHEN 8 THEN SET city = 'Santa Rosa';
                WHEN 9 THEN SET city = 'Zaragoza';
            END CASE;
            
            CASE (FLOOR(RAND() * 5))
                WHEN 0 THEN SET streetName = 'Rizal Street';
                WHEN 1 THEN SET streetName = 'Mabini Avenue';
                WHEN 2 THEN SET streetName = 'Bonifacio Road';
                WHEN 3 THEN SET streetName = 'Aguinaldo Street';
                WHEN 4 THEN SET streetName = 'Luna Street';
            END CASE;
            
            SET address = CONCAT(
                LPAD(FLOOR(RAND() * 999) + 1, 3, '0'),
                ' ',
                streetName,
                ', ',
                city,
                ', Nueva Ecija'
            );
            
            SET itemsPerCustomer = 1 + FLOOR(RAND() * 4);
            SET customerTotal = 0;
            
            INSERT INTO customer (Date, Name, ContactNo, Address, TotalPrice)
            VALUES (DATE_FORMAT(salesDate, '%Y-%m-%d'), customerName, contactNo, address, 0);
            
            SET customerID = LAST_INSERT_ID();
            
            SET j = 1;
            WHILE j <= itemsPerCustomer DO
                CASE ((idx + j - 1) MOD 10)
                    WHEN 0 THEN SET riceName = 'Dinorado';
                    WHEN 1 THEN SET riceName = 'Jasmine';
                    WHEN 2 THEN SET riceName = 'Rc 222';
                    WHEN 3 THEN SET riceName = 'Rc 216';
                    WHEN 4 THEN SET riceName = 'Premium Rice';
                    WHEN 5 THEN SET riceName = 'Zinc Rice';
                    WHEN 6 THEN SET riceName = 'Sinandomeng';
                    WHEN 7 THEN SET riceName = 'Malagkit';
                    WHEN 8 THEN SET riceName = 'IR 64';
                    WHEN 9 THEN SET riceName = 'Standard Rice';
                END CASE;
                
                IF (RAND() < 0.2) THEN
                    -- Bulk rice: format as "RiceName (Bulk)" to match POS system
                    SET itemPrice = NULL;
                    SELECT PricePerKilo INTO itemPrice 
                    FROM variants 
                    WHERE Name = riceName AND SackSize = 0 
                    LIMIT 1;
                    
                    IF itemPrice IS NULL THEN
                        CASE ((idx + j - 1) MOD 10)
                            WHEN 0 THEN SET itemPrice = 42.00;
                            WHEN 1 THEN SET itemPrice = 44.00;
                            WHEN 2 THEN SET itemPrice = 37.00;
                            WHEN 3 THEN SET itemPrice = 38.00;
                            WHEN 4 THEN SET itemPrice = 48.00;
                            WHEN 5 THEN SET itemPrice = 45.00;
                            WHEN 6 THEN SET itemPrice = 39.00;
                            WHEN 7 THEN SET itemPrice = 41.00;
                            WHEN 8 THEN SET itemPrice = 36.00;
                            WHEN 9 THEN SET itemPrice = 35.00;
                        END CASE;
                    END IF;
                    
                    SET itemQuantity = 10.0 + FLOOR(RAND() * 490);
                    -- Format bulk items as "RiceName (Bulk)" to match POS system naming
                    SET riceName = CONCAT(riceName, ' (Bulk)');
                ELSE
                    -- Sack rice: format as "RiceName | SackSizekg" to match POS system
                    IF (RAND() < 0.6) THEN
                        SET sackSize = 25.0;
                    ELSE
                        SET sackSize = 50.0;
                    END IF;
                    
                    SET itemPrice = NULL;
                    SELECT PricePerSack INTO itemPrice 
                    FROM variants 
                    WHERE Name = riceName AND SackSize = sackSize 
                    LIMIT 1;
                    
                    IF itemPrice IS NULL THEN
                        SET pricePerKg = NULL;
                        SELECT PricePerKilo INTO pricePerKg 
                        FROM variants 
                        WHERE Name = riceName AND SackSize = 0 
                        LIMIT 1;
                        
                        IF pricePerKg IS NULL THEN
                            CASE ((idx + j - 1) MOD 10)
                                WHEN 0 THEN SET pricePerKg = 42.00;
                                WHEN 1 THEN SET pricePerKg = 44.00;
                                WHEN 2 THEN SET pricePerKg = 37.00;
                                WHEN 3 THEN SET pricePerKg = 38.00;
                                WHEN 4 THEN SET pricePerKg = 48.00;
                                WHEN 5 THEN SET pricePerKg = 45.00;
                                WHEN 6 THEN SET pricePerKg = 39.00;
                                WHEN 7 THEN SET pricePerKg = 41.00;
                                WHEN 8 THEN SET pricePerKg = 36.00;
                                WHEN 9 THEN SET pricePerKg = 35.00;
                            END CASE;
                        END IF;
                        
                        SET itemPrice = pricePerKg * sackSize;
                    END IF;
                    
                    SET itemQuantity = 1.0 + FLOOR(RAND() * 49);
                    -- Format sack items as "RiceName | SackSizekg" to match POS system naming
                    SET riceName = CONCAT(riceName, ' | ', sackSize, 'kg');
                END IF;
                
                SET itemPrice = ROUND(itemPrice, 2);
                SET itemTotal = itemPrice * itemQuantity;
                SET customerTotal = customerTotal + itemTotal;
                
                -- Insert total price (not unit price) to match POS system behavior
                INSERT INTO item (Date, Customer_ID, Name, Price, Quantity)
                VALUES (
                    DATE_FORMAT(salesDate, '%Y-%m-%d'),
                    customerID,
                    riceName,
                    itemTotal,  -- Use itemTotal (total price), not itemPrice (unit price)
                    itemQuantity
                );
                
                SET j = j + 1;
            END WHILE;
            
            UPDATE customer 
            SET TotalPrice = ROUND(customerTotal, 2)
            WHERE ID = customerID;
            
            SET i = i + 1;
        END WHILE;
        
        SET m = m + 1;
    END WHILE;
    
    SELECT 
        'Sales Seed Complete' as Status,
        COUNT(*) as TotalCustomers,
        SUM(TotalPrice) as TotalSales,
        MIN(Date) as FirstSale,
        MAX(Date) as LastSale
    FROM customer;
    
    SELECT 
        'Items Summary' as Status,
        COUNT(*) as TotalItems,
        SUM(Price * Quantity) as TotalRevenue,
        COUNT(DISTINCT Name) as UniqueProducts
    FROM item;
    
END$$

DELIMITER ;

