# Milling Recovery Formulas - Quick Reference

## Average Recovery Rate (Per Variant)
```
Recovery % = (OutputWeight / InputWeight) × 100
Average Recovery = AVG(Recovery %) per variant
```

## Batch Count
```
Batch Count = COUNT(*) per variant
```

## Data Source
- **InputWeight:** From `milling` table
- **OutputWeight:** From `milling` table
- **Variant:** From `palay` table (JOIN with milling)

## Validation Rules
- InputWeight > 0
- OutputWeight > 0
- OutputWeight ≤ InputWeight
- Recovery % ≤ 100%

## Chart Display
- **Green:** Recovery ≥ 65%
- **Yellow:** Recovery 60-64%
- **Red:** Recovery < 60%

