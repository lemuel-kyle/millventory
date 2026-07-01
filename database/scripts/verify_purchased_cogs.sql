-- ============================================
-- VERIFY PURCHASED COGS CALCULATION
-- ============================================
-- This query helps identify:
-- 1. Do we have purchased rice in inventory?
-- 2. Are there sales that should match purchased rice?
-- 3. Why is Purchased COGS showing as 0?
-- ============================================

USE ricemill_db;

-- 1. Check if we have purchased rice in inventory
SELECT 
    'Purchased Rice Inventory' AS Report,
    RiceSackName AS Brand,
    CASE 
        WHEN Weight = 0 OR Weight IS NULL THEN 'Bulk'
        ELSE CONCAT(Weight, 'kg')
    END AS Format,
    SUM(Quantity) AS TotalSacks,
    SUM(LooseRiceKg) AS TotalBulkKg,
    COUNT(*) AS RecordCount
FROM rice
WHERE Source = 'Purchased'
  AND (Quantity > 0 OR LooseRiceKg > 0)
GROUP BY RiceSackName, Weight
ORDER BY RiceSackName, Weight;

-- 2. Check sales items that might match purchased rice
SELECT 
    'Sales Items That Could Match Purchased' AS Report,
    i.Name AS ItemName,
    COUNT(*) AS SaleCount,
    SUM(i.Quantity) AS TotalQuantity,
    SUM(i.Price) AS TotalSales,
    -- Check if Milled match exists
    CASE WHEN EXISTS (
        SELECT 1 FROM rice r 
        WHERE (
            (i.Name LIKE '%(Bulk)%' AND r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', '')) AND (r.LooseRiceKg > 0 OR r.Weight = 0))
            OR
            (i.Name LIKE '%|%' AND (
                r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
            ) AND r.Weight > 0)
            OR
            (r.RiceSackName = i.Name AND r.Weight > 0)
        )
        AND r.Source = 'Milled'
        AND r.CostPerKg > 0
        LIMIT 1
    ) THEN 'Has Milled Match' ELSE 'No Milled Match' END AS MilledStatus,
    -- Check if Purchased match exists
    CASE WHEN EXISTS (
        SELECT 1 FROM rice r 
        WHERE (
            (i.Name LIKE '%(Bulk)%' AND r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', '')) AND (r.LooseRiceKg > 0 OR r.Weight = 0))
            OR
            (i.Name LIKE '%|%' AND (
                r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
            ) AND r.Weight > 0)
            OR
            (r.RiceSackName = i.Name AND r.Weight > 0)
        )
        AND r.Source = 'Purchased'
        AND r.CostPerKg > 0
        LIMIT 1
    ) THEN 'Has Purchased Match' ELSE 'No Purchased Match' END AS PurchasedStatus
FROM item i
WHERE i.Date IS NOT NULL 
  AND i.Date != ''
  AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
  )
GROUP BY i.Name
HAVING PurchasedStatus = 'Has Purchased Match'
ORDER BY TotalSales DESC;

-- 3. Calculate Purchased COGS manually (items with Purchased match but NO Milled match)
SELECT 
    'Purchased COGS Calculation' AS Report,
    SUM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN 
                -- Only if no Milled match exists
                CASE WHEN NOT EXISTS (
                    SELECT 1 FROM rice r 
                    WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                      AND r.Source = 'Milled'
                      AND r.CostPerKg > 0
                      AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                    LIMIT 1
                ) THEN
                    i.Quantity * COALESCE((
                        SELECT r.CostPerKg 
                        FROM rice r 
                        WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                          AND r.Source = 'Purchased'
                          AND r.CostPerKg > 0
                          AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                        ORDER BY r.Date DESC
                        LIMIT 1
                    ), 0)
                ELSE 0 END
            WHEN i.Name LIKE '%|%' THEN
                -- Only if no Milled match exists
                CASE WHEN NOT EXISTS (
                    SELECT 1 FROM rice r 
                    WHERE (
                        r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                        OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                    )
                      AND (
                        ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                        OR r.Weight > 0
                      )
                      AND r.Source = 'Milled'
                      AND r.CostPerKg > 0
                      AND r.Weight > 0
                    LIMIT 1
                ) THEN
                    i.Quantity * CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2)) * COALESCE((
                        SELECT r.CostPerKg 
                        FROM rice r 
                        WHERE (
                            r.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
                            OR r.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
                        )
                          AND (
                            ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01
                            OR r.Weight > 0
                          )
                          AND r.Source = 'Purchased'
                          AND r.CostPerKg > 0
                          AND r.Weight > 0
                        ORDER BY 
                            CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                            r.Date DESC
                        LIMIT 1
                    ), 0)
                ELSE 0 END
            ELSE 
                -- Only if no Milled match exists
                CASE WHEN NOT EXISTS (
                    SELECT 1 FROM rice r 
                    WHERE r.RiceSackName = i.Name
                      AND r.Source = 'Milled'
                      AND r.CostPerKg > 0
                    LIMIT 1
                ) THEN
                    i.Quantity * COALESCE((
                        SELECT 
                            CASE 
                                WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                                ELSE r.CostPerKg
                            END
                        FROM rice r 
                        WHERE r.RiceSackName = i.Name
                          AND r.Source = 'Purchased'
                          AND r.CostPerKg > 0
                        ORDER BY r.Date DESC
                        LIMIT 1
                    ), 0)
                ELSE 0 END
        END
    ) as PurchasedCOGS
FROM item i
WHERE i.Date IS NOT NULL 
  AND i.Date != ''
  AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
  );

-- 4. Show items that have BOTH Milled and Purchased matches (these should use Milled)
SELECT 
    'Items With Both Milled and Purchased Matches' AS Report,
    i.Name AS ItemName,
    COUNT(*) AS SaleCount,
    SUM(i.Price) AS TotalSales,
    'Will use Milled COGS (preferred)' AS Note
FROM item i
WHERE i.Date IS NOT NULL 
  AND i.Date != ''
  AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
  )
  AND EXISTS (
    SELECT 1 FROM rice r1 
    WHERE (
        (i.Name LIKE '%(Bulk)%' AND r1.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', '')) AND (r1.LooseRiceKg > 0 OR r1.Weight = 0))
        OR
        (i.Name LIKE '%|%' AND (
            r1.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
            OR r1.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
        ) AND r1.Weight > 0)
        OR
        (r1.RiceSackName = i.Name AND r1.Weight > 0)
    )
    AND r1.Source = 'Milled'
    AND r1.CostPerKg > 0
    LIMIT 1
  )
  AND EXISTS (
    SELECT 1 FROM rice r2 
    WHERE (
        (i.Name LIKE '%(Bulk)%' AND r2.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', '')) AND (r2.LooseRiceKg > 0 OR r2.Weight = 0))
        OR
        (i.Name LIKE '%|%' AND (
            r2.RiceSackName = TRIM(SUBSTRING_INDEX(i.Name, '|', 1))
            OR r2.RiceSackName = TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', 1), ' ', ''))
        ) AND r2.Weight > 0)
        OR
        (r2.RiceSackName = i.Name AND r2.Weight > 0)
    )
    AND r2.Source = 'Purchased'
    AND r2.CostPerKg > 0
    LIMIT 1
  )
GROUP BY i.Name
ORDER BY TotalSales DESC;

