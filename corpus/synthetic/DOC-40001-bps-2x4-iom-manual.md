---
number: DOC-40001
revision: B
title: Booster pump skid BPS-2x4 — Installation, operation and maintenance manual
type: Manual
state: Released
parts: [ASM-10010, ASM-10004, ASM-10009, ASM-10002]
---

# Booster pump skid BPS-2x4 — Installation, operation and maintenance manual

> Synthetic document created for the Engineering Knowledge Agent showcase. The product, company and figures are fictitious.

## 1. Scope

This manual covers the booster pump skid **BPS-2x4** (part ASM-10010). The skid raises the pressure of clean water in building services and light industrial supply lines. It consists of:

| Item | Part | Qty |
|---|---|---|
| Skid base frame 2400x1600, hot-dip galvanized | MFG-20015 | 1 |
| Pump unit CPU-80-200 / 4 kW | ASM-10004 | 2 |
| Control cabinet BPS-2x4 | ASM-10009 | 1 |
| Suction and discharge manifolds DN100, stainless steel 1.4301 | MFG-20016, MFG-20017 | 1 + 1 |
| Butterfly valves DN80 PN16 (isolation, two per pump) | PUR-30101 | 4 |
| Swing check valves DN80 PN16 | PUR-30102 | 2 |
| Y-strainer DN100, 1 mm mesh | PUR-30149 | 1 |
| Pressure transmitters 0–10 bar, 4–20 mA (suction and discharge) | PUR-30146 | 2 |
| Pressure gauges 0–16 bar | PUR-30103 | 2 |

The pumps work as **duty/standby**: one pump runs, the other is on standby and takes over on a fault or after the duty pump has run for 24 h.

## 2. Technical data

| Parameter | Value |
|---|---|
| Rated flow per pump | 30 m³/h |
| Rated head per pump | 32 m |
| Maximum flow of the skid | 30 m³/h (one pump in duty) |
| Pumped liquid | Clean water, 4–90 °C, no abrasive particles larger than 0.5 mm |
| Maximum suction pressure | 4 bar |
| Maximum working pressure | 10 bar (limited by the pressure transmitters) |
| Motors | 2 × 4 kW, 400 V 50 Hz, IE3, 1460 rpm (PUR-30094) |
| Drives | 2 × variable frequency drive 4 kW (PUR-30114) |
| Supply | 3 × 400 V + PE, 50 Hz, main fuse 25 A gL/gG |
| Weight, empty | approx. 780 kg |
| Sound pressure level at 1 m | ≤ 72 dB(A) |

## 3. Transport and lifting

- Lift the skid only at the four lifting lugs on the base frame. Use slings of equal length so that the angle to the vertical does not exceed 30°.
- Do not lift the skid by the manifolds, the pumps or the control cabinet.
- From revision B of the base frame (MFG-20015/B, change request CR-000009) the frame has forklift pockets. Frames of revision A must be lifted by crane.

## 4. Installation

### 4.1 Foundation

The skid stands on six levelling feet M16 Ø80 (PUR-30100) or, where vibration must not reach the building structure, on eight anti-vibration mounts M16 60 Shore A (PUR-30150). The floor must be level within 5 mm over the frame length and carry at least 1.5 kN per foot.

### 4.2 Pipework

1. Support suction and discharge pipes independently. The skid flanges must not carry pipe loads.
2. Fit flexible connectors on suction and discharge when the skid stands on anti-vibration mounts.
3. The suction line must rise continuously towards the skid to avoid air pockets.
4. Check the net positive suction head: NPSH available must exceed the pump's NPSH required (2.4 m at 30 m³/h, see DOC-40002) by at least 0.5 m.
5. Tighten flange bolts M16 crosswise in three passes to the torque in DOC-40011.

### 4.3 Electrical connection

Connect the supply to the main switch (PUR-30105) in the control cabinet. The cable cross-section and protection are given in DOC-40006. Use the shielded motor cable 4G2.5 (PUR-30144) between drives and motors and clamp the shield 360° at both ends.

## 5. Commissioning

1. Flush the pipework before connecting the skid. Debris collects in the Y-strainer and can block it on first start.
2. Fill the pumps: open the suction valves and vent each pump at the casing until water without air comes out.
3. Check the direction of rotation by jogging each motor from the HMI (menu *Service → Manual*). The arrow on the coupling guard shows the correct direction.
4. Set the pressure set-point on the HMI. Factory setting: 5.0 bar discharge pressure.
5. Switch the selector to *AUTO*. The duty pump starts when the discharge pressure falls 0.3 bar below the set-point.

**Never run a pump dry.** The mechanical seal (PUR-30088) is destroyed within seconds without liquid. The controller stops a pump when the suction pressure falls below 0.3 bar for 5 s (dry-run protection, alarm A12).

## 6. Operation

| Selector position | Behaviour |
|---|---|
| AUTO | PLC controls the discharge pressure with the duty pump, alternates duty every 24 h and starts the standby pump on a fault |
| 0 | Both pumps stopped, drives enabled for service functions |
| MAN | The pump selected on the HMI runs at the speed set on the HMI, without pressure control |

The emergency stop button on the cabinet door (PUR-30123) removes power to the drives through the drives' safe torque off (STO) input. After an emergency stop, release the button and press the green *Reset* button.

## 7. Maintenance

| Interval | Task | Reference |
|---|---|---|
| Weekly | Check for leaks at the mechanical seals and flanges; check the differential pressure across the strainer (clean at > 0.5 bar) | — |
| Monthly | Check bearing temperature (max. 80 °C on the bearing housing) and vibration (max. 4.5 mm/s RMS) | DOC-40002 |
| Every 6 months | Clean the filter mats of the cabinet filter fan and outlet filter | DOC-40006 |
| Every 6 months | Check the coupling spider for wear and the shaft alignment | DOC-40005 |
| 16 000 h or when leaking | Replace the mechanical seal | DOC-40003 |
| 25 000 h | Replace the pump bearings 6305-2RS and 6306-2RS | DOC-40004 |

Always isolate the skid according to the lockout/tagout procedure DOC-40012 before any work on pumps, valves or the control cabinet.

## 8. Troubleshooting

| Symptom | Possible cause | Remedy |
|---|---|---|
| Pump does not reach pressure | Air in the pump, closed valve, blocked strainer | Vent the pump, check valve positions, clean the strainer |
| Noise like gravel in the pump | Cavitation: NPSH available too low | Raise suction pressure, clean the strainer, reduce flow |
| Leak at the mechanical seal | Worn seal faces, dry running in the past | Replace the seal (DOC-40003) |
| High bearing temperature | Misalignment, worn bearing | Check alignment (DOC-40005), replace bearings (DOC-40004) |
| Drive trips on overcurrent | Blocked impeller, wrong motor data in the drive | Check the impeller turns freely; check parameters against DOC-40007 |
| Alarm A12 dry run | Suction pressure below 0.3 bar | Check the supply and suction valves |
| Cabinet over-temperature alarm A31 | Clogged filter mats | Clean or replace the filter mats |

## 9. Spare parts

The recommended spares for two years of operation are combined in the spare parts kit CPU-80-200 (ASM-10018): two mechanical seals, four casing O-rings 215x5, two bearings each of 6305-2RS and 6306-2RS, one casing wear ring, one impeller nut and two coupling spiders.

## Revision history

| Rev | Date | Change |
|---|---|---|
| A | 2024-06-03 | First issue |
| B | 2025-08-18 | Forklift pockets (CR-000009), anti-vibration mounts as an option |
