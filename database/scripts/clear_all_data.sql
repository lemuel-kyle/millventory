-- ============================================
-- CLEAR ALL SEEDED DATA
-- ============================================
-- This will DELETE all data from:
-- - variants
-- - palay
-- - milling  
-- - rice
-- - customer
-- - item
-- ============================================
-- WARNING: This will delete all records!
-- ============================================

USE ricemill_db;

-- Clear sales data
DELETE FROM item;
DELETE FROM customer;

-- Clear milling data
DELETE FROM rice;
DELETE FROM milling;
DELETE FROM palay;

-- Clear variants
DELETE FROM variants;

-- Reset auto-increment counters (optional)
ALTER TABLE customer AUTO_INCREMENT = 1;
ALTER TABLE item AUTO_INCREMENT = 1;
ALTER TABLE palay AUTO_INCREMENT = 1;
ALTER TABLE milling AUTO_INCREMENT = 1;
ALTER TABLE rice AUTO_INCREMENT = 1;
ALTER TABLE variants AUTO_INCREMENT = 1;

-- Show confirmation
SELECT 'All seeded data has been cleared!' as Status;

