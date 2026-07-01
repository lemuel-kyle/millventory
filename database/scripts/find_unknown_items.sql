-- ============================================
-- FIND ITEMS WITH "Unknown" VARIETY
-- ============================================
-- This helps identify why some items show as "Unknown"
-- ============================================

USE ricemill_db;

-- Find items that don't match any rice records
SELECT 
    i.ID,
    i.Date,
    i.Name as ItemName,
    i.Price,
    i.Quantity,
    'No matching rice record found' as Issue
FROM item i
WHERE NOT EXISTS (
    SELECT 1 
    FROM rice r 
    WHERE (
        (i.Name LIKE '%(Bulk)%' AND r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', '')) AND (r.LooseRiceKg > 0 OR r.Weight = 0))
        OR
        (i.Name LIKE '%|%' AND r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) 
         AND r.Weight = CAST(TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) AS DECIMAL(5,2)))
        OR
        (r.RiceSackName = i.Name AND r.Weight > 0)
    )
    AND r.Source = 'Milled' 
    AND r.CostPerKg > 0
)
ORDER BY i.Name;

-- Show all unique item names and their formats
SELECT 
    Name as ItemName,
    COUNT(*) as Count,
    CASE 
        WHEN Name LIKE '%(Bulk)%' THEN 'Bulk Format'
        WHEN Name LIKE '%|%' THEN 'Sack Format (with |)'
        ELSE 'Simple Name (no format)'
    END as FormatType
FROM item
GROUP BY Name
ORDER BY Name;

-- Show all rice RiceSackNames for comparison
SELECT DISTINCT
    RiceSackName,
    Variant,
    Weight,
    Source,
    COUNT(*) as RecordCount
FROM rice
WHERE Source = 'Milled' AND CostPerKg > 0
GROUP BY RiceSackName, Variant, Weight, Source
ORDER BY RiceSackName, Weight;

