---
number: DOC-40007
revision: A
title: Variable frequency drive parameter sets — Pump skid BPS-2x4 and conveyor BC-500
type: Specification
state: Released
parts: [PUR-30114, PUR-30115, PUR-30094, PUR-30095, ASM-10006, ASM-10016]
---

# Variable frequency drive parameter sets — Pump skid BPS-2x4 and conveyor BC-500

> Synthetic document created for the Engineering Knowledge Agent showcase. The product, company and figures are fictitious. Parameter names are generic, not those of a real drive vendor.

## 1. Pump drives (VFD 4 kW, PUR-30114, two per skid)

### Motor data — IE3 induction motor 4 kW 4-pole 400 V B3 112M (PUR-30094)

| Parameter | Value |
|---|---|
| Rated power | 4.0 kW |
| Rated voltage | 400 V (star) |
| Rated current | 8.2 A |
| Rated frequency | 50 Hz |
| Rated speed | 1460 rpm |
| Power factor | 0.82 |
| Control mode | V/f with quadratic characteristic (centrifugal load) |

### Application parameters

| Parameter | Value | Reason |
|---|---|---|
| Minimum frequency | 25 Hz | Below 25 Hz the pump delivers no flow against the static head and the motor fan cools poorly |
| Maximum frequency | 50 Hz | The pump must not run faster than its rated speed: power rises with the cube of speed and the 4 kW motor would be overloaded |
| Acceleration time 0 → 50 Hz | 5 s | Limits pressure surges in the discharge line |
| Deceleration time 50 → 0 Hz | 10 s | Lets the check valve close gently, avoids water hammer |
| Stop mode | Ramp | — |
| Motor overload (electronic) | 8.2 A, class 10 | Replaces a thermal relay |
| Switching frequency | 4 kHz | Compromise between motor noise and drive losses |
| Speed reference | Modbus RTU from the PLC | The pressure PID runs in the PLC, not in the drive |
| Modbus address | 1 (pump 1), 2 (pump 2), 19 200 baud, 8E1 | — |
| STO input | Wired to the emergency stop safety relay | See DOC-40006 |
| Automatic restart after mains failure | Enabled, 3 attempts | The skid must restart unattended |
| Flying restart | Enabled | The pump may still turn backwards when the check valve leaks |

### Pressure control (in the PLC)

| Parameter | Factory setting |
|---|---|
| Discharge pressure set-point | 5.0 bar |
| Start pressure (set-point minus) | 0.3 bar |
| Proportional gain | 2.0 %/% |
| Integral time | 3 s |
| Stop at low flow (sleep) | Speed below 30 Hz for 60 s with stable pressure |
| Dry-run protection | Suction pressure < 0.3 bar for 5 s → alarm A12 |

## 2. Conveyor drive (VFD 1.5 kW, PUR-30115)

### Motor data — helical shaft-mounted gearmotor 1.5 kW i=20.5 (PUR-30095)

| Parameter | Value |
|---|---|
| Rated power | 1.5 kW |
| Rated voltage | 400 V (star) |
| Rated current | 3.4 A |
| Rated motor speed | 1435 rpm |
| Gear ratio | 20.5 |
| Output speed at 50 Hz | 70 rpm |
| Control mode | Sensorless vector (constant torque load, starts under load) |

### Belt speed

Drive pulley Ø220 with 12 mm ceramic lagging (MFG-20022 rev C) → effective diameter 244 mm.

| Drive frequency | Pulley speed | Belt speed |
|---|---|---|
| 20 Hz | 28 rpm | 0.36 m/s |
| 50 Hz | 70 rpm | 0.89 m/s |
| 67 Hz | 94 rpm | 1.20 m/s (rated) |

Above 50 Hz the motor runs in field weakening: available torque falls to about 75 % at 67 Hz, which is sufficient because the BC-500 needs only about 0.9 kW at 150 t/h.

### Application parameters

| Parameter | Value | Reason |
|---|---|---|
| Minimum frequency | 20 Hz | Self-cooled motor |
| Maximum frequency | 67 Hz | Rated belt speed 1.2 m/s |
| Acceleration time 0 → 67 Hz | 8 s | Soft start of a loaded belt, avoids slip on the drive pulley |
| Deceleration time 67 → 0 Hz | 5 s | Material must not spill at the transfer point |
| Stop mode | Ramp; emergency stop via STO (coast) | — |
| Motor overload (electronic) | 3.4 A, class 10 | — |
| Boost / starting torque | 150 % for 3 s | Loaded start after an emergency stop |
| Speed reference | Potentiometer on the control box door or 0–10 V from the plant | — |

The motor protection circuit breaker 2.5–4 A (PUR-30111) in the conveyor control box (ASM-10016) is set to 3.6 A to protect the drive input.

## 3. Commissioning checks

1. Enter the motor data from the nameplate; run the drive's stationary auto-tune.
2. Check the direction of rotation at minimum frequency.
3. Pump: verify that 50 Hz gives 32 m head at 30 m³/h ± 5 % (see FAT report DOC-40010).
4. Conveyor: measure the belt speed with a tachometer on the return belt; adjust the maximum frequency if the lagging diameter differs.
5. Save the parameter set to the drive's memory card and to the project archive.
