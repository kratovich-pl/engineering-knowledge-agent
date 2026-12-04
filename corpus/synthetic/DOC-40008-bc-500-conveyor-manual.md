---
number: DOC-40008
revision: B
title: Belt conveyor BC-500 — Installation, operation and maintenance manual
type: Manual
state: Released
parts: [ASM-10017, ASM-10012, ASM-10013, ASM-10014, ASM-10015, ASM-10016, PUR-30096, PUR-30097, PUR-30098, PUR-30099]
---

# Belt conveyor BC-500 — Installation, operation and maintenance manual

> Synthetic document created for the Engineering Knowledge Agent showcase. The product, company and figures are fictitious.

## 1. Description

The belt conveyor **BC-500 6 m** (ASM-10017) is a horizontal troughed belt conveyor for bulk materials such as sand, gravel, wood chips or granulate.

| Assembly | Part |
|---|---|
| Conveyor frame 6 m (side rails, cross members, four support legs) | ASM-10012 |
| Drive pulley assembly Ø220 with plummer blocks UCP208 | ASM-10013 |
| Tail pulley assembly Ø160 with screw take-up UCT205 | ASM-10014 |
| Conveyor drive unit 1.5 kW (shaft-mounted gearmotor, torque arm) | ASM-10015 |
| Conveyor control box 1.5 kW (VFD, local controls) | ASM-10016 |
| Conveyor belt EP400/3 500 mm, 12.6 m endless | PUR-30096 |
| Troughing idler sets 500 mm 20°, 8 pieces | PUR-30097 |
| Return idler rollers Ø89x600, 4 pieces | PUR-30098 |
| Primary belt scraper 500 mm | PUR-30099 |

## 2. Technical data

| Parameter | Value |
|---|---|
| Length between pulley centres | 6.0 m |
| Belt width | 500 mm |
| Troughing angle | 20° |
| Belt speed | 0.36–1.20 m/s (VFD, 20–67 Hz) |
| Capacity | 150 t/h at 1.2 m/s, bulk density 1.25 t/m³ |
| Maximum lump size | 75 mm |
| Drive power | 1.5 kW, 400 V |
| Idler spacing, carrying side | 0.75 m (1.0 m maximum) |
| Idler spacing, return side | 1.5 m |

## 3. Installation

1. Set up the frame on its four support legs (ASM-10011). Level the frame with the levelling feet M16 (PUR-30100): longitudinally within 2 mm per metre, transversely within 1 mm across the width. A frame that is not square or level is the most common cause of belt mistracking.
2. Check that the frame is square: the two diagonals between the pulley shaft centres must not differ by more than 3 mm.
3. Fit the drive unit: slide the hollow shaft of the gearmotor onto the drive pulley shaft (with key 12x8x70) and fix the torque arm to the frame with its rubber bushing. **The torque arm must not be rigidly clamped**: it must allow the gearmotor to follow the shaft runout. A rigidly clamped arm causes cracks at the bushing seat (see open change request CR-000011).
4. Fit and splice the belt, set the belt tension and track the belt according to DOC-40009.
5. Fit all guards at the head and tail pulleys and along the return belt before the first start.

## 4. Operation

- Start the conveyor empty and let it run for one minute before feeding material.
- Feed material centrally onto the belt, in the direction of belt travel, and only in the loading zone over the first two idler sets.
- Stop feeding before stopping the conveyor so that the belt runs empty.
- The emergency stop button on the control box (PUR-30123) stops the drive at once (safe torque off). Pull-wire switches along the conveyor can be added and wired in series.

## 5. Maintenance

| Interval | Task | Reference |
|---|---|---|
| Daily | Visual check: belt tracking, spillage, damaged rollers, scraper contact | DOC-40009 |
| Weekly | Clean material build-up on pulleys and return rollers | — |
| Every 500 h | Relubricate the pulley bearings UCP208 / UCT205 | DOC-40004 |
| Monthly | Check the belt tension and the take-up travel left | DOC-40009 |
| Monthly | Check the torque arm and its rubber bushing for cracks | — |
| Monthly | Adjust or replace the scraper blade (wear limit: 15 mm remaining) | — |
| Every 10 000 h | Change the oil of the gearmotor (CLP 220, 0.8 l) | Gearmotor manual |

Always lock out the conveyor according to DOC-40012 before reaching into the conveyor, cleaning pulleys or changing rollers. **Never clean a running pulley.** The in-running nip between belt and pulley pulls in hands and tools.

## 6. Troubleshooting

| Symptom | Possible cause | Remedy |
|---|---|---|
| Belt runs off to one side | Frame not square or level, idler not square, material loaded off-centre | DOC-40009 |
| Belt slips on the drive pulley | Too little tension, wet belt, worn lagging | Increase take-up tension; check the ceramic lagging (rev C of the drum, CR-000004) |
| Seized return roller | Bearing failure, material build-up | Replace the roller |
| Material spills at the loading point | Overloading, feed not central | Reduce feed rate, fit skirt boards |
| Drive trips on overload | Belt blocked, too much material on a start | Remove material, check for a blocked roller |
| Crack at the torque arm bushing seat | Torque arm clamped rigidly, missing rubber bushing | Stop the conveyor; replace the arm (CR-000011 under investigation) |

## Revision history

| Rev | Date | Change |
|---|---|---|
| A | 2024-02-12 | First issue |
| B | 2025-06-09 | Ceramic lagging on drive pulley (CR-000004); torque arm installation note |
