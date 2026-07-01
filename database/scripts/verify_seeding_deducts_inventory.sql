-- ============================================
-- VERIFY IF SALES SEEDING DEDUCTS INVENTORY
-- ============================================
-- This query helps check if the sales seeding procedure
-- actually deducts inventory from the rice table
-- ============================================

USE ricemill_db;

-- 1. Check total inventory before and after (manual check)
-- Run this BEFORE seeding sales, note the totals
SELECT 
    'Inventory Before Sales Seeding' AS Report,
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
ORDER BY RiceSackName, Weight, Source;

-- 2. Check total sales created
SELECT 
    'Sales Created' AS Report,
    COUNT(*) AS TotalSales,
    SUM(Quantity) AS TotalQuantitySold,
    SUM(Price) AS TotalRevenue
FROM item;

-- 3. Check if inventory was deducted (compare to what should be available)
-- This shows what inventory SHOULD be left after sales
SELECT 
    'Expected Inventory After Sales' AS Report,
    r.RiceSackName AS Brand,
    CASE 
        WHEN r.Weight = 0 OR r.Weight IS NULL THEN 'Bulk'
        ELSE CONCAT(r.Weight, 'kg')
    END AS Format,
    r.Source,
    -- Original inventory
    (SELECT SUM(Quantity) FROM rice r2 WHERE r2.RiceSackName = r.RiceSackName AND ABS(r2.Weight - COALESCE(r.Weight, 0)) < 0.01 AND r2.Source = r.Source) AS OriginalInventory,
    -- Sales for this brand/format
    CASE 
        WHEN r.Weight > 0 THEN
            (SELECT SUM(i.Quantity) 
             FROM item i 
             WHERE TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) = r.RiceSackName
               AND ABS(CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2)) - r.Weight) < 0.01)
        ELSE
            (SELECT SUM(i.Quantity) 
             FROM item i 
             WHERE TRIM(REPLACE(i.Name, ' (Bulk)', '')) = r.RiceSackName
               AND i.Name LIKE '%(Bulk)%')
    END AS QuantitySold,
    -- Current inventory (what's actually in the table)
    SUM(r.Quantity) AS CurrentInventory,
    SUM(r.LooseRiceKg) AS CurrentBulkKg
FROM rice r
WHERE (r.Quantity > 0 OR r.LooseRiceKg > 0)
GROUP BY r.RiceSackName, r.Weight, r.Source
ORDER BY r.RiceSackName, r.Weight, r.Source;

-- 4. Check for discrepancies (inventory that should have been deducted but wasn't)
SELECT 
    'Inventory Deduction Check' AS Report,
    r.RiceSackName AS Brand,
    CASE 
        WHEN r.Weight = 0 OR r.Weight IS NULL THEN 'Bulk'
        ELSE CONCAT(r.Weight, 'kg')
    END AS Format,
    r.Source,
    SUM(r.Quantity) AS CurrentInventory,
    CASE 
        WHEN r.Weight > 0 THEN
            (SELECT SUM(i.Quantity) 
             FROM item i 
             WHERE TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) = r.RiceSackName
               AND ABS(CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2)) - r.Weight) < 0.01)
        ELSE
            (SELECT SUM(i.Quantity) 
             FROM item i 
             WHERE TRIM(REPLACE(i.Name, ' (Bulk)', '')) = r.RiceSackName
               AND i.Name LIKE '%(Bulk)%')
    END AS QuantitySold,
    CASE 
        WHEN r.Weight > 0 THEN
            'If inventory was deducted, CurrentInventory should be less than original'
        ELSE
            'If inventory was deducted, CurrentBulkKg should be less than original'
    END AS Note
FROM rice r
WHERE (r.Quantity > 0 OR r.LooseRiceKg > 0)
GROUP BY r.RiceSackName, r.Weight, r.Source
HAVING QuantitySold > 0
ORDER BY r.RiceSackName, r.Weight, r.Source;


