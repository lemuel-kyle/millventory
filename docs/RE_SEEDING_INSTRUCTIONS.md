# Re-Seeding Instructions - Fix Mismatched Sales

## Problem Identified
The verification query shows many sales for items that don't exist in inventory:
- **Jasmine | 50.00kg** - P107,800 in sales (but only 25kg was milled)
- **Premium Rice | 50.00kg** - Sales but no inventory
- **Sinandomeng | 50.00kg** - Sales but no inventory
- **Malagkit | 50.00kg** - Sales but no inventory
- **Rc 216 | 50.00kg** - Sales but no inventory
- **Standard Rice | 50.00kg** - Sales but no inventory
- **Dinorado | 50.00kg** - Sales but no inventory
- **Rc 222 | 25.00kg** - Sales but no inventory (only 50kg was milled)
- **IR 64 | 25.00kg** - Sales but no inventory (only 50kg was milled)

## Solution Steps

### Option 1: Clean Up and Re-Seed (Recommended)

1. **Clean up mismatched sales:**
   ```sql
   -- Run: fix_mismatched_sales.sql
   ```
   This will:
   - Delete all sales for items without inventory
   - Update customer totals
   - Remove customers with no items

2. **Re-seed sales with fixed procedure:**
   ```sql
   -- Run: 2_seed_sales_2025_FIXED_V2.sql
   ```
   This will:
   - Only create sales for items that exist in inventory
   - Use actual sack sizes from the rice table
   - Validate bulk inventory before creating bulk sales

### Option 2: Complete Clean Slate (If you want fresh data)

1. **Clear all data:**
   ```sql
   -- Run: clear_all_data.sql
   ```

2. **Seed variants (prices):**
   ```sql
   -- Run: 1_seed_variants.sql
   ```

3. **Seed milling (inventory):**
   ```sql
   -- Run: SeedMillingYear2025 procedure
   ```

4. **Seed sales (with fixed procedure):**
   ```sql
   -- Run: 2_seed_sales_2025_FIXED_V2.sql
   ```

## Expected Results After Fix

After running the fixed sales seeding procedure, you should see:
- ✅ No more "Jasmine | 50.00kg" sales (only 25kg exists)
- ✅ No more "Rc 222 | 25.00kg" sales (only 50kg exists)
- ✅ No more "IR 64 | 25.00kg" sales (only 50kg exists)
- ✅ All sales match actual inventory
- ✅ COGS calculations will be accurate
- ✅ Analytics will show correct data

## Verification

After re-seeding, run:
```sql
-- Run: verify_inventory_vs_sales.sql
```

The "Mismatched Sales (No Inventory)" section should be empty or show 0 rows.

## Notes

- The fixed procedure checks inventory before creating each sale
- It randomly selects from available sack sizes (not random sizes)
- It validates bulk inventory before creating bulk sales
- It limits quantities to not exceed available inventory
- If no inventory is found after 10 attempts, it skips that item

