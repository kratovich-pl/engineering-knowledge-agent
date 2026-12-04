---
number: DOC-40006
revision: B
title: Control cabinet BPS-2x4 — Electrical specification
type: Specification
state: Released
parts: [ASM-10009, ASM-10005, ASM-10006, ASM-10007, ASM-10008, MFG-20014, PUR-30105, PUR-30110, PUR-30114, PUR-30118, PUR-30136]
---

# Control cabinet BPS-2x4 — Electrical specification

> Synthetic document created for the Engineering Knowledge Agent showcase. The product, company and figures are fictitious.

## 1. General

The control cabinet BPS-2x4 (ASM-10009) controls the two pumps of the booster pump skid. It is built to EN 60204-1 and EN 61439-2.

| Parameter | Value |
|---|---|
| Supply | 3 × 400 V + PE, 50 Hz, TN-S |
| Rated current | 18 A |
| Short-circuit current rating | 10 kA with upstream fuses 25 A gL/gG |
| Control voltage | 24 V DC from power supply 10 A (PUR-30116) |
| Enclosure | Floor standing 1200x800x300 mm, IP55, RAL 7035 (PUR-30134) |
| Ambient temperature | 0 to 40 °C |
| Supply cable (recommended) | 5G4 mm² Cu, up to 50 m |

## 2. Assemblies

| Assembly | Part | Content |
|---|---|---|
| Enclosure assembly 1200x800 | ASM-10005 | Enclosure, mounting plate 1150x750 (MFG-20014 rev B), filter fan, cable glands |
| Power section 2 x 4 kW VFD | ASM-10006 | Main switch, circuit breakers, motor protection, contactors, two VFDs |
| PLC and I/O rack | ASM-10007 | 24 V supply, PLC CPU, I/O modules, terminals |
| Door operator panel | ASM-10008 | 7" HMI, emergency stop, push buttons, selector, pilot lights |

## 3. Power circuit

| Device | Part | Setting / rating | Protects |
|---|---|---|---|
| Main switch 3P 63 A, lockable | PUR-30105 | — | Isolation of the whole cabinet |
| MCB 3P C16 | PUR-30108 | 16 A | Feed to the filter fan and auxiliary circuits |
| MPCB 6.3–10 A (×2) | PUR-30110 | 8.6 A | Supply of each VFD |
| Contactor 18 A AC-3 (×2) | PUR-30112 | — | Mains contactor of each VFD |
| VFD 4 kW 400 V (×2) | PUR-30114 | See DOC-40007 | Motor control, motor overload |
| MCB 1P B6 (×2) | PUR-30106 | 6 A | 24 V power supply input, HMI |
| MCB 1P B10 (×2) | PUR-30107 | 10 A | Filter fan, socket outlet |

The VFD supply is protected by the motor protection circuit breakers: their magnetic trip clears short circuits, and the thermal setting (8.6 A) protects the VFD input. Motor overload protection is done by the VFD (electronic motor model). Mounting plate revision A only fitted 3 kW drives; revision B has the hole pattern for the 4 kW frame size (CR-000003).

## 4. Safety functions

| Function | Implementation | Performance level |
|---|---|---|
| Emergency stop (stop category 0) | E-stop button PUR-30123 → safety relay → STO input of both VFDs and mains contactors | PL d |
| Isolation for maintenance | Main switch, lockable in OFF position | — |

After an emergency stop the drives restart only after a reset on the door. Lockout/tagout: see DOC-40012.

## 5. PLC I/O list (extract)

| Address | Signal | Type |
|---|---|---|
| I0.0 | Emergency stop circuit OK | DI 24 V |
| I0.1 | Selector AUTO | DI |
| I0.2 | Selector MAN | DI |
| I0.3 | Reset push button | DI |
| I0.4 / I0.5 | VFD 1 / VFD 2 ready | DI |
| I0.6 / I0.7 | VFD 1 / VFD 2 fault | DI |
| I1.0 | Cabinet thermostat > 52 °C | DI |
| IW64 | Suction pressure 0–10 bar | AI 4–20 mA |
| IW66 | Discharge pressure 0–10 bar | AI 4–20 mA |
| Q0.0 / Q0.1 | Mains contactor 1 / 2 | DO |
| Q0.2 / Q0.3 | Run command VFD 1 / VFD 2 | DO |
| Q0.4 | Pilot light red: general fault | DO |

Speed references and drive status are exchanged with the VFDs over Modbus RTU.

## 6. Thermal design

The pumps run as duty/standby, so in normal operation only one drive is loaded.

| Source | Losses, normal operation | Losses, both pumps running |
|---|---|---|
| Duty VFD at 3.7 kW motor load (about 3 %) | 110 W | 110 W |
| Standby VFD, idle / second VFD loaded | 15 W | 110 W |
| Power supply, PLC, HMI, safety relay | 60 W | 60 W |
| Contactors, MPCBs, terminals, cables | 40 W | 50 W |
| **Total P** | **225 W** | **330 W** |

Heat removal:

- Through the enclosure walls: free-standing cabinet, effective surface A = 3.0 m², k = 5.5 W/(m²·K) → 16.5 W/K
- By the filter fan 55 m³/h (PUR-30136) with outlet filter (PUR-30137): about 40 m³/h effective with clean mats; air removes 0.335 W per m³/h and K → 13.4 W/K
- Together: 29.9 W/K

Temperature rise ΔT = P / 29.9 W/K:

| Case | ΔT | Inside at 40 °C ambient |
|---|---|---|
| Normal operation (225 W) | 7.5 K | 47.5 °C |
| Both pumps running (330 W, manual test only) | 11.0 K | 51.0 °C, short term |

The drives are rated for 50 °C without derating (up to 60 °C with current derating), so the 55 m³/h fan is sufficient for continuous duty/standby operation up to 40 °C ambient. A 105 m³/h fan was evaluated and rejected as not required (CR-000006). Running both pumps together is a short commissioning test, not an operating mode. Clean the filter mats every 6 months: a clogged mat can halve the air flow, and the cabinet thermostat then raises alarm A31 at 52 °C.

## 7. Revision history

| Rev | Date | Change |
|---|---|---|
| A | 2024-03-04 | First issue, 2 × 3 kW drives |
| B | 2025-01-13 | 2 × 4 kW drives, mounting plate rev B (CR-000003), thermal design updated |
