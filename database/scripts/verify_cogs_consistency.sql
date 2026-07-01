-- ============================================
-- VERIFY COGS CONSISTENCY ACROSS REPORTS
-- ============================================
-- This query helps verify that all reports show the same COGS values
-- ============================================

USE ricemill_db;

-- 1. Dashboard Summary (GetSummaryDataYTD) - Should match this
SELECT 
    'Dashboard Summary (FIFO)' AS Report,
    SUM(i.Price) as TotalSales,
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
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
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
                        STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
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
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                    LIMIT 1
                ), 0)
        END
    ) as TotalCOGS,
    SUM(i.Price) - SUM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN 
                i.Quantity * COALESCE((
                    SELECT r.CostPerKg 
                    FROM rice r 
                    WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                      AND r.CostPerKg > 0
                      AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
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
                        STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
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
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                    LIMIT 1
                ), 0)
        END
    ) as GrossProfit
FROM item i
WHERE i.Date IS NOT NULL 
  AND i.Date != ''
  AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
  );

-- 2. COGS Status Report (yearlyBreakdownQuery) - Should match this
SELECT 
    'COGS Status Report (FIFO)' AS Report,
    SUM(i.Price) as TotalSales,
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
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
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
                        STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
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
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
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
  );

-- 3. Brand Profitability (Milled only) - Should match this
-- Only counts sales where the oldest matching batch (FIFO) is Milled
SELECT 
    'Brand Profitability (Milled Only)' AS Report,
    SUM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN 
                CASE WHEN (
                    SELECT r.Source 
                    FROM rice r 
                    WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                      AND r.CostPerKg > 0
                      AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                    LIMIT 1
                ) = 'Milled' THEN i.Price ELSE 0 END
            WHEN i.Name LIKE '%|%' THEN
                CASE WHEN (
                    SELECT r.Source 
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
                        STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                    LIMIT 1
                ) = 'Milled' THEN i.Price ELSE 0 END
            ELSE 
                CASE WHEN (
                    SELECT r.Source 
                    FROM rice r 
                    WHERE r.RiceSackName = i.Name
                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                      AND r.CostPerKg > 0
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                    LIMIT 1
                ) = 'Milled' THEN i.Price ELSE 0 END
        END
    ) as TotalSales,
    SUM(
        CASE 
            WHEN i.Name LIKE '%(Bulk)%' THEN 
                -- Only count if oldest batch is Milled
                CASE WHEN (
                    SELECT r.Source 
                    FROM rice r 
                    WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                      AND r.CostPerKg > 0
                      AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                    LIMIT 1
                ) = 'Milled' THEN
                    i.Quantity * COALESCE((
                        SELECT r.CostPerKg 
                        FROM rice r 
                        WHERE r.RiceSackName = TRIM(REPLACE(i.Name, ' (Bulk)', ''))
                          AND r.Source = 'Milled'
                          AND r.CostPerKg > 0
                          AND (r.LooseRiceKg > 0 OR r.Weight = 0)
                        ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                        LIMIT 1
                    ), 0)
                ELSE 0
                END
            WHEN i.Name LIKE '%|%' THEN
                -- Only count if oldest batch is Milled
                CASE WHEN (
                    SELECT r.Source 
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
                        STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                    LIMIT 1
                ) = 'Milled' THEN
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
                            STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                        LIMIT 1
                    ), 0)
                ELSE 0
                END
            ELSE 
                -- Only count if oldest batch is Milled
                CASE WHEN (
                    SELECT r.Source 
                    FROM rice r 
                    WHERE r.RiceSackName = i.Name
                      AND (r.Source = 'Milled' OR r.Source = 'Purchased')
                      AND r.CostPerKg > 0
                    ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                    LIMIT 1
                ) = 'Milled' THEN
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
                        ORDER BY STR_TO_DATE(r.Date, '%Y-%m-%d') ASC, r.ID ASC
                        LIMIT 1
                    ), 0)
                ELSE 0
                END
        END
    ) as TotalCOGS
FROM item i
WHERE i.Date IS NOT NULL 
  AND i.Date != ''
  AND (
    (i.Date REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' AND YEAR(STR_TO_DATE(i.Date, '%Y-%m-%d')) = 2025)
    OR
    (STR_TO_DATE(i.Date, '%M %d %Y') IS NOT NULL AND YEAR(STR_TO_DATE(i.Date, '%M %d %Y')) = 2025)
  );

