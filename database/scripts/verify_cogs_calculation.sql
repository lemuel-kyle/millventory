-- Diagnostic query to verify COGS calculations
-- This helps identify why total COGS might not match breakdown

USE ricemill_db;

-- 1. Check total COGS from yearly breakdown query (both Milled and Purchased)
SELECT 
    'Total COGS (Both Sources)' AS Report,
    COALESCE(
        CASE WHEN i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' 
            THEN YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d'))
            ELSE NULL END,
        YEAR(STR_TO_DATE(i.Date, '%M %d %Y'))
    ) as Year,
    SUM(i.Price) as YearlySales,
    SUM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN 
                i.Quantity * COALESCE((
                    SELECT r.CostPerKg 
                    FROM rice r 
                    WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                      AND r.CostPerKg > 0
                      AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                    ORDER BY CASE WHEN r.Source = 'Milled' THEN 0 ELSE 1 END, r.Date DESC
                    LIMIT 1
                ), 0)
            WHEN i.Name LIKE '%|%' THEN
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
                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                      AND r.CostPerKg > 0
                      AND r.Weight > 0
                    ORDER BY 
                        CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                        CASE WHEN r.Source = 'Milled' THEN 0 ELSE 1 END,
                        r.Date DESC
                    LIMIT 1
                ), 0)
            ELSE 
                i.Quantity * COALESCE((
                    SELECT 
                        CASE 
                            WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                            ELSE r.CostPerKg
                        END
                    FROM rice r 
                    WHERE r.RiceSackName = i.Name
                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                      AND r.CostPerKg > 0
                    ORDER BY CASE WHEN r.Source = 'Milled' THEN 0 ELSE 1 END, r.Date DESC
                    LIMIT 1
                ), 0)
        END
    ) as TotalCOGS
FROM item i
WHERE i.Date IS NOT NULL 
  AND i.Date != ''
  AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
  )
GROUP BY Year;

-- 2. Check Milled COGS breakdown
SELECT 
    'Milled COGS Only' AS Report,
    SUM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN 
                i.Quantity * COALESCE((
                    SELECT r.CostPerKg 
                    FROM rice r 
                    WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                      AND r.Source = 'Milled'
                      AND r.CostPerKg > 0
                      AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                    ORDER BY r.Date DESC
                    LIMIT 1
                ), 0)
            WHEN i.Name LIKE '%|%' THEN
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
                      AND r.Source = 'Milled'
                      AND r.CostPerKg > 0
                      AND r.Weight > 0
                    ORDER BY 
                        CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                        r.Date DESC
                    LIMIT 1
                ), 0)
            ELSE 
                i.Quantity * COALESCE((
                    SELECT 
                        CASE 
                            WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                            ELSE r.CostPerKg
                        END
                    FROM rice r 
                    WHERE r.RiceSackName = i.Name
                      AND r.Source = 'Milled'
                      AND r.CostPerKg > 0
                    ORDER BY r.Date DESC
                    LIMIT 1
                ), 0)
        END
    ) as MilledCOGS
FROM item i
WHERE i.Date IS NOT NULL 
  AND i.Date != ''
  AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
  );

-- 3. Check Purchased COGS breakdown
SELECT 
    'Purchased COGS Only' AS Report,
    SUM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN 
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
            WHEN i.Name LIKE '%|%' THEN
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
            ELSE 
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

-- 4. Check brand profitability (Milled only) - should match what's shown in modal
SELECT 
    TRIM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN REPLACE(i.Name, ' (Bulk)', '')
            WHEN i.Name LIKE '%|%' THEN SUBSTRING_INDEX(i.Name, '|', 1)
            ELSE i.Name
        END
    ) as BrandName,
    SUM(i.Price) as TotalSales,
    SUM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN 
                i.Quantity * COALESCE((
                    SELECT r.CostPerKg 
                    FROM rice r 
                    WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                      AND r.Source = 'Milled'
                      AND r.CostPerKg > 0
                      AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                    ORDER BY r.Date DESC
                    LIMIT 1
                ), 0)
            WHEN i.Name LIKE '%|%' THEN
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
                      AND r.Source = 'Milled'
                      AND r.CostPerKg > 0
                      AND r.Weight > 0
                    ORDER BY 
                        CASE WHEN ABS(r.Weight - CAST(TRIM(REPLACE(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', ''), ' ', '')) AS DECIMAL(5,2))) < 0.01 THEN 0 ELSE 1 END,
                        r.Date DESC
                    LIMIT 1
                ), 0)
            ELSE 
                i.Quantity * COALESCE((
                    SELECT 
                        CASE 
                            WHEN r.Weight > 0 THEN r.Weight * r.CostPerKg
                            ELSE r.CostPerKg
                        END
                    FROM rice r 
                    WHERE r.RiceSackName = i.Name
                      AND r.Source = 'Milled'
                      AND r.CostPerKg > 0
                    ORDER BY r.Date DESC
                    LIMIT 1
                ), 0)
        END
    ) as TotalCOGS
FROM item i
WHERE i.Date IS NOT NULL 
  AND i.Date != ''
  AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
  )
GROUP BY BrandName
HAVING SUM(i.Price) > 0
ORDER BY SUM(i.Price) DESC;

-- 5. Check if items are matching to Milled vs Purchased
SELECT 
    'Item Source Matching' AS Report,
    COUNT(*) as TotalItems,
    SUM(CASE WHEN hasMilled = 1 THEN 1 ELSE 0 END) as ItemsWithMilledMatch,
    SUM(CASE WHEN hasPurchased = 1 THEN 1 ELSE 0 END) as ItemsWithPurchasedMatch,
    SUM(CASE WHEN hasMilled = 1 AND hasPurchased = 1 THEN 1 ELSE 0 END) as ItemsWithBothMatches
FROM (
    SELECT 
        i.ID,
        i.Name,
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
        ) THEN 1 ELSE 0 END as hasMilled,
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
        ) THEN 1 ELSE 0 END as hasPurchased
    FROM item i
    WHERE i.Date IS NOT NULL 
      AND i.Date != ''
      AND (
        (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
        OR
        (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
      )
) as itemMatches;

