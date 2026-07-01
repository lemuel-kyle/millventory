# COGS Accuracy Explanation: Milled vs Purchased

## The Current Issue

### Why We Prefer Milled Over Purchased

The system prefers **Milled** over **Purchased** for COGS calculation because:
1. **Business Focus**: Rice mills are primarily production businesses - they mill palay into rice
2. **Profitability Analysis**: Using Milled COGS shows production profitability (core business)
3. **Cost Structure**: Milled COGS = Palay cost + Milling costs (production cost)
4. **Purchased COGS** = Purchase price (reselling cost, different business model)

### The Accuracy Problem

**YES, this can make COGS inaccurate!** Here's why:

#### Scenario Example:
1. You have:
   - **Milled rice**: Jasmine 25kg, CostPerKg = ₱20 (milled on Jan 1)
   - **Purchased rice**: Jasmine 25kg, CostPerKg = ₱22 (purchased on Dec 1 - older!)

2. You sell: "Jasmine | 25kg" (10 sacks)

3. **What Actually Happens (FIFO):**
   - System deducts from **Purchased** rice first (it's older - Dec 1)
   - Actual COGS = 10 × 25kg × ₱22 = ₱5,500

4. **What COGS Calculation Does:**
   - Finds both Milled and Purchased matches
   - **Prefers Milled** (ignores that Purchased was actually sold)
   - Calculates COGS = 10 × 25kg × ₱20 = ₱5,000
   - **Inaccurate!** Off by ₱500

### Root Cause

The system doesn't track **which specific batch was sold**:
- POS deducts inventory using FIFO (correct)
- But `item` table only stores: `Name`, `Quantity`, `Price`, `Date`
- No link to the actual `rice.ID` that was deducted
- COGS calculation has to "guess" by matching item name to rice records

## Solutions

### Option 1: Track Batch ID in Sales (RECOMMENDED - Most Accurate)

**Add `RiceBatchID` to `item` table:**
```sql
ALTER TABLE item ADD COLUMN RiceBatchID INT NULL;
ALTER TABLE item ADD FOREIGN KEY (RiceBatchID) REFERENCES rice(ID);
```

**Benefits:**
- ✅ 100% accurate COGS (uses exact batch that was sold)
- ✅ Works with FIFO correctly
- ✅ Can track which batches were sold
- ✅ Handles Milled vs Purchased automatically

**Changes Needed:**
1. Modify POS to store `RiceBatchID` when creating items
2. Update COGS queries to use `RiceBatchID` instead of matching
3. Update seeding to randomly assign batch IDs

### Option 2: Use Source from Deducted Batch (Moderate Accuracy)

**Track which batches were deducted:**
- When deducting inventory, store the batch IDs that were used
- Link them to the sale
- Use those batch IDs for COGS

**Benefits:**
- ✅ More accurate than current method
- ✅ Still uses FIFO correctly
- ⚠️ Requires tracking deduction history

### Option 3: Keep Current Method (Simplest - Less Accurate)

**Accept the inaccuracy:**
- Prefer Milled for production profitability analysis
- Accept that COGS might be slightly off if Purchased rice was sold
- Document this limitation

**When it's acceptable:**
- If you rarely purchase rice (mostly mill)
- If Milled and Purchased costs are similar
- If you prioritize production profitability over exact COGS

## Recommendation

**For a rice mill business, I recommend Option 1** because:
1. **Accuracy matters** for financial reporting
2. **FIFO requires** knowing which batch was sold
3. **Future-proof** for more complex inventory tracking
4. **Standard practice** in inventory management systems

However, if you want a **quick fix** that's better than current:
- Use the **Source** of the oldest matching batch (FIFO)
- Instead of always preferring Milled

Would you like me to implement Option 1 (track batch ID) or the quick fix (use oldest batch source)?

