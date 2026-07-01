-- ============================================
-- FIX SALES COGS MATCHING
-- ============================================
-- This script fixes the sales data to properly match with rice inventory
-- for COGS calculations
-- ============================================

USE ricemill_db;

-- Step 1: Check current mismatches
SELECT 
    'Current Item Names' as CheckType,
    COUNT(DISTINCT Name) as UniqueNames,
    GROUP_CONCAT(DISTINCT Name ORDER BY Name SEPARATOR ', ') as ItemNames
FROM item
LIMIT 1;

SELECT 
    'Current Rice Names' as CheckType,
    COUNT(DISTINCT RiceSackName) as UniqueNames,
    GROUP_CONCAT(DISTINCT RiceSackName ORDER BY RiceSackName SEPARATOR ', ') as RiceNames
FROM rice
WHERE Source = 'Milled'
LIMIT 1;

-- Step 2: Remove "(Bulk)" suffix from item names to match rice names
-- This ensures "Dinorado (Bulk)" becomes "Dinorado" for matching
UPDATE item
SET Name = TRIM(REPLACE(Name, ' (Bulk)', ''))
WHERE Name LIKE '% (Bulk)';

-- Step 3: Verify the matching will work
SELECT 
    'Matching Test' as CheckType,
    COUNT(*) as MatchingItems,
    SUM(i.Price * i.Quantity) as TotalSalesValue
FROM item i
JOIN rice r ON i.Name LIKE CONCAT('%', r.RiceSackName, '%')
WHERE r.Source = 'Milled' AND r.CostPerKg > 0;

-- Step 4: Show summary
SELECT 
    'Fix Complete' as Status,
    (SELECT COUNT(*) FROM item) as TotalItems,
    (SELECT COUNT(*) FROM item i 
     JOIN rice r ON i.Name LIKE CONCAT('%', r.RiceSackName, '%')
     WHERE r.Source = 'Milled' AND r.CostPerKg > 0) as MatchedItems,
    (SELECT COUNT(*) FROM rice WHERE Source = 'Milled' AND CostPerKg > 0) as RiceWithCost
FROM DUAL;

