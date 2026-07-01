-- Database Update Script for COGS (Cost of Goods Sold) Tracking
-- Run this script to add the necessary columns for inventory-based COGS calculation

USE ricemill_db;

-- Add COGS tracking columns to rice table
ALTER TABLE rice 
ADD COLUMN CostPerKg DECIMAL(10,2) DEFAULT 0.00 COMMENT 'Cost per kg of rice produced (for COGS calculation)',
ADD COLUMN PalayBatchID INT DEFAULT NULL COMMENT 'Reference to palay batch used in milling',
ADD COLUMN InputWeight DECIMAL(10,2) DEFAULT 0.00 COMMENT 'Input weight from palay (for COGS calculation)',
ADD COLUMN OutputWeight DECIMAL(10,2) DEFAULT 0.00 COMMENT 'Output weight of rice produced (for COGS calculation)';

-- Add index for better performance on COGS queries
CREATE INDEX idx_rice_cost_tracking ON rice (CostPerKg, PalayBatchID, Source);

-- Update existing milled rice records with estimated costs (optional)
-- This will help with historical data analysis
UPDATE rice r
JOIN milling m ON r.Date = m.Date AND r.RiceSackName = m.RiceSackName
JOIN palay p ON m.PalayID = p.ID
SET r.CostPerKg = (m.InputWeight * p.Price) / m.OutputWeight,
    r.PalayBatchID = m.PalayID,
    r.InputWeight = m.InputWeight,
    r.OutputWeight = m.OutputWeight
WHERE r.Source = 'Milled' 
  AND r.CostPerKg = 0 
  AND m.OutputWeight > 0 
  AND p.Price > 0;

-- Show the updated structure
DESCRIBE rice;

-- Show sample COGS data
SELECT 
    r.ID,
    r.Date,
    r.Variant,
    r.RiceSackName,
    r.Weight,
    r.Quantity,
    r.CostPerKg,
    r.PalayBatchID,
    r.InputWeight,
    r.OutputWeight,
    (r.Quantity * r.Weight * r.CostPerKg) as TotalCost
FROM rice r
WHERE r.Source = 'Milled' AND r.CostPerKg > 0
ORDER BY r.Date DESC
LIMIT 10;
