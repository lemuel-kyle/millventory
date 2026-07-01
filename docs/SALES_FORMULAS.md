# Sales Analytics Formulas - Quick Reference

## Summary Metrics

### Total Sales
```
Total Sales = SUM(Price) from item table
```
**Note:** Price in item table = Total price (Price × Quantity)

### Cost of Goods Sold (COGS)
**Uses FIFO (First-In, First-Out) - oldest inventory first**

**For Bulk Items (e.g., "Jasmine (Bulk)"):**
```
COGS = Quantity × CostPerKg
```
- Quantity = kg sold
- CostPerKg = from oldest rice batch matching the brand

**For Sack Items (e.g., "Jasmine | 25kg"):**
```
COGS = Quantity × Weight × CostPerKg
```
- Quantity = number of sacks sold
- Weight = kg per sack (from item name: "25kg" = 25)
- CostPerKg = from oldest rice batch matching brand + weight

**FIFO Matching:**
- Finds oldest rice batch (by Date, then ID)
- Matches by brand name and weight (if sack)
- Uses both 'Milled' and 'Purchased' sources

### Gross Profit
```
Gross Profit = Total Sales - Total COGS
```

### Profit Margin
```
Profit Margin % = (Gross Profit / Total Sales) × 100
```

## Brand Profitability (Variety Profitability)

**Only uses Milled rice (production profitability):**

### Total Sales (Milled Only)
```
Sales = SUM(Price) WHERE oldest matching inventory batch is 'Milled'
```

### COGS (Milled Only)
```
COGS = Same formula as above, but only matches rice WHERE Source = 'Milled'
```

### Gross Profit
```
Gross Profit = Total Sales (Milled) - COGS (Milled)
```

## Chart Data

### Sales Trend / Sales by Period
```
Sales = SUM(Price) grouped by time period (Daily/Monthly/Yearly)
```

### Profitability Analysis
```
Sales = SUM(Price) per period
COGS = SUM(COGS per item) per period
Gross Profit = Sales - COGS
```

### Top Selling Varieties (Pie Chart)
```
Sales = SUM(Price) grouped by brand name (combines all sack sizes and bulk)
```
- Groups by brand only (e.g., "Jasmine" combines "Jasmine | 25kg", "Jasmine | 50kg", "Jasmine (Bulk)")
- Shows top 10 brands
- "Other" category if sum > 1% of total

