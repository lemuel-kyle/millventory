-- ============================================
-- FIX EXISTING SALES DATA
-- ============================================
-- This fixes the Price column in item table
-- The Price column should contain TOTAL price (Price * Quantity)
-- but it currently has unit price
-- ============================================
-- WARNING: This will update existing data!
-- ============================================

USE ricemill_db;

-- Fix: Update item.Price to be total price (Price * Quantity)
-- Since Price currently has unit price, we need to multiply by Quantity
UPDATE item
SET Price = Price * Quantity
WHERE Price > 0 AND Quantity > 0;

-- Verify the fix
SELECT 
    'Fix Verification' as Status,
    COUNT(*) as TotalItems,
    SUM(Price) as TotalItemPrices,
    SUM(Price) as ShouldMatchCustomerTotal
FROM item;

-- Show sample of fixed data
SELECT 
    ID,
    Date,
    Customer_ID,
    Name,
    Price as TotalPrice,
    Quantity,
    ROUND(Price / Quantity, 2) as UnitPrice
FROM item
LIMIT 10;

