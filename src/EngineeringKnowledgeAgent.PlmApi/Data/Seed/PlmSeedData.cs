using EngineeringKnowledgeAgent.PlmApi.Domain;

namespace EngineeringKnowledgeAgent.PlmApi.Data.Seed;

/// <summary>
/// Synthetic, deterministic PLM data: a booster pump skid, a belt conveyor and a pump
/// spare-parts kit, built from shared sub-assemblies and a standard-parts library, plus the
/// metadata of the synthetic documents in <c>corpus/synthetic</c>.
/// Every call returns new, untracked entity instances with identical content.
/// </summary>
public sealed record PlmSeedData(
    IReadOnlyList<Part> Parts,
    IReadOnlyList<BomLine> BomLines,
    IReadOnlyList<ChangeRequest> ChangeRequests,
    IReadOnlyList<Document> Documents)
{
    public static PlmSeedData Create()
    {
        var b = new SeedBuilder();
        var std = new StandardParts(b);

        // ---------------------------------------------------------------- purchased: mechanical
        var bearing6305 = b.Purchased("Deep groove ball bearing 6305-2RS", "Single row, sealed both sides, 25x62x17 mm");
        var bearing6306 = b.Purchased("Deep groove ball bearing 6306-2RS", "Single row, sealed both sides, 30x72x19 mm");
        b.Purchased("Deep groove ball bearing 6204-2RS", "Single row, sealed both sides, 20x47x14 mm");
        b.Purchased("Deep groove ball bearing 6205-2RS", "Single row, sealed both sides, 25x52x15 mm");
        b.Purchased("Deep groove ball bearing 6206-2RS", "Single row, sealed both sides, 30x62x16 mm");
        b.Purchased("Deep groove ball bearing 6308-2RS", "Single row, sealed both sides, 40x90x23 mm");
        var plummerUcp208 = b.Purchased("Plummer block unit UCP208", "Cast iron housing with insert bearing, shaft 40 mm, relubricatable");
        var takeUpUct205 = b.Purchased("Take-up bearing unit UCT205", "Cast iron take-up housing with insert bearing, shaft 25 mm");
        var mechanicalSeal = b.Purchased("Mechanical seal 35 mm EN 12756 SiC/SiC/EPDM", "Single unbalanced seal for clean water up to 90 °C");
        var casingORing = b.Purchased("O-ring 215x5 EPDM 70", "Casing cover seal");
        b.Purchased("O-ring 120x3 EPDM 70");
        var key10x8x50 = b.Purchased("Parallel key DIN 6885 A 10x8x50", "Steel C45K");
        var key12x8x70 = b.Purchased("Parallel key DIN 6885 A 12x8x70", "Steel C45K");
        var spider = b.Purchased("Jaw coupling spider size 28, 92 Shore A", "Polyurethane elastomer insert");
        var motor4kW = b.Purchased("IE3 induction motor 4 kW 4-pole 400 V B3 112M", "Totally enclosed fan cooled, IP55, 1460 rpm, shaft 28 mm");
        var gearmotor = b.Purchased("Helical shaft-mounted gearmotor 1.5 kW i=20.5", "IE3, 400 V, hollow shaft 40 mm, output 70 rpm");
        var belt = b.Purchased("Conveyor belt EP400/3 500 mm 4+2", "Fabric belt, 3 plies, top cover 4 mm, bottom cover 2 mm", "M");
        var troughIdler = b.Purchased("Troughing idler set 500 mm 20°", "Three Ø89 mm rollers on a welded frame");
        var returnIdler = b.Purchased("Return idler roller Ø89x600", "Steel tube roller with sealed bearings 6204");
        var scraper = b.Purchased("Primary belt scraper 500 mm", "Polyurethane blade, spring tensioner");
        var levellingFoot = b.Purchased("Levelling foot M16 Ø80", "Zinc plated stud, swivel base");
        var butterflyValve = b.Purchased("Butterfly valve DN80 PN16 lever operated", "Ductile iron body, EPDM liner");
        var checkValve = b.Purchased("Swing check valve DN80 PN16", "Ductile iron body");
        var pressureGauge = b.Purchased("Pressure gauge 0-16 bar Ø100", "Glycerine filled, bottom connection G1/2");
        var flangeGasket = b.Purchased("Flange gasket DN80 PN16 EPDM");

        // ---------------------------------------------------------------- purchased: electrical
        var mainSwitch = b.Purchased("Main switch 3P 63 A door mounted", "Lockable rotary handle, red/yellow");
        var mcb1pB6 = b.Purchased("Miniature circuit breaker 1P B6");
        var mcb1pB10 = b.Purchased("Miniature circuit breaker 1P B10");
        var mcb3pC16 = b.Purchased("Miniature circuit breaker 3P C16");
        b.Purchased("Miniature circuit breaker 3P C32");
        var mpcb10 = b.Purchased("Motor protection circuit breaker 6.3-10 A", "Thermal-magnetic, for motors up to 4 kW at 400 V");
        var mpcb4 = b.Purchased("Motor protection circuit breaker 2.5-4 A", "Thermal-magnetic, for motors up to 1.5 kW at 400 V");
        var contactor18 = b.Purchased("Contactor 18 A AC-3 coil 24 V DC");
        var contactor9 = b.Purchased("Contactor 9 A AC-3 coil 24 V DC");
        var vfd4 = b.Purchased("Variable frequency drive 4 kW 400 V", "Built-in EMC filter, Modbus RTU, STO safety input");
        var vfd15 = b.Purchased("Variable frequency drive 1.5 kW 400 V", "Built-in EMC filter, Modbus RTU, STO safety input");
        var psu10 = b.Purchased("Power supply 24 V DC 10 A DIN rail");
        var psu5 = b.Purchased("Power supply 24 V DC 5 A DIN rail");
        var plcCpu = b.Purchased("PLC CPU 100 KB, PROFINET", "Compact controller, 2 Ethernet ports");
        var plcDi = b.Purchased("PLC digital input module 16 x 24 V DC");
        var plcDo = b.Purchased("PLC digital output module 16 x 24 V DC 0.5 A");
        var plcAi = b.Purchased("PLC analog input module 8 x 4-20 mA");
        var hmi = b.Purchased("HMI touch panel 7\" PROFINET");
        var eStop = b.Purchased("Emergency stop push button 40 mm, 1NC", "Twist to release, with yellow legend plate");
        var pbGreen = b.Purchased("Push button green 22 mm 1NO");
        var pbRed = b.Purchased("Push button red 22 mm 1NC");
        var selector = b.Purchased("Selector switch 3-position 22 mm");
        var lampGreen = b.Purchased("Pilot light green 24 V LED 22 mm");
        var lampRed = b.Purchased("Pilot light red 24 V LED 22 mm");
        var lampWhite = b.Purchased("Pilot light white 24 V LED 22 mm");
        var terminal25 = b.Purchased("Feed-through terminal block 2.5 mm² grey");
        b.Purchased("Feed-through terminal block 4 mm² grey");
        var terminalPe = b.Purchased("PE terminal block 4 mm² green-yellow");
        var endPlate = b.Purchased("Terminal end plate grey");
        var enclosureLarge = b.Purchased("Floor standing enclosure 1200x800x300 IP55", "Painted steel RAL 7035, single door");
        var enclosureSmall = b.Purchased("Wall mounted enclosure 600x400x200 IP66", "Painted steel RAL 7035");
        var filterFan = b.Purchased("Filter fan 230 V 55 m³/h IP54");
        var outletFilter = b.Purchased("Outlet filter for 55 m³/h filter fan");
        var dinRail = b.Purchased("DIN rail TS35x7.5 perforated", null, "M");
        var cableDuct = b.Purchased("Slotted cable duct 60x60 grey", null, "M");
        var glandM20 = b.Purchased("Cable gland M20 IP68 polyamide");
        var glandM25 = b.Purchased("Cable gland M25 IP68 polyamide");
        var glandM32 = b.Purchased("Cable gland M32 IP68 polyamide");
        var controlCable = b.Purchased("Control cable 7G1.5 shielded", null, "M");
        var motorCable = b.Purchased("Motor cable 4G2.5 shielded VFD rated", null, "M");
        var wire15 = b.Purchased("Single core wire H07V-K 1.5 mm² blue", null, "M");
        var pressureTransmitter = b.Purchased("Pressure transmitter 0-10 bar 4-20 mA G1/2", "Stainless steel, accuracy 0.5 %");

        // ---------------------------------------------------------------- pump unit (4 levels)
        var impeller = b.Manufactured("Impeller Ø200 closed 5-vane", "Duplex stainless steel 1.4517", "Investment cast, dynamically balanced to G6.3");
        var pumpShaft = b.Manufactured("Pump shaft Ø35", "Stainless steel 1.4021", "Ground bearing seats, keyway both ends");
        var impellerNut = b.Manufactured("Impeller nut M20", "Stainless steel 1.4401");
        var shaftSleeve = b.Manufactured("Shaft sleeve Ø35", "Stainless steel 1.4462", "Protects the shaft under the mechanical seal");
        var rotatingAssembly = b.Assembly(
            "Rotating assembly CPU-80-200",
            "Impeller, shaft and bearings, pre-assembled and balanced",
            (impeller, 1), (pumpShaft, 1), (impellerNut, 1), (shaftSleeve, 1), (key10x8x50, 1), (bearing6306, 1), (bearing6305, 1));

        var volute = b.Manufactured("Volute casing DN80/DN65", "Cast iron EN-GJL-250", "Suction DN80, discharge DN65, PN16 flanges");
        var casingCover = b.Manufactured("Casing cover CPU-80", "Cast iron EN-GJL-250");
        var bearingHousing = b.Manufactured("Bearing housing CPU-80", "Cast iron EN-GJL-250");
        var wearRing = b.Manufactured("Casing wear ring Ø200", "Bronze CuSn10");
        var bearingCover = b.Manufactured("Bearing cover CPU-80", "Cast iron EN-GJL-250");
        var drainPlug = b.Purchased("Drain plug G1/2 with sealing ring", "Stainless steel 1.4401");
        var pump = b.Assembly(
            "Centrifugal pump CPU-80-200",
            "End-suction centrifugal pump, 30 m³/h at 32 m",
            (volute, 1), (casingCover, 1), (bearingHousing, 1), (bearingCover, 1), (rotatingAssembly, 1), (wearRing, 1),
            (mechanicalSeal, 1), (casingORing, 1), (drainPlug, 1), (std.Bolt(12, 40), 8), (std.Washer(12), 8),
            (std.Bolt(10, 30), 4), (std.SocketScrew(8, 20), 4));

        var hubPump = b.Manufactured("Jaw coupling hub size 28 bore 35", "Cast iron EN-GJL-250");
        var hubMotor = b.Manufactured("Jaw coupling hub size 28 bore 28", "Cast iron EN-GJL-250");
        var coupling = b.Assembly(
            "Jaw coupling size 28 bores 35/28",
            null,
            (hubPump, 1), (hubMotor, 1), (spider, 1), (std.SocketScrew(6, 10), 2));

        var baseplate = b.Manufactured("Pump baseplate 1000x400 welded", "Structural steel S235JR, painted RAL 5010", "With grout holes and lifting lugs");
        var couplingGuard = b.Manufactured("Coupling guard CPU-80 / 112M", "Steel sheet DC01, powder coated RAL 1003");
        var nameplate = b.Purchased("Pump nameplate 80x50 stainless, laser marked", "Model, serial number, flow, head, power");
        var pumpUnit = b.Assembly(
            "Pump unit CPU-80-200 / 4 kW",
            "Pump, motor and coupling on a common baseplate",
            (pump, 1), (motor4kW, 1), (coupling, 1), (baseplate, 1), (couplingGuard, 1), (nameplate, 1),
            (std.Bolt(16, 50), 4), (std.Nut(16), 4), (std.Washer(16), 8), (std.Bolt(10, 40), 4), (std.Nut(10), 4));

        // ---------------------------------------------------------------- control cabinet
        var mountingPlateLarge = b.Manufactured("Mounting plate 1150x750", "Galvanized steel DX51D Z275", "Hole pattern for 2 x VFD 4 kW");
        var enclosureAssembly = b.Assembly(
            "Enclosure assembly 1200x800",
            null,
            (enclosureLarge, 1), (mountingPlateLarge, 1), (filterFan, 1), (outletFilter, 1), (dinRail, 4.8m),
            (cableDuct, 6m), (glandM20, 12), (glandM25, 4), (glandM32, 2));
        var powerSection = b.Assembly(
            "Power section 2 x 4 kW VFD",
            "Main switch, protection and drives for two pump motors",
            (mainSwitch, 1), (mcb3pC16, 1), (mcb1pB6, 2), (mcb1pB10, 2), (mpcb10, 2), (contactor18, 2), (vfd4, 2));
        var plcRack = b.Assembly(
            "PLC and I/O rack",
            null,
            (psu10, 1), (plcCpu, 1), (plcDi, 2), (plcDo, 1), (plcAi, 1), (terminal25, 60), (terminalPe, 12), (endPlate, 6));
        var operatorPanel = b.Assembly(
            "Door operator panel",
            null,
            (hmi, 1), (eStop, 1), (pbGreen, 2), (pbRed, 2), (selector, 1), (lampGreen, 2), (lampRed, 2), (lampWhite, 1));
        var controlCabinet = b.Assembly(
            "Control cabinet BPS-2x4",
            "Pump skid controller with duty/standby logic and pressure control",
            (enclosureAssembly, 1), (powerSection, 1), (plcRack, 1), (operatorPanel, 1), (wire15, 120m));

        // ---------------------------------------------------------------- booster pump skid (top level, 5 levels)
        var skidFrame = b.Manufactured("Skid base frame 2400x1600", "Structural steel S235JR, hot-dip galvanized");
        var suctionManifold = b.Manufactured("Suction manifold DN100", "Stainless steel 1.4301", "Welded, 2 branches DN80");
        var dischargeManifold = b.Manufactured("Discharge manifold DN100", "Stainless steel 1.4301", "Welded, 2 branches DN65, gauge ports");
        var strainer = b.Purchased("Y-strainer DN100 PN16 mesh 1 mm", "Ductile iron body, stainless screen");
        var antiVibrationMount = b.Purchased("Anti-vibration mount M16 60 Shore A", "Rubber-to-metal, max load 250 kg");
        var pumpSkid = b.Assembly(
            "Booster pump skid BPS-2x4",
            "Duty/standby booster set, 2 x 30 m³/h at 32 m, with control cabinet",
            (skidFrame, 1), (pumpUnit, 2), (controlCabinet, 1), (suctionManifold, 1), (dischargeManifold, 1),
            (butterflyValve, 4), (checkValve, 2), (strainer, 1), (pressureTransmitter, 2), (pressureGauge, 2), (flangeGasket, 12),
            (std.Bolt(16, 60), 48), (std.Nut(16), 48), (std.Washer(16), 96), (levellingFoot, 6), (antiVibrationMount, 8),
            (motorCable, 30m), (controlCable, 40m));

        // ---------------------------------------------------------------- belt conveyor (top level)
        var sideRail = b.Manufactured("Conveyor side rail C200 6000 mm", "Structural steel S235JR, hot-dip galvanized");
        var crossMember = b.Manufactured("Conveyor cross member 620 mm", "Structural steel S235JR, hot-dip galvanized");
        var legTube = b.Manufactured("Support leg tube 80x80 900 mm", "Structural steel S235JR, hot-dip galvanized");
        var footPlate = b.Manufactured("Support leg foot plate 200x200", "Structural steel S235JR, hot-dip galvanized");
        var supportLeg = b.Assembly(
            "Support leg 900 mm",
            null,
            (legTube, 1), (footPlate, 1), (levellingFoot, 1), (std.Bolt(10, 25), 4), (std.Nut(10), 4));
        var frame = b.Assembly(
            "Conveyor frame 6 m",
            null,
            (sideRail, 2), (crossMember, 6), (supportLeg, 4), (std.Bolt(10, 25), 24), (std.Nut(10), 24), (std.Washer(10), 48));

        var driveDrum = b.Manufactured("Drive pulley drum Ø220x600", "Structural steel S235JR, ceramic lagging 12 mm", "Crowned face, welded end discs");
        var driveShaft = b.Manufactured("Drive pulley shaft Ø40", "Steel C45");
        var drivePulley = b.Assembly(
            "Drive pulley assembly Ø220",
            null,
            (driveDrum, 1), (driveShaft, 1), (key12x8x70, 1), (plummerUcp208, 2), (std.Bolt(16, 60), 4), (std.Nut(16), 4));
        var tailDrum = b.Manufactured("Tail pulley drum Ø160x600", "Structural steel S235JR");
        var tailShaft = b.Manufactured("Tail pulley shaft Ø25", "Steel C45");
        var tailPulley = b.Assembly(
            "Tail pulley assembly Ø160",
            "With screw take-up",
            (tailDrum, 1), (tailShaft, 1), (takeUpUct205, 2), (std.Bolt(12, 35), 8), (std.Nut(12), 8));
        var torqueArm = b.Manufactured("Gearmotor torque arm", "Structural steel S355J2", "Laser cut, with rubber bushing seat");
        var driveUnit = b.Assembly(
            "Conveyor drive unit 1.5 kW",
            "Shaft-mounted gearmotor on the drive pulley",
            (gearmotor, 1), (torqueArm, 1), (std.Bolt(12, 35), 4), (std.Nut(12), 4), (std.Washer(12), 8));

        var mountingPlateSmall = b.Manufactured("Mounting plate 550x350", "Galvanized steel DX51D Z275");
        var conveyorControlBox = b.Assembly(
            "Conveyor control box 1.5 kW",
            "Local start/stop with VFD speed control",
            (enclosureSmall, 1), (mountingPlateSmall, 1), (vfd15, 1), (mpcb4, 1), (contactor9, 1), (psu5, 1),
            (eStop, 1), (pbGreen, 1), (pbRed, 1), (lampGreen, 1), (terminal25, 20), (terminalPe, 4), (glandM20, 6), (glandM25, 2));

        var conveyor = b.Assembly(
            "Belt conveyor BC-500 6 m",
            "Troughed belt conveyor, 500 mm belt, 1.2 m/s, 150 t/h",
            (frame, 1), (drivePulley, 1), (tailPulley, 1), (driveUnit, 1), (conveyorControlBox, 1),
            (belt, 12.6m), (troughIdler, 8), (returnIdler, 4), (scraper, 1),
            (std.Bolt(12, 35), 32), (std.Nut(12), 32), (std.Washer(12), 64), (motorCable, 8m));

        // ---------------------------------------------------------------- spare parts kit (top level)
        b.Assembly(
            "Spare parts kit CPU-80-200, 2 years",
            "Recommended spares for two years of operation",
            (mechanicalSeal, 2), (casingORing, 4), (bearing6305, 2), (bearing6306, 2), (wearRing, 1), (impellerNut, 1), (spider, 2));

        // ---------------------------------------------------------------- revision history
        b.Supersede(impeller, 420, rev => rev.Material = "Stainless steel 1.4408");
        b.Supersede(baseplate, 300, rev => rev.Description = "Welded frame, no grout holes");
        b.Supersede(mountingPlateLarge, 360, rev => rev.Description = "Hole pattern for 2 x VFD 3 kW");
        b.Supersede(
            driveDrum,
            510,
            rev => rev.Material = "Structural steel S235JR, unlagged",
            rev => rev.Material = "Structural steel S235JR, rubber lagging 8 mm");
        var pumpShaftRevB = b.StartNextRevision(pumpShaft, 610, rev => rev.Material = "Stainless steel 1.4462");
        var couplingGuardRevB = b.StartNextRevision(couplingGuard, 630);
        var skidFrameRevB = b.StartNextRevision(skidFrame, 600, rev => rev.Description = "With forklift pockets");

        // ---------------------------------------------------------------- change requests
        b.ChangeRequest(
            "Impeller erosion in abrasive service: change material to duplex",
            "Site reports from three installations show vane-tip erosion after 4000 h with 1.4408. Change to duplex 1.4517 (higher hardness, same casting process).",
            ChangeRequestStatus.Implemented, ChangeRequestPriority.High, "m.kowalski@example.com", 380, impeller, rotatingAssembly);
        b.ChangeRequest(
            "Add grout holes and lifting lugs to pump baseplate",
            "Installers cannot grout the baseplate and have no defined lifting points.",
            ChangeRequestStatus.Implemented, ChangeRequestPriority.Medium, "a.nowak@example.com", 270, baseplate, pumpUnit);
        b.ChangeRequest(
            "Mounting plate hole pattern for 4 kW drives",
            "Drive rating increased from 3 kW to 4 kW; the larger VFD frame does not fit the existing hole pattern.",
            ChangeRequestStatus.Implemented, ChangeRequestPriority.High, "p.zielinski@example.com", 330, mountingPlateLarge, powerSection);
        b.ChangeRequest(
            "Belt slip on drive pulley in wet conditions",
            "Upgrade lagging from rubber to ceramic to raise the friction coefficient.",
            ChangeRequestStatus.Implemented, ChangeRequestPriority.High, "k.wisniewska@example.com", 470, driveDrum, drivePulley);
        b.ChangeRequest(
            "Use C3 clearance for bearing 6306",
            "Proposal to reduce running temperature. Rejected: measured temperature is within limits, C3 not needed.",
            ChangeRequestStatus.Rejected, ChangeRequestPriority.Low, "t.lewandowski@example.com", 200, bearing6306);
        b.ChangeRequest(
            "Upgrade cabinet filter fan to 105 m³/h",
            "Rejected: thermal calculation shows 55 m³/h is sufficient up to 40 °C ambient.",
            ChangeRequestStatus.Rejected, ChangeRequestPriority.Medium, "p.zielinski@example.com", 410, filterFan, enclosureAssembly);
        b.ChangeRequest(
            "Pump shaft fatigue at coupling end",
            "Two shaft failures at the keyway on the coupling end. Change to duplex 1.4462 and enlarge the keyway fillet radius.",
            ChangeRequestStatus.Approved, ChangeRequestPriority.High, "m.kowalski@example.com", 590, pumpShaft, pumpShaftRevB, rotatingAssembly);
        b.ChangeRequest(
            "Coupling guard opening exceeds EN ISO 13857 reach distance",
            "Gap between guard and baseplate allows finger access to the rotating coupling.",
            ChangeRequestStatus.InReview, ChangeRequestPriority.Critical, "j.wojcik@example.com", 625, couplingGuard, couplingGuardRevB);
        b.ChangeRequest(
            "Add forklift pockets to skid base frame",
            "Customers request handling by forklift without a crane.",
            ChangeRequestStatus.Approved, ChangeRequestPriority.Medium, "a.nowak@example.com", 580, skidFrame, skidFrameRevB, pumpSkid);
        b.ChangeRequest(
            "PLC CPU end-of-life announcement",
            "Vendor announced end of sale in 18 months. Select a successor CPU and update the PLC rack.",
            ChangeRequestStatus.InReview, ChangeRequestPriority.High, "p.zielinski@example.com", 640, plcCpu, plcRack);
        b.ChangeRequest(
            "Cracked torque arm reported on site",
            "Crack at the bushing seat after 8 months. Root cause analysis needed.",
            ChangeRequestStatus.New, ChangeRequestPriority.High, "k.wisniewska@example.com", 655, torqueArm, driveUnit);
        b.ChangeRequest(
            "Second source for return idler rollers",
            "Single-source risk; qualify an alternative supplier with the same dimensions.",
            ChangeRequestStatus.New, ChangeRequestPriority.Low, "t.lewandowski@example.com", 660, returnIdler, conveyor);

        // ---------------------------------------------------------------- documents (front matter of corpus/synthetic)
        b.Document(
            "DOC-40001", "B", DocumentType.Manual, "DOC-40001-bps-2x4-iom-manual.md",
            "Booster pump skid BPS-2x4 — Installation, operation and maintenance manual",
            "ASM-10010", "ASM-10004", "ASM-10009", "ASM-10002");
        b.Document(
            "DOC-40002", "C", DocumentType.Datasheet, "DOC-40002-cpu-80-200-pump-datasheet.md",
            "Centrifugal pump CPU-80-200 — Datasheet",
            "ASM-10002", "ASM-10001", "MFG-20001", "MFG-20002", "MFG-20005", "PUR-30080", "PUR-30081", "PUR-30088");
        b.Document(
            "DOC-40003", "A", DocumentType.Procedure, "DOC-40003-mechanical-seal-replacement.md",
            "Mechanical seal replacement — Centrifugal pump CPU-80-200",
            "PUR-30088", "MFG-20004", "PUR-30089", "MFG-20003", "ASM-10002");
        b.Document(
            "DOC-40004", "A", DocumentType.Procedure, "DOC-40004-bearing-replacement-lubrication.md",
            "Bearing replacement and lubrication — Pump CPU-80-200 and conveyor BC-500",
            "PUR-30080", "PUR-30081", "PUR-30086", "PUR-30087", "PUR-30082", "ASM-10001", "ASM-10013", "ASM-10014");
        b.Document(
            "DOC-40005", "A", DocumentType.Procedure, "DOC-40005-shaft-alignment.md",
            "Shaft alignment of pump unit CPU-80-200 / 4 kW",
            "ASM-10004", "ASM-10003", "PUR-30093", "MFG-20010", "MFG-20011", "MFG-20012", "MFG-20013");
        b.Document(
            "DOC-40006", "B", DocumentType.Specification, "DOC-40006-control-cabinet-specification.md",
            "Control cabinet BPS-2x4 — Electrical specification",
            "ASM-10009", "ASM-10005", "ASM-10006", "ASM-10007", "ASM-10008", "MFG-20014", "PUR-30105", "PUR-30110", "PUR-30114", "PUR-30118", "PUR-30136");
        b.Document(
            "DOC-40007", "A", DocumentType.Specification, "DOC-40007-vfd-parameter-sets.md",
            "Variable frequency drive parameter sets — Pump skid BPS-2x4 and conveyor BC-500",
            "PUR-30114", "PUR-30115", "PUR-30094", "PUR-30095", "ASM-10006", "ASM-10016");
        b.Document(
            "DOC-40008", "B", DocumentType.Manual, "DOC-40008-bc-500-conveyor-manual.md",
            "Belt conveyor BC-500 — Installation, operation and maintenance manual",
            "ASM-10017", "ASM-10012", "ASM-10013", "ASM-10014", "ASM-10015", "ASM-10016", "PUR-30096", "PUR-30097", "PUR-30098", "PUR-30099");
        b.Document(
            "DOC-40009", "A", DocumentType.Procedure, "DOC-40009-belt-tracking-tensioning.md",
            "Belt tracking and tensioning — Belt conveyor BC-500",
            "ASM-10017", "ASM-10014", "PUR-30096", "PUR-30097", "PUR-30098", "PUR-30087");
        b.Document(
            "DOC-40010", "A", DocumentType.TestReport, "DOC-40010-bps-2x4-fat-report.md",
            "Factory acceptance test report — Booster pump skid BPS-2x4, serial 24-0117",
            "ASM-10010", "ASM-10004", "ASM-10002", "ASM-10009");
        b.Document(
            "DOC-40011", "A", DocumentType.Specification, "DOC-40011-tightening-torques.md",
            "Tightening torques for standard fasteners");
        b.Document(
            "DOC-40012", "A", DocumentType.Procedure, "DOC-40012-lockout-tagout-procedure.md",
            "Lockout/tagout procedure — Booster pump skid BPS-2x4 and belt conveyor BC-500",
            "ASM-10010", "ASM-10009", "ASM-10017", "ASM-10016", "PUR-30105", "PUR-30111", "PUR-30101", "PUR-30123", "PUR-30114", "PUR-30115");
        b.Document(
            "DOC-40013", "A", DocumentType.TestReport, "DOC-40013-pump-shaft-failure-analysis.md",
            "Failure analysis — Pump shaft fatigue at the coupling end, CPU-80-200",
            "MFG-20002", "ASM-10001", "ASM-10002", "ASM-10003", "PUR-30091");

        return b.Build();
    }

    /// <summary>Metric fasteners library: ISO 4017 hex screws, ISO 4762 socket screws, ISO 4032 nuts, ISO 7089 washers.</summary>
    private sealed class StandardParts
    {
        private static readonly int[] Sizes = [6, 8, 10, 12, 16, 20];
        private static readonly int[] Lengths = [12, 16, 20, 25, 30, 35, 40, 50, 60, 70, 80, 100];

        private readonly Dictionary<(int Size, int Length), Part> _bolts = [];
        private readonly Dictionary<(int Size, int Length), Part> _socketScrews = [];
        private readonly Dictionary<int, Part> _nuts = [];
        private readonly Dictionary<int, Part> _washers = [];

        public StandardParts(SeedBuilder b)
        {
            foreach (var size in Sizes)
            {
                foreach (var length in Lengths.Where(l => l >= 2 * size && l <= 10 * size))
                {
                    _bolts[(size, length)] = b.Purchased(
                        $"Hex head screw ISO 4017 M{size}x{length}-8.8 zinc flake",
                        "Fully threaded, property class 8.8");
                }

                _nuts[size] = b.Purchased($"Hex nut ISO 4032 M{size}-8 zinc flake");
                _washers[size] = b.Purchased($"Plain washer ISO 7089 {size} 200 HV zinc flake");
            }

            foreach (var size in new[] { 4, 5, 6, 8 })
            {
                foreach (var length in new[] { 10, 16, 20, 25 })
                {
                    _socketScrews[(size, length)] = b.Purchased(
                        $"Socket head cap screw ISO 4762 M{size}x{length}-12.9",
                        "Black oxide, property class 12.9");
                }
            }
        }

        public Part Bolt(int size, int length) => _bolts[(size, length)];

        public Part SocketScrew(int size, int length) => _socketScrews[(size, length)];

        public Part Nut(int size) => _nuts[size];

        public Part Washer(int size) => _washers[size];
    }
}
