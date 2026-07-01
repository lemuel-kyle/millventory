# Dashboard Formulas - Quick Reference

## Key Performance Indicators

### 1. Total Palay Milled (This Year)
```
Total = SUM(InputWeight) from milling table WHERE YEAR = current year
```

### 2. Rice Produced (This Year)
```
Total = SUM(Weight × Quantity) from rice table WHERE Source = 'Milled' AND YEAR = current year
```

### 3. Average Milling Loss (This Month)
```
Loss % = (SUM(Loss) / SUM(InputWeight)) × 100
```

**How Loss is calculated:**
```
Loss = InputWeight - OutputWeight
```
- **InputWeight:** Palay weight going into the mill (kg)
- **OutputWeight:** Rice weight produced (kg)
- **Loss:** Weight lost during milling (husk, bran, broken grains, etc.)

**Note:** Uses totals, not average of daily percentages

**Example (Why we use totals, not average percentages):**

**Data for December:**
- Day 1: 1,000 kg input, 650 kg output → 350 kg loss → 35%
- Day 2: 5,000 kg input, 3,000 kg output → 2,000 kg loss → 40%
- Day 3: 2,000 kg input, 1,400 kg output → 600 kg loss → 30%

**❌ WRONG (Averaging percentages):**
```
(35% + 40% + 30%) / 3 = 35%
```

**✅ CORRECT (Using totals):**
```
Total Loss = 350 + 2,000 + 600 = 2,950 kg
Total Input = 1,000 + 5,000 + 2,000 = 8,000 kg
Loss % = (2,950 / 8,000) × 100 = 36.875%
```

**Why the difference?**
- Wrong method gives equal weight to each day (ignores volume)
- Correct method weights each day by its input volume
- Day 2 had 5,000 kg (62.5% of total), so it should have more impact

### 4. Palay in Stock (Current)
```
Total = SUM(TotalWeight) from palay table WHERE TotalWeight > 0
```

### 5. Rice in Stock (Current)
```
Total = SUM(Weight × Quantity) from rice table
```

## Trend Calculations

### Year-over-Year Trend
```
Trend % = ((Current Year - Last Year) / Last Year) × 100
```

### Month-over-Month Trend (Milling Loss)
```
Current Month Loss % = (Current Month Total Loss / Current Month Total Input) × 100
Last Month Loss % = (Last Month Total Loss / Last Month Total Input) × 100
Trend % = ((Current - Last) / Last) × 100
```

## Chart Data

### Milling Loss Over Time
- **Daily:** `(Daily Total Loss / Daily Total Input) × 100`
- **Monthly:** `(Monthly Total Loss / Monthly Total Input) × 100`
- **Yearly:** `(Yearly Total Loss / Yearly Total Input) × 100`

### Palay Price Over Time
- **Daily:** `AVG(Price) per day`
- **Monthly:** `AVG(daily averages) per month`
- **Yearly:** `AVG(daily averages) per year`

### Inventory Trend
```
Total Sacks = SUM(Quantity) per date
```

### Production by Variant
```
Total Weight = SUM(Weight × Quantity) WHERE Source = 'Milled' GROUP BY Variant
```

### Stock Breakdown
```
Palay Stock = SUM(TotalWeight) from palay
Rice Stock = SUM(Weight × Quantity) from rice
```

