---
number: DOC-40002
revision: C
title: Centrifugal pump CPU-80-200 — Datasheet
type: Datasheet
state: Released
parts: [ASM-10002, ASM-10001, MFG-20001, MFG-20002, MFG-20005, PUR-30080, PUR-30081, PUR-30088]
---

# Centrifugal pump CPU-80-200 — Datasheet

> Synthetic document created for the Engineering Knowledge Agent showcase. The product, company and figures are fictitious.

Single-stage end-suction centrifugal pump with closed impeller, back pull-out design. Part ASM-10002.

## Duty point and performance

| Parameter | Value |
|---|---|
| Rated flow | 30 m³/h |
| Rated head | 32 m |
| Speed | 1460 rpm (4-pole motor, 50 Hz) |
| Efficiency at duty point | 70 % |
| Absorbed power at duty point | 3.7 kW (water, 20 °C) |
| NPSH required at 30 m³/h | 2.4 m |
| Shut-off head | 38 m |
| Minimum continuous flow | 6 m³/h |
| Maximum flow | 42 m³/h at 24 m |

### Performance curve (impeller Ø200, 1460 rpm)

| Flow m³/h | Head m | Efficiency % | Power kW | NPSHr m |
|---|---|---|---|---|
| 0 | 38.0 | 0 | 1.6 | — |
| 10 | 37.2 | 45 | 2.3 | 1.5 |
| 20 | 35.1 | 63 | 3.0 | 1.8 |
| 30 | 32.0 | 70 | 3.7 | 2.4 |
| 36 | 28.9 | 68 | 4.2 | 3.1 |
| 42 | 24.0 | 62 | 4.4 | 4.0 |

Operation between 15 and 36 m³/h is recommended. Above 36 m³/h the 4 kW motor is close to full load and the NPSH required rises steeply.

With a variable frequency drive the curve follows the affinity laws: flow changes with speed, head with the square of speed and power with the cube of speed.

## Construction and materials

| Part | Part number | Material |
|---|---|---|
| Volute casing DN80/DN65 | MFG-20005 | Cast iron EN-GJL-250 |
| Casing cover | MFG-20006 | Cast iron EN-GJL-250 |
| Impeller Ø200 closed, 5 vanes (rev B) | MFG-20001 | Duplex stainless steel 1.4517 |
| Pump shaft Ø35 (rev A) | MFG-20002 | Stainless steel 1.4021 |
| Shaft sleeve Ø35 | MFG-20004 | Duplex stainless steel 1.4462 |
| Casing wear ring Ø200 | MFG-20008 | Bronze CuSn10 |
| Mechanical seal 35 mm EN 12756 | PUR-30088 | SiC/SiC faces, EPDM elastomers |
| Casing O-ring 215x5 | PUR-30089 | EPDM 70 Shore A |

Impeller revision A was made of 1.4408. Revision B uses duplex 1.4517 after vane-tip erosion was reported in abrasive service (CR-000001). Both revisions are interchangeable.

The pump shaft is being changed to duplex 1.4462 with a larger keyway fillet radius (revision B, change request CR-000007) after fatigue failures at the coupling end; see DOC-40013.

## Bearings

| Position | Bearing | Part |
|---|---|---|
| Pump side (radial) | Deep groove ball bearing 6306-2RS, 30x72x19 mm | PUR-30081 |
| Coupling side (radial and axial) | Deep groove ball bearing 6305-2RS, 25x62x17 mm | PUR-30080 |

Both bearings are sealed and greased for life. Normal clearance (CN) is sufficient: a proposal to use C3 clearance on the 6306 bearing was rejected because measured running temperatures stay below 65 °C (CR-000005). Calculated L10 life at the duty point is above 30 000 h; the recommended replacement interval is 25 000 h.

## Limits

| Limit | Value |
|---|---|
| Liquid temperature | 4 to 90 °C |
| Maximum casing pressure | 16 bar (PN16) |
| Maximum suction pressure | 6 bar |
| Bearing housing temperature | 80 °C |
| Vibration on the bearing housing | 4.5 mm/s RMS (ISO 10816-7 category II, zone B upper limit) |
| Solids | max. 0.5 mm, max. 50 g/m³ |

## Connections

- Suction DN80 PN16, discharge DN65 PN16, flanges to EN 1092-2
- Drain plug G1/2 (PUR-30147) at the lowest point of the casing
- Gauge connections G1/4 on suction and discharge flange

## Weight

Pump without motor and baseplate: 68 kg. Rotating assembly ASM-10001 (impeller, shaft, bearings): 14 kg.

## Revision history

| Rev | Date | Change |
|---|---|---|
| A | 2024-01-08 | First issue |
| B | 2025-03-10 | Impeller material 1.4517 (CR-000001) |
| C | 2025-09-01 | Note on shaft revision B (CR-000007); bearing clearance note (CR-000005) |
