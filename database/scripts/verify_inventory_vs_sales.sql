-- ============================================
-- VERIFY INVENTORY VS SALES
-- ============================================
-- This query helps identify:
-- 1. What inventory exists in the rice table
-- 2. What sales were created in the item table
-- 3. Mismatches (sales for items that don't exist in inventory)
-- ============================================

USE ricemill_db;

-- 1. Show all available inventory (grouped by brand and sack size)
SELECT 
    'Available Inventory' AS Report,
    RiceSackName AS Brand,
    CASE 
        WHEN Weight = 0 OR Weight IS NULL THEN 'Bulk'
        ELSE CONCAT(Weight, 'kg')
    END AS Format,
    SUM(Quantity) AS TotalSacks,
    SUM(LooseRiceKg) AS TotalBulkKg,
    Source
FROM rice
WHERE (Quantity > 0 OR LooseRiceKg > 0)
GROUP BY RiceSackName, Weight, Source
ORDER BY RiceSackName, Weight;

-- 2. Show all sales items (grouped by brand and format)
SELECT 
    'Sales Items' AS Report,
    TRIM(
        CASE 
            WHEN Name LIKE '%(Bulk)%' THEN REPLACE(Name, ' (Bulk)', '')
            WHEN Name LIKE '%|%' THEN SUBSTRING_INDEX(Name, '|', 1)
            ELSE Name
        END
    ) AS Brand,
    CASE 
        WHEN Name LIKE '%(Bulk)%' THEN 'Bulk'
        WHEN Name LIKE '%|%' THEN TRIM(REPLACE(SUBSTRING_INDEX(Name, '|', -1), 'kg', ''))
        ELSE 'Unknown'
    END AS Format,
    COUNT(*) AS SaleCount,
    SUM(Quantity) AS TotalQuantity,
    SUM(Price) AS TotalSales
FROM item
GROUP BY Brand, Format
ORDER BY Brand, Format;

-- 3. Find sales for items that DON'T exist in inventory
SELECT 
    'Mismatched Sales (No Inventory)' AS Report,
    i.Name AS ItemName,
    COUNT(*) AS SaleCount,
    SUM(i.Quantity) AS TotalQuantity,
    SUM(i.Price) AS TotalSales,
    i.Date AS FirstSaleDate
FROM item i
LEFT JOIN (
    SELECT DISTINCT 
        RiceSackName,
        Weight,
        LooseRiceKg
    FROM rice
    WHERE Quantity > 0 OR LooseRiceKg > 0
) r ON (
    -- Match bulk items
    (i.Name LIKE '%(Bulk)%' AND r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', '')) AND (r.LooseRiceKg > 0 OR r.Weight = 0))
    OR
    -- Match sack items
    (i.Name LIKE '%|%' AND r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) AND ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01)
)
WHERE r.RiceSackName IS NULL
GROUP BY i.Name, i.Date
ORDER BY TotalSales DESC;

-- 4. Summary: Count of mismatched items
SELECT 
    'Summary' AS Report,
    COUNT(DISTINCT i.Name) AS ItemsWithoutInventory,
    COUNT(*) AS TotalSalesWithoutInventory,
    SUM(i.Price) AS TotalSalesValueWithoutInventory
FROM item i
LEFT JOIN (
    SELECT DISTINCT 
        RiceSackName,
        Weight,
        LooseRiceKg
    FROM rice
    WHERE Quantity > 0 OR LooseRiceKg > 0
) r ON (
    (i.Name LIKE '%(Bulk)%' AND r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', '')) AND (r.LooseRiceKg > 0 OR r.Weight = 0))
    OR
    (i.Name LIKE '%|%' AND r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) AND ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01)
)
WHERE r.RiceSackName IS NULL;

-- 5. Show specific example: Jasmine sales vs inventory
SELECT 
    'Jasmine Analysis' AS Report,
    'Inventory' AS Type,
    CONCAT(Weight, 'kg') AS Format,
    SUM(Quantity) AS Quantity,
    SUM(LooseRiceKg) AS BulkKg
FROM rice
WHERE RiceSackName = 'Jasmine'
  AND (Quantity > 0 OR LooseRiceKg > 0)
GROUP BY Weight
UNION ALL
SELECT 
    'Jasmine Analysis' AS Report,
    'Sales' AS Type,
    CASE 
        WHEN Name LIKE '%(Bulk)%' THEN 'Bulk'
        WHEN Name LIKE '%|%' THEN TRIM(REPLACE(SUBSTRING_INDEX(Name, '|', -1), 'kg', ''))
        ELSE 'Unknown'
    END AS Format,
    SUM(Quantity) AS Quantity,
    0 AS BulkKg
FROM item
WHERE Name LIKE 'Jasmine%'
GROUP BY Format
ORDER BY Type, Format;

