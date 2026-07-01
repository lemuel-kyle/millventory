-- ============================================
-- COMPREHENSIVE COGS FIX
-- ============================================
-- This fixes all COGS calculation issues:
-- 1. Removes (Bulk) suffix from item names
-- 2. Ensures rice records have proper CostPerKg
-- 3. Updates any missing cost data
-- ============================================

USE ricemill_db;

-- Step 1: Remove "(Bulk)" suffix from item names
UPDATE item
SET Name = TRIM(REPLACE(Name, ' (Bulk)', ''))
WHERE Name LIKE '% (Bulk)';

-- Step 2: Ensure all milled rice has CostPerKg calculated
-- Update rice records that are milled but missing cost data
UPDATE rice r
JOIN milling m ON r.PalayBatchID = m.PalayID
JOIN palay p ON m.PalayID = p.ID
SET r.CostPerKg = (m.InputWeight * p.Price) / GREATEST(m.OutputWeight, 1),
    r.InputWeight = m.InputWeight,
    r.OutputWeight = m.OutputWeight
WHERE r.Source = 'Milled' 
  AND (r.CostPerKg IS NULL OR r.CostPerKg = 0)
  AND m.OutputWeight > 0
  AND p.Price > 0;

-- Step 3: Show matching statistics
SELECT 
    'COGS Matching Status' as Report,
    (SELECT COUNT(*) FROM item) as TotalSalesItems,
    (SELECT COUNT(*) FROM rice WHERE Source = 'Milled' AND CostPerKg > 0) as RiceWithCost,
    (SELECT COUNT(DISTINCT i.ID) 
     FROM item i
     JOIN rice r ON i.Name LIKE CONCAT('%', r.RiceSackName, '%')
     WHERE r.Source = 'Milled' AND r.CostPerKg > 0) as MatchedItems,
    (SELECT COUNT(DISTINCT i.ID) 
     FROM item i
     LEFT JOIN rice r ON i.Name LIKE CONCAT('%', r.RiceSackName, '%') AND r.Source = 'Milled' AND r.CostPerKg > 0
     WHERE r.ID IS NULL) as UnmatchedItems;

-- Step 4: Show sample of matched items
SELECT 
    'Sample Matched Items' as Report,
    i.Name as ItemName,
    r.RiceSackName as RiceName,
    i.Quantity as ItemQty,
    r.CostPerKg as RiceCostPerKg,
    (i.Quantity * r.Weight * r.CostPerKg) as CalculatedCOGS
FROM item i
JOIN rice r ON i.Name LIKE CONCAT('%', r.RiceSackName, '%')
WHERE r.Source = 'Milled' AND r.CostPerKg > 0
LIMIT 10;

-- Step 5: Show unmatched items (if any)
SELECT 
    'Unmatched Items (Need Attention)' as Report,
    i.Name as ItemName,
    COUNT(*) as Count
FROM item i
LEFT JOIN rice r ON i.Name LIKE CONCAT('%', r.RiceSackName, '%') AND r.Source = 'Milled' AND r.CostPerKg > 0
WHERE r.ID IS NULL
GROUP BY i.Name
ORDER BY Count DESC;

