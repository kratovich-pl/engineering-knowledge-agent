---
number: DOC-40010
revision: A
title: Factory acceptance test report — Booster pump skid BPS-2x4, serial 24-0117
type: TestReport
state: Released
parts: [ASM-10010, ASM-10004, ASM-10002, ASM-10009]
---

# Factory acceptance test report — Booster pump skid BPS-2x4, serial 24-0117

> Synthetic document created for the Engineering Knowledge Agent showcase. The product, company, customer and figures are fictitious.

| Item | Value |
|---|---|
| Product | Booster pump skid BPS-2x4 (ASM-10010/A) |
| Serial number | 24-0117 |
| Pump units | 2 × CPU-80-200 / 4 kW (ASM-10004/A), pump serials P24-0233 and P24-0234 |
| Control cabinet | BPS-2x4 (ASM-10009/A), serial C24-0091 |
| Test date | 2024-09-17 |
| Test standard | ISO 9906 grade 2B (hydraulic performance), EN 60204-1 (electrical) |
| Test medium | Clean water, 18 °C |
| Result | **Passed** |

## 1. Visual and dimensional inspection

| Check | Result |
|---|---|
| Overall dimensions 2400 × 1600 × 1850 mm | OK |
| Flange positions and ratings DN100 PN16 | OK |
| Hot-dip galvanizing of the frame, no damage | OK |
| Nameplates fitted (skid, pumps, cabinet) | OK |
| Coupling guards fitted, no gaps | OK |

## 2. Hydraulic performance (pump P24-0233, 50 Hz)

| Flow m³/h | Head m (measured) | Head m (guaranteed) | Power kW (measured) | Deviation of head |
|---|---|---|---|---|
| 0 | 38.4 | 38.0 | 1.62 | +1.1 % |
| 15 | 36.5 | 36.3 | 2.71 | +0.6 % |
| 30 | 32.3 | 32.0 | 3.74 | +0.9 % |
| 36 | 29.0 | 28.9 | 4.18 | +0.3 % |

Tolerance ISO 9906 grade 2B at the guarantee point: head ± 8 %, power + 8 %. Efficiency at 30 m³/h: 70.6 % (guaranteed 70 %). **Passed.**

Pump P24-0234 gave 32.1 m and 3.71 kW at 30 m³/h. **Passed.**

## 3. Mechanical run test (each pump, 2 h at 30 m³/h)

| Measurement | P24-0233 | P24-0234 | Limit |
|---|---|---|---|
| Vibration, bearing housing, RMS | 1.8 mm/s | 2.1 mm/s | 4.5 mm/s |
| Bearing housing temperature after 2 h | 54 °C | 57 °C | 80 °C |
| Seal leakage | none visible | none visible | < 10 drops/min |
| Shaft alignment after run, offset / angle | 0.03 mm / 0.02 mm per 100 mm | 0.04 mm / 0.03 mm per 100 mm | 0.10 mm / 0.08 mm per 100 mm |

## 4. Hydrostatic test

Pump casings and manifolds tested at 15 bar for 30 minutes. No leaks, no pressure drop. **Passed.**

## 5. Electrical tests (control cabinet C24-0091)

| Test | Result | Limit |
|---|---|---|
| Continuity of protective bonding | 0.04 Ω max. | < 0.1 Ω |
| Insulation resistance, power circuits at 500 V DC | > 200 MΩ | ≥ 1 MΩ |
| Voltage test | Not performed (devices with surge protection, allowed by EN 60204-1) | — |
| Emergency stop: both drives stop, STO active, restart only after reset | OK | — |
| Main switch lockable in OFF | OK | — |

## 6. Functional tests

| Function | Result |
|---|---|
| Pressure control at set-point 5.0 bar, flow steps 10 → 30 → 10 m³/h | Pressure within ± 0.15 bar |
| Duty change after 24 h (simulated with test timer) | OK |
| Standby pump starts on duty pump fault (VFD fault simulated) | OK, within 3 s |
| Dry-run protection (suction pressure < 0.3 bar for 5 s) | Alarm A12, pump stopped |
| Restart after mains failure | OK, automatic restart |
| Cabinet temperature after 2 h with one pump at 30 m³/h, ambient 23 °C | 31 °C (ΔT = 8 K) |

## 7. Open points

None. The customer's representative witnessed sections 2, 5 and 6.

## 8. Approval

| Role | Name | Date |
|---|---|---|
| Test engineer | J. Wójcik | 2024-09-17 |
| Quality assurance | A. Nowak | 2024-09-18 |
| Customer witness | (fictitious customer) | 2024-09-17 |
