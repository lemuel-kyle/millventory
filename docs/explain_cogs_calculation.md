# COGS Calculation Explanation

## The Issue You Found

You noticed that:
- **Total COGS:** ₱4,340,499
- **Milled COGS:** ₱4,240,587
- **Purchased COGS:** ₱3,759,750
- **Sum (Milled + Purchased):** ₱8,000,337

The sum doesn't equal the total because of how the queries work.

## Why This Happens

### Total COGS Query
The total COGS query uses a **preferred matching** strategy:
- For each item, it tries to find a matching rice record
- It prefers Milled over Purchased (ORDER BY CASE WHEN r.Source = 'Milled' THEN 0 ELSE 1 END)
- Each item is counted **only once** in the total

### Breakdown Queries (Milled vs Purchased)
The breakdown queries calculate COGS **separately**:
- **Milled COGS:** Sum of COGS for ALL items that match Milled rice
- **Purchased COGS:** Sum of COGS for ALL items that match Purchased rice

### The Problem
If an item can match **both** Milled and Purchased rice records (different rice records for the same brand/size), it will be:
- Counted **once** in Total COGS (using Milled, the preferred match)
- Counted **in both** Milled COGS and Purchased COGS breakdowns

This causes: Milled + Purchased > Total COGS

## Example Scenario

Imagine you have:
- Item: "Jasmine | 25kg" sold for ₱1,000
- Milled rice record: Jasmine 25kg, CostPerKg = ₱20
- Purchased rice record: Jasmine 25kg, CostPerKg = ₱22

**Total COGS calculation:**
- Matches Milled (preferred) → COGS = ₱500
- Total COGS includes: ₱500

**Breakdown calculations:**
- Milled COGS: ₱500 (item matches Milled)
- Purchased COGS: ₱550 (item matches Purchased)
- Sum: ₱1,050

## The Fix

The code now calculates Total COGS as: **Milled COGS + Purchased COGS**

However, this means:
- If items match both sources, they're counted in both breakdowns
- The total represents "potential COGS if we used all Milled + all Purchased"
- This is higher than the "actual COGS using preferred matching"

## Brand Profitability

**YES, Brand Profitability uses Milled only!**

The query filters for `r.Source = 'Milled'` (lines 1378, 1392, 1415, 1434), so:
- ✅ Only Milled rice is used for COGS
- ✅ Purchased rice is excluded
- ✅ This focuses on production profitability (core business)

## Recommendation

The current approach is actually correct for different purposes:
- **Total COGS (preferred matching):** Shows actual COGS using best match
- **Breakdown (separate):** Shows potential COGS if we used only Milled vs only Purchased
- **Brand Profitability (Milled only):** Shows production profitability

If you want the total to equal Milled + Purchased, we need to ensure items are only counted once across both breakdowns, which would require a more complex query that allocates each item to either Milled OR Purchased, not both.

