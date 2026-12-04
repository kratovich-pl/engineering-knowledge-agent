---
number: DOC-40012
revision: A
title: Lockout/tagout procedure — Booster pump skid BPS-2x4 and belt conveyor BC-500
type: Procedure
state: Released
parts: [ASM-10010, ASM-10009, ASM-10017, ASM-10016, PUR-30105, PUR-30111, PUR-30101, PUR-30123, PUR-30114, PUR-30115]
---

# Lockout/tagout procedure — Booster pump skid BPS-2x4 and belt conveyor BC-500

> Synthetic document created for the Engineering Knowledge Agent showcase. The products and company are fictitious. Follow your site's own energy control programme and the applicable regulations.

## 1. Purpose

Machines must be isolated from all hazardous energy before servicing, cleaning or maintenance, so that they cannot start or release stored energy while someone works on them. This procedure lists the energy sources and isolation points of the BPS-2x4 and the BC-500.

**An emergency stop is not an isolation.** The emergency stop buttons (PUR-30123) remove the motor torque through safe torque off (STO), but the drives, the control circuits and the cabinet remain live. Never rely on an emergency stop, a stop push button or a PLC command when you work on the machine.

## 2. Energy sources and isolation points

### Booster pump skid BPS-2x4

| Energy | Isolation point | How to verify |
|---|---|---|
| Electrical 400 V | Main switch 3P 63 A on the control cabinet (PUR-30105), lockable in OFF | Voltage tester at the drive input terminals; wait 5 min for the DC link to discharge (see below) |
| Stored electrical energy | DC link capacitors of the VFDs (PUR-30114) | Wait **at least 5 minutes** after switching off; measure < 50 V DC at the DC link terminals |
| Hydraulic pressure | Butterfly valves DN80 (PUR-30101) before and after the pump, lockable lever | Open the drain plug G1/2 (PUR-30147); the gauge must read 0 bar |
| Thermal | Pumped water up to 90 °C | Wait until the casing is below 40 °C |
| Gravity / rotation | Pump may turn backwards if the check valve leaks | Close the discharge valve first |

### Belt conveyor BC-500

| Energy | Isolation point | How to verify |
|---|---|---|
| Electrical 400 V | Motor protection circuit breaker 2.5–4 A (PUR-30111) in the conveyor control box (ASM-10016): its rotary handle is the isolating device and is lockable in OFF | Try to start with the green push button: nothing may happen |
| Stored electrical energy | DC link of the VFD 1.5 kW (PUR-30115) | Wait 5 minutes |
| Stored mechanical energy | Belt tension at the screw take-up | For work on pulleys or the belt splice: release the take-up screws |
| Gravity | Material on an inclined belt section, material in the feed hopper | Empty the belt and the hopper before work |

## 3. Procedure

1. **Prepare.** Identify all energy sources from the table. Inform the operators in the area that the machine will be shut down.
2. **Shut down.** Stop the machine normally (stop button or selector to 0). For the pump skid, stop both pumps.
3. **Isolate.** Switch the main switch (pump skid) or the motor protection circuit breaker (conveyor) to OFF. Close the isolation valves (pump skid).
4. **Lock and tag.** Every person who will work on the machine fits their own personal padlock to the isolating switch (and to the valve levers). Attach a tag with name, date and reason. Use a multi-lock hasp when several people work.
5. **Release stored energy.** Wait 5 minutes for the drives to discharge. Open the pump drain to release pressure. Release belt tension if the work requires it.
6. **Verify.** Test that the machine cannot start: press the start button and, for the pump skid, select MAN on the HMI and try to start a pump. Check absence of voltage with a tested voltage tester. Return the controls to OFF / 0 afterwards.
7. **Work.**
8. **Restore.** Remove tools, refit all guards, check that nobody is in the danger zone, remove your own lock and tag. Only the person who fitted a lock may remove it.

## 4. Shift change and absence

A lock stays on until its owner removes it. At a shift change, the incoming worker fits their lock before the outgoing worker removes theirs. If a lock owner is absent and cannot be reached, the lock may be removed only by the supervisor, following the written lock removal procedure of the site.

## 5. Typical tasks requiring lockout

- Replacing the mechanical seal or bearings of a pump (DOC-40003, DOC-40004)
- Shaft alignment (DOC-40005)
- Cleaning the Y-strainer of the pump skid
- Work inside the control cabinet other than reading the HMI
- Cleaning pulleys, changing idler rollers, adjusting idlers or the scraper of the conveyor (DOC-40009)
