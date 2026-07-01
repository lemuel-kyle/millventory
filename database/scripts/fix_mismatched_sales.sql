-- ============================================
-- FIX MISMATCHED SALES
-- ============================================
-- This script removes sales for items that don't exist in inventory
-- Run this BEFORE re-seeding sales with the fixed procedure
-- ============================================

USE ricemill_db;

-- Step 1: Delete items that don't have matching inventory
DELETE i FROM item i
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
    -- Match sack items (exact weight match)
    (i.Name LIKE '%|%' AND r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) 
     AND ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01)
)
WHERE r.RiceSackName IS NULL;

-- Step 2: Update customer totals to reflect remaining items
UPDATE customer c
SET c.TotalPrice = (
    SELECT COALESCE(SUM(i.Price), 0)
    FROM item i
    WHERE i.Customer_ID = c.ID
)
WHERE c.ID IN (
    SELECT DISTINCT Customer_ID FROM item
);

-- Step 3: Delete customers with no items
DELETE FROM customer
WHERE ID NOT IN (SELECT DISTINCT Customer_ID FROM item WHERE Customer_ID IS NOT NULL);

-- Step 4: Show summary of what was removed
SELECT 
    'Cleanup Summary' AS Report,
    COUNT(*) AS RemainingItems,
    COUNT(DISTINCT Customer_ID) AS RemainingCustomers,
    SUM(Price) AS RemainingSalesValue
FROM item;

-- Step 5: Show what was removed (for reference)
-- Note: This won't show anything since we already deleted them, but it's here for documentation
SELECT 
    'Items Removed' AS Report,
    'All items without matching inventory have been deleted' AS Message;

