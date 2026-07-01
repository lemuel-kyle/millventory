-- ============================================
-- VERIFY BRAND SALES - Compare with Profitability Analysis
-- ============================================
-- This helps verify if the brand profitability numbers are correct
-- ============================================

USE ricemill_db;

-- 1. Check Standard Rice sales directly from item table
SELECT 
    'Standard Rice Sales Check' as CheckType,
    COUNT(*) as ItemCount,
    SUM(i.Price) as TotalSales,
    SUM(i.Quantity) as TotalQuantity,
    MIN(i.Date) as FirstSale,
    MAX(i.Date) as LastSale
FROM item i
WHERE (
    i.Name LIKE 'Standard Rice%'
    OR i.Name LIKE '%Standard Rice%'
)
AND i.Date IS NOT NULL 
AND i.Date != ''
AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
);

-- 2. Show all Standard Rice items with details
SELECT 
    i.ID,
    i.Date,
    i.Name,
    i.Price,
    i.Quantity,
    CASE 
        WHEN i.Name LIKE '%(Bulk)%' THEN REPLACE(i.Name, ' (Bulk)', '')
        WHEN i.Name LIKE '%|%' THEN SUBSTRING_INDEX(i.Name, '|', 1)
        ELSE i.Name
    END as ExtractedBrand
FROM item i
WHERE (
    i.Name LIKE 'Standard Rice%'
    OR i.Name LIKE '%Standard Rice%'
)
AND i.Date IS NOT NULL 
AND i.Date != ''
AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
)
ORDER BY i.Date DESC, i.Price DESC
LIMIT 50;

-- 3. Group Standard Rice by extracted brand name (same logic as profitability query)
SELECT 
    TRIM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN REPLACE(i.Name, ' (Bulk)', '')
            WHEN i.Name LIKE '%|%' THEN SUBSTRING_INDEX(i.Name, '|', 1)
            ELSE i.Name
        END
    ) as BrandName,
    COUNT(*) as ItemCount,
    SUM(i.Price) as TotalSales,
    SUM(i.Quantity) as TotalQuantity
FROM item i
WHERE (
    i.Name LIKE 'Standard Rice%'
    OR i.Name LIKE '%Standard Rice%'
)
AND i.Date IS NOT NULL 
AND i.Date != ''
AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
)
GROUP BY BrandName;

-- 4. Check all brands to see if any have similar names that might be grouped together
SELECT 
    TRIM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN REPLACE(i.Name, ' (Bulk)', '')
            WHEN i.Name LIKE '%|%' THEN SUBSTRING_INDEX(i.Name, '|', 1)
            ELSE i.Name
        END
    ) as BrandName,
    COUNT(*) as ItemCount,
    SUM(i.Price) as TotalSales
FROM item i
WHERE i.Date IS NOT NULL 
AND i.Date != ''
AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
)
GROUP BY BrandName
HAVING BrandName LIKE '%Standard%' OR BrandName LIKE '%Rice%'
ORDER BY TotalSales DESC;

-- 5. Check for items that might be incorrectly grouped (items with "Standard" or "Rice" in name)
SELECT 
    i.Name as ItemName,
    TRIM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN REPLACE(i.Name, ' (Bulk)', '')
            WHEN i.Name LIKE '%|%' THEN SUBSTRING_INDEX(i.Name, '|', 1)
            ELSE i.Name
        END
    ) as ExtractedBrand,
    i.Price,
    i.Quantity,
    i.Date
FROM item i
WHERE i.Date IS NOT NULL 
AND i.Date != ''
AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
)
AND (
    i.Name LIKE '%Standard%'
    OR i.Name LIKE '%Rice%'
)
ORDER BY ExtractedBrand, i.Date DESC;

