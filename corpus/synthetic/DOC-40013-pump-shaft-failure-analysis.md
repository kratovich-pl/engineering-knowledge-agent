---
number: DOC-40013
revision: A
title: Failure analysis — Pump shaft fatigue at the coupling end, CPU-80-200
type: TestReport
state: Released
parts: [MFG-20002, ASM-10001, ASM-10002, ASM-10003, PUR-30091]
---

# Failure analysis — Pump shaft fatigue at the coupling end, CPU-80-200

> Synthetic document created for the Engineering Knowledge Agent showcase. The product, company, sites and figures are fictitious.

| Item | Value |
|---|---|
| Part | Pump shaft Ø35 (MFG-20002/A), stainless steel 1.4021 |
| Assembly | Rotating assembly CPU-80-200 (ASM-10001) |
| Failures investigated | 2 shafts, from two different sites |
| Operating hours at failure | 6 200 h and 9 800 h |
| Related change request | CR-000007 (approved) |
| Report date | 2025-08-27 |

## 1. Summary

Both shafts broke at the keyway on the coupling end, inside the coupling hub. The fracture surfaces show **rotating bending fatigue** starting at the sharp corner at the end of the keyway. The stress concentration at the keyway end, combined with additional bending from misalignment of the pump and motor at both sites, exceeded the fatigue strength of the martensitic stainless steel 1.4021 in water-wetted service.

Corrective actions: change the material to duplex stainless steel 1.4462, enlarge the keyway end radius, and tighten the alignment requirements in DOC-40005. These are implemented in shaft revision B (MFG-20002/B, in work).

## 2. Findings

### 2.1 Fracture surfaces

- Flat fracture perpendicular to the shaft axis, with beach marks: typical fatigue fracture.
- Crack origin at the keyway end, at the bottom corner of the keyway, on the side loaded by the driving torque.
- Final fracture zone about 15 % of the cross-section: low nominal stress, high stress concentration.
- Light corrosion pitting along the keyway bottom on shaft 2 (water had entered the coupling area through a leaking seal before the failure).

### 2.2 Material

| Property | Shaft 1 | Shaft 2 | Specification 1.4021 QT |
|---|---|---|---|
| Hardness | 245 HB | 251 HB | 230–280 HB |
| Tensile strength (from hardness) | 820 MPa | 840 MPa | 800–950 MPa |
| Microstructure | Tempered martensite, no defects | Tempered martensite, no defects | — |

The material met its specification. The failure is not a material defect.

### 2.3 Geometry

- Keyway for key DIN 6885 A 10x8x50 (PUR-30091), end-milled.
- Measured corner radius at the keyway bottom: 0.2–0.3 mm. The drawing did not specify a radius.
- Calculated fatigue notch factor at the keyway end in bending: Kf ≈ 2.4.

### 2.4 Operating conditions at the sites

| Check | Site 1 | Site 2 |
|---|---|---|
| Alignment as found, parallel offset | 0.35 mm | 0.28 mm |
| Coupling spider (PUR-30093) | Worn on one side | Cracked |
| Pipe loads on the pump flanges | Discharge pipe not supported | Supported |
| Duty point | 34 m³/h (inside the operating range) | 18 m³/h |

Both sites ran far outside the alignment tolerance of 0.10 mm. The worn and cracked spiders confirm long-term misalignment. Misalignment of 0.3 mm with a jaw coupling adds a rotating bending moment that roughly doubles the alternating stress at the keyway.

## 3. Root cause

1. **Primary:** high stress concentration at the end of the keyway (no specified radius, Kf ≈ 2.4) in a material with reduced fatigue strength in wet conditions.
2. **Contributing:** shaft misalignment of about 0.3 mm at both sites, missing in the commissioning records.
3. **Contributing (site 1):** unsupported discharge pipe, which moved the pump out of alignment after commissioning.

## 4. Corrective actions

| # | Action | Owner | Status |
|---|---|---|---|
| 1 | Shaft rev B: material duplex 1.4462 (higher fatigue strength and corrosion resistance) | Engineering | In work (CR-000007) |
| 2 | Shaft rev B: keyway made with a sled-runner end, bottom corner radius 0.6 mm specified on the drawing | Engineering | In work (CR-000007) |
| 3 | Alignment procedure DOC-40005 issued with tighter target values and a check after 2 h running | Service | Done |
| 4 | Commissioning checklist: record alignment values and pipe support | Service | Done |
| 5 | Inspect the shaft keyways of units with more than 5 000 h at the next service visit | Service | Open |

## 5. Interchangeability

Shaft revision B is fully interchangeable with revision A: same dimensions, same key, same bearings. Rotating assemblies (ASM-10001) built with revision A can be fitted with revision B shafts at the next bearing or seal replacement.
