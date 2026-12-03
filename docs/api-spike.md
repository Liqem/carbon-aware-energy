# NESO Carbon Intensity API spike

Checked against the live API on 2026-12-03 before designing the data model. Base URL: `https://api.carbonintensity.org.uk`.

| Question | Finding | Consequence |
| --- | --- | --- |
| How far ahead is the regional forecast? | `/regional/intensity/{from}/fw48h/regionid/{id}` returned 97 half-hour periods, which is 48 hours | The app forecasts 48 hours ahead, not the 96 hours in the original brief |
| How many regions? | `/regional` returned 18 IDs: 14 network areas (1 to 14), England (15), Scotland (16), Wales (17), GB (18) | Region table seeds 18 rows. The UI picker shows the 14 network areas plus GB |
| Do regional readings include an actual value? | No. Regional periods carry `forecast`, `index` and `generationmix` only | Regional accuracy cannot be measured against an actual. See ADR 0002 |
| Does the national endpoint include actuals? | Yes. `/intensity/{from}/{to}` returns `forecast` and `actual` per period | National accuracy is measured against the published actual |
| Is a generation mix available? | Yes, per region and period, as percentages by fuel | Stored later as an optional extension, not in the first version |

## Re-running the spike

```powershell
Invoke-RestMethod "https://api.carbonintensity.org.uk/regional/intensity/2026-12-03T12:00Z/fw48h/regionid/13"
```
