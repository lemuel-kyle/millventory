-- ============================================
-- CHECK IF PROCEDURE EXISTS
-- ============================================
-- Run this to verify the procedure was created
-- ============================================

USE ricemill_db;

-- Check if procedure exists
SELECT 
    ROUTINE_NAME,
    ROUTINE_TYPE,
    CREATED,
    LAST_ALTERED
FROM information_schema.ROUTINES
WHERE ROUTINE_SCHEMA = 'ricemill_db'
  AND ROUTINE_NAME = 'SeedSalesYear2025';

-- Check current data counts
SELECT 
    'customer' as TableName,
    COUNT(*) as RecordCount
FROM customer
UNION ALL
SELECT 
    'item' as TableName,
    COUNT(*) as RecordCount
FROM item
UNION ALL
SELECT 
    'variants' as TableName,
    COUNT(*) as RecordCount
FROM variants
UNION ALL
SELECT 
    'rice' as TableName,
    COUNT(*) as RecordCount
FROM rice;

