-- ============================================
-- DEBUG ITEM-RICE MATCHING
-- ============================================
-- This helps identify why items aren't matching rice records
-- ============================================

USE ricemill_db;

-- 1. Show sample items with extracted values
SELECT 
    i.ID,
    i.Name as ItemName,
    -- Extract brand name
    TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) as ExtractedBrand,
    -- Extract weight
    TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) as ExtractedWeightStr,
    CAST(TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) AS DECIMAL(5,2)) as ExtractedWeightDecimal,
    i.Price,
    i.Quantity
FROM item i
WHERE i.Name LIKE '%|%'
LIMIT 10;

-- 2. Show rice records with their Weight values
SELECT 
    r.ID,
    r.RiceSackName,
    r.Variant,
    r.Weight,
    r.Source,
    r.CostPerKg,
    r.Date,
    COUNT(*) as RecordCount
FROM rice r
WHERE r.Source IN ('Milled', 'Purchased') AND r.CostPerKg > 0
GROUP BY r.RiceSackName, r.Weight, r.Source
ORDER BY r.RiceSackName, r.Weight
LIMIT 20;

-- 3. Try to match items to rice (showing why they don't match)
SELECT 
    i.Name as ItemName,
    TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) as ItemBrand,
    CAST(TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) AS DECIMAL(5,2)) as ItemWeight,
    r.RiceSackName as RiceBrand,
    r.Weight as RiceWeight,
    CASE 
        WHEN TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) = r.RiceSackName THEN 'Brand Match'
        ELSE 'Brand Mismatch'
    END as BrandMatch,
    CASE 
        WHEN CAST(TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) AS DECIMAL(5,2)) = r.Weight THEN 'Weight Match'
        WHEN ABS(CAST(TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) AS DECIMAL(5,2)) - r.Weight) < 0.01 THEN 'Weight Close Match'
        ELSE 'Weight Mismatch'
    END as WeightMatch
FROM item i
LEFT JOIN rice r ON (
    TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) = r.RiceSackName
    AND CAST(TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) AS DECIMAL(5,2)) = r.Weight
    AND r.Source IN ('Milled', 'Purchased')
    AND r.CostPerKg > 0
)
WHERE i.Name LIKE '%|%'
LIMIT 20;

-- 4. Check for weight precision issues
SELECT 
    'Weight Comparison' as CheckType,
    r.Weight as RiceWeight,
    CAST(TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) AS DECIMAL(5,2)) as ItemWeight,
    ABS(r.Weight - CAST(TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) AS DECIMAL(5,2))) as WeightDifference
FROM item i
CROSS JOIN rice r
WHERE i.Name LIKE '%|%'
  AND TRIM(SUBSTRING_INDEX(i.Name, '|', 1)) = r.RiceSackName
  AND r.Source IN ('Milled', 'Purchased')
  AND r.CostPerKg > 0
  AND ABS(r.Weight - CAST(TRIM(REPLACE(SUBSTRING_INDEX(i.Name, '|', -1), 'kg', '')) AS DECIMAL(5,2))) < 1.0
LIMIT 10;

