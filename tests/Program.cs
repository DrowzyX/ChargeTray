using ChargeTray;

int assertions = 0;
void Verify(bool ok, string scenario) {
    if (!ok) throw new Exception(scenario);
    assertions++;
    Console.WriteLine($"PASS  {scenario}");
}
var mouse = new Accessory("mouse", "Mouse", DeviceType.Mouse, "Bluetooth");
Verify((mouse with { Percent = 0 }).Low, "0% is a real reading and triggers an alert");
Verify((mouse with { Percent = 14 }).Low, "14% crosses the threshold");
Verify(!(mouse with { Percent = 15 }).Low, "15% does not cross the threshold");
Verify(!(mouse with { Percent = 10, Charging = true }).Low, "A charging device does not need an alert");
Verify(!mouse.Low && mouse.Reading == "Нет данных", "Missing readings never become zero");
Verify((mouse with { Level = Band.Low }).Low && !(mouse with { Level = Band.Low }).Reading.Contains('%'), "A coarse reading has no invented percentage");
Verify(!(mouse with { Level = Band.Low, Percent = 20 }).Low, "Exact readings take precedence");
Verify((mouse with { Percent = 100 }).Reading == "100%", "100% is accepted");
var alerts = new LowBatteryAlerts();
Verify(alerts.Check([mouse with { Percent = 12 }]).Length == 1, "First low reading alerts");
Verify(alerts.Check([mouse with { Percent = 11 }]).Length == 0, "Polling does not repeat an alert");
Verify(alerts.Check([]).Length == 0 && alerts.Check([mouse with { Percent = 10 }]).Length == 0, "Reconnect alone does not duplicate an alert");
Verify(alerts.Check([mouse with { Percent = 73 }]).Length == 0, "Recovered battery re-arms silently");
Verify(alerts.Check([mouse with { Percent = 13 }, mouse with { Key = "other", Percent = 3 }]).Length == 2, "Distinct devices alert independently");
var bt = new Accessory("bt-x", "Xbox Wireless Controller", DeviceType.Controller, "Bluetooth");
var raw = new Accessory("raw-x", "HID-совместимый игровой контроллер", DeviceType.Controller, "Windows Gaming Input", 100);
var xi = new Accessory("xi-x", "Геймпад 1", DeviceType.Controller, "XInput", Level: Band.Medium);
var merged = ControllerMerge.Merge([bt], [new(raw, 0x045e, 0x0B13)], []);
Verify(merged.Length == 1 && merged[0].Name == bt.Name && merged[0].Percent == 100, "One identifiable Xbox becomes one named card");
merged = ControllerMerge.Merge([bt], [new(raw, 0x045e, 0x0B13)], [xi]);
Verify(merged.Length == 1 && merged[0].Percent is null && merged[0].Level == Band.Medium, "XInput contradicting WGI 100% falls back to the status");
merged = ControllerMerge.Merge([bt with { Percent = 62 }], [new(raw, 0x045e, 0x0B13)], [xi]);
Verify(merged.Length == 1 && merged[0].Percent == 62, "Direct Bluetooth reading takes priority");
merged = ControllerMerge.Merge([bt], [], [xi]);
Verify(merged.Length == 1 && merged[0].Level == Band.Medium, "An unambiguous Xbox receives its XInput level");
Verify(ControllerMerge.Merge([bt], [new(raw, 0x1234, 0x0B13)], []).Length == 2, "Unrelated controller is not merged");
Verify(ControllerMerge.Merge([bt, bt with { Key = "bt-2" }], [], [xi]).All(a => a.Level is null), "No battery status assigned to an ambiguous Xbox");
Verify(ControllerMerge.CapacityPercent(false, 1000, 1000) is null, "A capacity report without battery status is ignored");
Verify(ControllerMerge.CapacityPercent(true, 200, 1000) == 20, "A valid battery report is converted to percent");
var request = RazerBatteryPacket.Query();
Verify(request.Length == 91 && request[0] == 0 && request[2] == 0xff &&
    request[6] == 2 && request[7] == 7 && request[8] == 0x80 && request[89] == 0x85, "Razer feature report layout and checksum");
Verify(RazerBatteryPacket.Percent(request) is null, "A request is not a successful Razer reply");
var reply = (byte[])request.Clone();
reply[1] = 2;
foreach (var (rawValue, percent) in new (byte, int)[] { (0,0), (128,50), (153,60), (255,100) }) {
    reply[10] = rawValue;
    Verify(RazerBatteryPacket.Percent(reply) == percent, $"Razer raw value {rawValue} scales to {percent}%");
}
reply[1] = 4;
Verify(RazerBatteryPacket.Percent(reply) is null, "A sleeping Razer device has no reading");
reply[1] = 2; reply[8] = 0x84;
Verify(RazerBatteryPacket.Percent(reply) is null, "An unrelated Razer reply is ignored");
Verify(RazerBatteryPacket.Percent(reply.AsSpan(1)) is null, "A truncated report is ignored");
var aula = AulaBatteryPacket.Query(65);
Verify(aula.Length == 65 && aula[0] == 0 && aula[1] == 0x20 && aula[2] == 1 && aula[32] == 0x21, "AULA Windows HID report ID and checksum");
var capture = new byte[33];
capture[1] = 0x20; capture[2] = 0x01; capture[4] = 0x64; capture[32] = 0x85;
Verify(AulaBatteryPacket.Percent(capture) == 100, "Exact AULA capture from the Windows receiver displays 100%");
Verify(AulaBatteryPacket.Percent(capture.AsSpan(1)) == 100, "AULA response without prepended report ID");
Verify(AulaBatteryPacket.Percent(capture.AsSpan(0, 32)) is null, "AULA truncated response is rejected");
Verify(AulaBatteryPacket.IsBatteryFrame(aula) && AulaBatteryPacket.Percent(aula) is null, "AULA echoed request is not a reading");
// SONiX 0C45:FDFD uses the same validated 20 01 packet family on FF60:0061;
// the reader additionally gates on VID/PID and exact HID report sizes.
Verify(AulaBatteryPacket.Query(33).Length == 33 && AulaBatteryPacket.Query(33)[32] == 0x21,
    "SONiX 33-byte 20 01 request contains checksum");
Verify(AulaBatteryPacket.Percent(new byte[33]) is null,
    "An all-zero SONiX HID report cannot become a battery percentage");
capture[4] = 60; capture[32] = 0x5d;
Verify(AulaBatteryPacket.Percent(capture) == 60, "AULA 60% comes from the charge field");
Verify(AulaBatteryPacket.StatusFingerprint(capture)?.Contains("AULA status[4..11]=0000000000000000") == true,
    "AULA diagnostic samples validated status bytes without guessing charging");
var capturedStatus = (byte[])capture.Clone();
capturedStatus[5] = 0x02;
capturedStatus[32] = 0x5f;
Verify(AulaBatteryPacket.StatusFingerprint(capturedStatus)?.Contains("0200000000000000") == true,
    "AULA status sample exposes potential cable changes for follow-up comparison");
capturedStatus[32] = 0;
Verify(AulaBatteryPacket.StatusFingerprint(capturedStatus) is null,
    "Bad checksum never leaks an unvalidated AULA status sample");
capture[4] = 1; capture[32] = 0x22;
Verify(AulaBatteryPacket.Percent(capture) == 1, "AULA 1% remains available for alerts");
capture[32] = 0xff;
Verify(AulaBatteryPacket.Percent(capture) is null, "Corrupted AULA checksum rejected");
capture[4] = 101; capture[32] = 0x86;
Verify(AulaBatteryPacket.Percent(capture) is null, "AULA value above 100 is rejected even with a good checksum");
capture[2] = 0x02; capture[4] = 60; capture[32] = 0x5e;
Verify(AulaBatteryPacket.Percent(capture) is null, "Unrelated AULA command rejected even with a good checksum");
Verify(WindowsBattery.Decode(128, 100) is null, "Windows desktop without a system battery is not shown");
Verify(WindowsBattery.Decode(255, 100) is null && WindowsBattery.Decode(0, 255) is null, "Unknown Windows battery does not become a percentage");
Verify(WindowsBattery.Decode(8, 95) is { Percent: 95, Charging: true, Type: DeviceType.SystemBattery }, "Charging laptop is identified separately");
Verify(WindowsBattery.Decode(4, 0) is { Low: true }, "Real low system battery is detected");
var model = RazerModels.Receivers.Single(d => d.Pid == 0x0083);
Verify(model.Transaction == 0xff && model.Matches(@"\\?\hid#vid_1532&pid_0083&mi_01#abc"), "Existing Basilisk receiver path stays supported");
Verify(!model.Matches(@"\\?\hid#vid_1532&pid_00830#abc") && !model.Matches(@"\\?\hid#vid_1234&pid_0083#abc"), "Vendor/product matching is exact");
Verify(RazerModels.Receivers.Select(r => r.Pid).Distinct().Count() == 31, "31 unique Razer receiver IDs");
Verify(RazerBatteryPacket.Query(0x3f)[2] == 0x3f && RazerBatteryPacket.Query(0x1f)[89] == 0x85, "Receiver-specific transaction selectors preserve payload checksum");
var now = new DateTime(2026, 11, 17, 0, 0, 0, DateTimeKind.Utc);
var aulaCache = new AulaReadingCache();
aulaCache.Record(78, now);
aulaCache.Record(null, now.AddSeconds(10));
Verify(aulaCache.Display(null, now.AddSeconds(10)) == (78, true), "AULA brief timeout retains explicitly stale reading");
Verify(aulaCache.Display(null, now.AddMinutes(3)) == (null, false), "AULA previous reading expires");
aulaCache.Record(79, now.AddSeconds(11));
Verify(aulaCache.Display(79, now.AddSeconds(11)) == (79, false) && aulaCache.Failures == 0, "AULA automatically recovers and resets backoff");
Verify(!(mouse with { Percent = 5, IsStale = true }).Low && !(mouse with { Percent = 5, IsStale = true }).HasCurrentReading, "Stale charge cannot cause alerts or enter live widgets");
var xentaConfirm = new XentaFrameConfirmation();
var time = new DateTime(2026, 11, 23, 0, 0, 0, DateTimeKind.Utc);
byte[] initialXenta = [0x03, 0x55, 0x40, 0x01, 100];
byte[] realXenta = [0x03, 0x55, 0x40, 0x01, 62];
Verify(xentaConfirm.Observe(initialXenta, time) is null, "One transient Xenta 100% frame is ignored");
Verify(xentaConfirm.Observe(realXenta, time.AddSeconds(2)) is null, "First valid Xenta level awaits confirmation");
Verify(xentaConfirm.Observe(realXenta, time.AddSeconds(4)) == 62, "Second Xenta level confirms percent");
Verify(XentaBatteryPacket.Percent([0x03, 0x55, 0x01, 0x00, 0x00]) is null, "Xenta link status is not a battery frame");
Verify(XentaBatteryPacket.Percent([0x03, 0x55, 0x40, 0x01, 0x00]) is null, "Xenta unknown zero is not a low-battery alarm");
Verify(XentaBatteryPacket.Percent([0x03, 0x55, 0x40, 0x01, 101]) is null, "Xenta value above 100 is rejected");
Verify(xentaConfirm.Observe(realXenta, time.AddSeconds(30)) is null, "Separated Xenta frames need fresh confirmation");
Verify(xentaConfirm.Observe(realXenta, time.AddSeconds(32)) == 62, "Valid report after timeout restores the battery level");
Verify(AccentTheme.TryParse("#3479EF", out var customColor) && customColor.R == 0x34 &&
    customColor.G == 0x79 && customColor.B == 0xEF, "Any 6-digit RGB hex color parses correctly");
Verify(!AccentTheme.TryParse("#GGCC11", out _) && !AccentTheme.TryParse("123", out _),
    "Invalid accent color settings are rejected");
Verify(AccentTheme.Rainbow(0).ToArgb() == AccentTheme.Rainbow(9000).ToArgb(),
    "Animated RGB loop repeats after nine seconds");
var prefs = new SettingsStore();
var profile = prefs.Device("test2:keyboard");
profile.Name = "Клавиатура пользователя";
profile.Pinned = true;
profile.AlertThreshold = 8;
var applied = prefs.Apply([new Accessory("test2:mouse", "Мышь", DeviceType.Mouse, "USB"),
    new Accessory("test2:keyboard", "Оригинальная клавиатура", DeviceType.Keyboard, "Bluetooth", 70)]);
Verify(applied.Length == 2 && applied[0].Name == "Клавиатура пользователя",
    "Custom name and pinned device ordering");
Verify(prefs.Threshold("test2:keyboard") == 8 && prefs.Threshold("test2:mouse") == 15,
    "Per-device alert threshold and default");
Verify(DeviceCatalog.TryGet("1D57:FA60", out var profileF) &&
    profileF.Name.Contains("1D57:FA60"), "Generic dongle does not assume ARDOR brand");
Verify(!DeviceCatalog.TryGet("FFFF:9999", out _), "Unknown VID/PID has no invented known model");
Verify(DeviceCatalog.TryGet("373E:001E", out var lamzu) &&
    DeviceCatalog.Type(lamzu, DeviceType.Keyboard) == DeviceType.Mouse &&
    lamzu.Name.Contains("Maya X", StringComparison.OrdinalIgnoreCase),
    "LAMZU Maya X 8K is a mouse even on composite HID with keyboard role");
Verify(DeviceCatalog.TryGet("0C45:0256", out var io68) &&
    DeviceCatalog.Type(io68, DeviceType.Mouse) == DeviceType.Keyboard &&
    io68.Name.Contains("Type 68", StringComparison.OrdinalIgnoreCase),
    "IO Type 68 magnetic keyboard receives a dedicated model profile");
Verify(DeviceCatalog.TryGet("A8A5:2255", out var sharedAjazz) &&
    !sharedAjazz.Name.Contains("AJ159", StringComparison.OrdinalIgnoreCase),
    "Shared YJX receiver does not falsely identify an AJ159 Pro");
Verify(DeviceCatalog.TryGet("1D57:FA60", out var sharedArdor) &&
    !sharedArdor.Name.Contains("ARDOR", StringComparison.OrdinalIgnoreCase),
    "Shared 1D57 receiver does not claim an unverified exact model");
Verify(DeviceCatalog.TryGet("0C45:FDFD", out var generic24G) &&
    DeviceCatalog.Type(generic24G, DeviceType.Mouse) == DeviceType.Keyboard &&
    !generic24G.Name.Contains("AK820", StringComparison.OrdinalIgnoreCase),
    "0C45:FDFD SONiX receiver is keyboard-class with no assumed exact model");
Verify(DeviceCatalog.TryGet("363C:ED00", out var ajazz24G) &&
    DeviceCatalog.Type(ajazz24G, DeviceType.Keyboard) == DeviceType.Mouse &&
    ajazz24G.Name.Contains("AJAZZ", StringComparison.OrdinalIgnoreCase),
    "363C:ED00 AJAZZ composite HID receiver classified as mouse");
Verify(ReleaseUpdates.IsNewer("v2.1.0", new Version(2, 0, 0)) &&
    !ReleaseUpdates.IsNewer("v1.4.0", new Version(2, 0, 0)),
    "GitHub release comparison detects only upgrades");
Verify(new BatteryHistory().Forecast("does-not-exist").Contains("Недостаточно"),
    "Battery lifetime estimation refuses insufficient data");
Verify(AccentTheme.CycleSeconds == 9, "Default RGB cycle speed stays compatible with earlier versions");
AccentTheme.SetCycleSeconds(5);
Verify(AccentTheme.CycleSeconds == 5 &&
    AccentTheme.Rainbow(0).ToArgb() == AccentTheme.Rainbow(5000).ToArgb(),
    "RGB preview remains smooth and periodic after selecting a custom cycle speed");
AccentTheme.SetCycleSeconds(9);
AccentTheme.SetSystemAccent(true);
Verify(AccentTheme.SystemAccentEnabled && !AccentTheme.RgbEnabled,
    "Windows accent option does not overwrite stored RGB color");
AccentTheme.Reset();
Verify(!AccentTheme.SystemAccentEnabled && !AccentTheme.RgbEnabled,
    "Reset restores previous default appearance");
var chargeTracker = new AulaPowerTracker();
var t0 = new DateTime(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);
chargeTracker.Observe(35, false, t0);
chargeTracker.Observe(35, false, t0.AddSeconds(50));
Verify(!chargeTracker.LikelyCharging, "Constant battery level cannot prove charging");
chargeTracker.Observe(36, false, t0.AddMinutes(3));
Verify(!chargeTracker.LikelyCharging, "Single rise must not trigger charging estimate");
chargeTracker.Observe(37, false, t0.AddMinutes(6));
Verify(chargeTracker.LikelyCharging, "Two spaced rises allow cautious charging estimate");
chargeTracker.Observe(37, true, t0.AddMinutes(7));
Verify(chargeTracker.LikelyCharging, "Stale report cannot increase charging evidence");
chargeTracker.Observe(36, false, t0.AddMinutes(9));
Verify(!chargeTracker.LikelyCharging, "Decrease clears tentative charging estimate");
chargeTracker.Observe(37, false, t0.AddMinutes(10));
chargeTracker.Observe(38, false, t0.AddMinutes(12));
chargeTracker.Observe(38, false, t0.AddMinutes(45));
Verify(!chargeTracker.LikelyCharging, "Old increase evidence eventually expires");
chargeTracker.Reset();
Verify(!chargeTracker.LikelyCharging, "Disconnect resets power inference");
chargeTracker.Observe(100, false, t0.AddMinutes(46));
Verify(!chargeTracker.LikelyCharging, "Full battery is not proof of ongoing charging");
var usbKeyboard = new Accessory("aula:f108-pro", "AULA F108 Pro", DeviceType.Keyboard,
    "Донгл 2,4 ГГц", 98, Detail: "USB подключён · зарядка не подтверждена",
    IsStale: true, UsbConnected: true);
Verify(usbKeyboard.UsbConnected && !usbKeyboard.Charging && usbKeyboard.IsStale,
    "USB cable presence must not incorrectly claim charging");
var personalized = new SettingsStore().Apply([usbKeyboard]);
Verify(personalized.Length == 1 && personalized[0].UsbConnected && !personalized[0].Charging,
    "Custom device names preserve the independent USB status");
Verify(DeviceCatalog.TryGet("062A:38CC", out var combo) && 
    combo.Type == "Keyboard", "Generic 062A:38CC combo receiver is recognized");
Verify(DeviceCatalog.TryGet("A8A5:2255", out var yjx) &&
    yjx.Type == "Mouse", "YJX A8A5:2255 receiver is classified as mouse");
Verify(ArdorFuryBatteryPacket.Percent([0x03, 0x00, 0x40, 0x33, 0x07]) == 50,
    "ARDOR Fury V2 captured 0x33 HID status means 50 percent");
Verify(ArdorFuryBatteryPacket.Percent([0x03, 0x00, 0x40, 0x73, 0x08]) == 75,
    "ARDOR Fury V2 captured 0x73 HID status means 75 percent");
Verify(ArdorFuryBatteryPacket.Percent([0x03, 0x00, 0x40, 0x13, 0x0A]) == 25 &&
    ArdorFuryBatteryPacket.Percent([0x03, 0x00, 0x40, 0xF3, 0x0A]) == 100,
    "ARDOR Fury V2 tier mapping includes 25 and 100 percent");
Verify(ArdorFuryBatteryPacket.Percent([0x03, 0x55, 0x40, 0x73, 0x08]) is null &&
    ArdorFuryBatteryPacket.Percent([0x03, 0x00, 0x40, 0x72, 0x08]) is null,
    "ARDOR parser rejects unrelated receiver models and statuses");
var ardorConfirm = new XentaFrameConfirmation();
var ardorT = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
Verify(ardorConfirm.Observe([0x03, 0x00, 0x40, 0x73, 0x08], ardorT) is null &&
    ardorConfirm.Observe([0x03, 0x00, 0x40, 0x73, 0x09], ardorT.AddSeconds(2)) == 75,
    "ARDOR requires two same-tier passive frames even if last byte changes");
byte[] unknownXenta = [0x03, 0x00, 0x40, 0xF3, 0x0A];
Verify(XentaBatteryPacket.Percent(unknownXenta) is null,
    "Unverified Xenta F3 status never reports 10 percent");
Verify(XentaBatteryPacket.RejectionReason(unknownXenta).Contains("0xF3") &&
    XentaBatteryPacket.RejectionReason(unknownXenta).Contains("0x0A"),
    "Xenta diagnostic explains the unrecognized F3 status");
Verify(XentaBatteryPacket.RejectionReason([0x03, 0x55, 0x40, 0x01, 62])
    .Contains("валидный"), "Valid Xenta packet is recognized");
var intelligenceTime = new DateTime(2026, 11, 24, 19, 0, 0, DateTimeKind.Utc);
var deviceForBridge = new Accessory("community:A8A5:2255", "Wireless Mouse", DeviceType.Mouse,
    "USB / ресивер", 44);
var chosenBridge = BatterySourceResolver.Resolve([deviceForBridge], [
    new BatteryObservation("community:A8A5:2255", 76, intelligenceTime.AddSeconds(-10),
        "Vendor Bridge", false, 95)
], intelligenceTime);
Verify(chosenBridge[0].Percent == 76 && chosenBridge[0].ReadingSource == "Vendor Bridge",
    "Opted-in fresh vendor observation can override a native reading");
var oldBridge = BatterySourceResolver.Resolve([deviceForBridge], [
    new BatteryObservation("community:A8A5:2255", 99, intelligenceTime.AddMinutes(-5),
        "Vendor Bridge", true, 95)
], intelligenceTime);
Verify(oldBridge[0].Percent == 44 && !oldBridge[0].Charging,
    "Stale vendor observations cannot change the device state");
var unknownBridge = BatterySourceResolver.Resolve([deviceForBridge], [
    new BatteryObservation("community:UNKNOWN", 100, intelligenceTime, "Vendor Bridge", true, 95)
], intelligenceTime);
Verify(unknownBridge.Length == 1 && unknownBridge[0].Percent == 44,
    "Vendor bridge cannot create phantom devices");
Verify(BatterySourceResolver.Choose("test", [
    new BatteryObservation("test", 999, intelligenceTime, "Vendor Bridge", true, 95)
], intelligenceTime) is null, "Invalid vendor percent is rejected");
var labBefore = ProtocolLab.Capture([deviceForBridge],
    ["Bluetooth AA:BB:CC:DD:EE:FF", @"HID\VID_1234&PID_5678"], intelligenceTime);
var labAfter = ProtocolLab.Capture([deviceForBridge with { Percent = 77 }],
    ["USB | HID device"], intelligenceTime.AddMinutes(1));
var labChanges = ProtocolLab.Compare(labBefore, labAfter);
Verify(labChanges.Changes.Any(x => x.Contains("44%") && x.Contains("77%")),
    "Protocol Lab compares battery changes");
Verify(!ProtocolLab.ExportJson(labChanges).Contains("AA:BB:CC:DD:EE:FF") &&
    !ProtocolLab.ExportJson(labChanges).Contains(@"HID\VID_1234"),
    "Protocol Lab redacts MAC addresses and instance paths");
var investigation = new DeviceInvestigation();
for (int i = 0; i < 45; i++)
    investigation.Observe([
        new Accessory("test:mouse", "Test Mouse", DeviceType.Mouse,
            "USB / ресивер", i % 100)
    ], [], new DateTime(2026, 11, 25, 12, 0, 0, DateTimeKind.Utc).AddSeconds(i * 20));
Verify(investigation.Count == 36, "Investigation keeps only 36 observations in memory");
Verify(investigation.Report().Contains("Опросов: 36") &&
    investigation.Report().Contains("Test Mouse"), "One-click diagnostic report includes bounded poll history");
var hint = HidCompatibilityHints.Describe([
    new HidCompatibilityHints.Interface("25A7:FA07", "01", "07", 0xFF02, 0x0002, 0, 0, 17),
    new HidCompatibilityHints.Interface("1D57:FA60", "02", "04", 0x000B, 0x0000, 0, 0, 132)
]);
Verify(hint.Contains("FEATURE=17") && hint.Contains("25A7:FA07") &&
    hint.Contains("1D57:FA60"), "Report identifies promising HID collections without inferring a battery percentage");
Verify(DeviceCatalog.TryGet("25A7:FA07", out var stormProfile) &&
    DeviceCatalog.Type(stormProfile, DeviceType.Keyboard) == DeviceType.Mouse,
    "25A7:FA07 is a mouse even when Windows reports a Keyboard HID role");
Verify(stormProfile.Name.Contains("Redragon", StringComparison.OrdinalIgnoreCase),
    "25A7:FA07 identifies Redragon family and remains unambiguous in diagnostics");
Verify(RedragonPowerPacket.MatchesReceiverPath(@"\\?\hid#vid_25a7&pid_fa07&mi_01#receiver") &&
    RedragonPowerPacket.MatchesReceiverPath(@"\\?\hid#vid_25a7&pid_fa08&mi_01#receiver"),
    "Redragon receiver matcher accepts both supported hardware IDs");
Verify(!RedragonPowerPacket.MatchesReceiverPath(@"\\?\hid#vid_25a7&pid_fa070&mi_01#receiver") &&
    !RedragonPowerPacket.MatchesReceiverPath(@"\\?\hid#vid_25a7&pid_fa09&mi_01#receiver") &&
    !RedragonPowerPacket.MatchesReceiverPath(@"\\?\hid#vid_1532&pid_fa07&mi_01#receiver"),
    "Redragon matcher rejects lookalike or unrelated receivers");
// LAMZU Maya X Aurora 0x83: only verified power frames can show a percentage.
Verify(LamzuBatteryPacket.Query().Length == 65 &&
    LamzuBatteryPacket.Query()[3] == 2 &&
    LamzuBatteryPacket.Query()[4] == 2 &&
    LamzuBatteryPacket.Query()[6] == 0x83,
    "LAMZU battery command is scoped to Aurora GetPower 0x83");
var lamzuFrame = new byte[65];
lamzuFrame[1] = 0xA1; lamzuFrame[4] = 2; lamzuFrame[6] = 0x83;
lamzuFrame[7] = 1; lamzuFrame[8] = 73;
Verify(LamzuBatteryPacket.Decode(lamzuFrame) is { Percent: 73, Charging: true },
    "LAMZU 65-byte response decodes charge and exact percentage");
lamzuFrame[7] = 0;
Verify(LamzuBatteryPacket.Decode(lamzuFrame) is { Percent: 73, Charging: false },
    "LAMZU charging is false only when hardware reports the flag");
lamzuFrame[8] = 0;
Verify(LamzuBatteryPacket.Decode(lamzuFrame) is null,
    "LAMZU disconnected mouse must not appear as zero percent");
lamzuFrame[8] = 101;
Verify(LamzuBatteryPacket.Decode(lamzuFrame) is null,
    "LAMZU percent outside 1..100 is rejected");
lamzuFrame[8] = 73; lamzuFrame[6] = 0;
Verify(LamzuBatteryPacket.Decode(lamzuFrame) is null,
    "LAMZU response with unrelated command is rejected");
byte[] lamzuNoReportId = new byte[64];
lamzuNoReportId[0] = 0xA1; lamzuNoReportId[3] = 2;
lamzuNoReportId[5] = 0x83; lamzuNoReportId[6] = 0; lamzuNoReportId[7] = 64;
Verify(LamzuBatteryPacket.Decode(lamzuNoReportId) is { Percent: 64, Charging: false },
    "LAMZU input without report ID is supported");
Verify(LamzuBatteryPacket.Decode(LamzuBatteryPacket.Query()) is null,
    "LAMZU request echoed by receiver never counts as battery response");
// Redragon 25A7:FA07 - authenticated GetPower; never fabricate the OEM percentage.
Verify(Convert.ToHexString(RedragonPowerPacket.Query()) ==
    "0804000000000000000000000000000049", "GetPower request has known safe command and checksum");
byte[] r40 = Convert.FromHexString("0904000000020400000000000000000042");
Verify(RedragonPowerPacket.Decode(r40) is { Percent: 40, Charging: false },
    "17-byte FF01 GetPower response decodes verified 40% battery");
byte[] r80 = Convert.FromHexString("090400000002080000000000000000003E");
Verify(RedragonPowerPacket.Decode(r80) is { Percent: 80, Charging: false },
    "Areson FA07 battery unit is 10 percent");
byte[] chargingR40 = Convert.FromHexString("0904000000020401000000000000000041");
Verify(RedragonPowerPacket.Decode(chargingR40) is { Percent: 40, Charging: true },
    "Charging status only comes from validated GetPower reply");
var tampered = (byte[])r40.Clone(); tampered[16] = 0;
Verify(RedragonPowerPacket.Decode(tampered) is null,
    "Corrupted Redragon checksum must not show a battery");
var wrongStatus = (byte[])r40.Clone(); wrongStatus[2] = 3;
Verify(RedragonPowerPacket.Decode(wrongStatus) is null,
    "Unconfirmed Redragon packet status must not show a battery");
var wrongLevel = (byte[])r40.Clone(); wrongLevel[6] = 99;
Verify(RedragonPowerPacket.Decode(wrongLevel) is null,
    "Invalid 99 tens-of-percent cannot be accepted");
// Issue #24 screenshot: 3151:402D is an AJAZZ 2.4G 8K mouse,
// despite Windows enumerating a composite HID keyboard interface.
Verify(DeviceCatalog.TryGet("3151:402D", out var ajazz8k) &&
    DeviceCatalog.Type(ajazz8k, DeviceType.Keyboard) == DeviceType.Mouse &&
    ajazz8k.Name.Contains("AJAZZ", StringComparison.OrdinalIgnoreCase),
    "3151:402D is identified as AJAZZ 2.4G 8K mouse");
var ajazzKeyboardInterface = new HidInput.Input("ajazz:keyboard", DeviceType.Keyboard,
    "AJAZZ 2.4G 8K", "USB / ресивер", "3151:402D", null);
var ajazzMouseInterface = ajazzKeyboardInterface with {
    Instance = "ajazz:mouse", Type = DeviceType.Mouse
};
Verify(CommunityDevices.Type(ajazzKeyboardInterface) == DeviceType.Mouse,
    "3151:402D mouse role takes precedence over Windows composite keyboard and a stale local profile");
var ajazzCards = CommunityDevices.Identify([ajazzKeyboardInterface, ajazzMouseInterface],
    new HashSet<string>());
Verify(ajazzCards.Length == 1 && ajazzCards[0].Type == DeviceType.Mouse &&
    ajazzCards[0].Percent is null && ajazzCards[0].Name.Contains("AJAZZ"),
    "3151:402D shows one mouse card without fabricating a battery percentage");
var ajRequest = AjazzBatteryPacket.Query();
Verify(ajRequest.Length == 65 && ajRequest[0] == 0 && ajRequest[1] == 0xF7 &&
    ajRequest.Skip(2).All(x => x == 0), "AJAZZ status request only");
Verify(AjazzBatteryPacket.Matches("AJAZZ 2.4G 8K", 0xFFFF, 2, 0, 0, 65) &&
    !AjazzBatteryPacket.Matches("AJAZZ 2.4G 8K", 0xFFFF, 1, 4, 0, 0) &&
    !AjazzBatteryPacket.Matches("Other", 0xFFFF, 2, 0, 0, 65), "AJAZZ collection and product gate");
var ajFrame = new byte[65];
Verify(AjazzBatteryPacket.Decode(ajFrame) is null && AjazzBatteryPacket.Decode(ajRequest) is null,
    "Empty or echoed AJAZZ status has no charge");
ajFrame[2] = 90; ajFrame[3] = 63; ajFrame[4] = 1; ajFrame[6] = 1;
Verify(AjazzBatteryPacket.Decode(ajFrame) == 63 && AjazzBatteryPacket.Decode(ajFrame[..6]) is null,
    "AJAZZ mouse slot only, full reports required");
foreach (var (index, value) in new[] { (0,1), (1,143), (3,0), (3,101), (5,1) }) {
    var badAj = (byte[])ajFrame.Clone();
    badAj[index] = (byte)value;
    Verify(AjazzBatteryPacket.Decode(badAj) is null, "Reject foreign, invalid or offline AJAZZ frame");
}
Verify(CommunityDevices.Label(ajazzKeyboardInterface with { Hardware = "05AC:024F", Name = "ZERO2-2.4G" })
    == "ZERO2-2.4G", "ZERO2 must not be labelled AULA F108 Pro");
const string ajPath = @"\\?\HID#VID_3151&PID_402D&MI_02";
Verify(AjazzBatteryPacket.IsInterface(ajPath + "#private") &&
    AjazzBatteryPacket.IsInterface(ajPath + "&Col01#private") &&
    !AjazzBatteryPacket.IsInterface(ajPath + "0#private") &&
    !AjazzBatteryPacket.IsInterface(ajPath.Replace("3151","2151") + "#private"),
    "Only AJAZZ MI_02, with or without a collection suffix");
ajFrame[6] = 6;
Verify(AjazzBatteryPacket.Decode(ajFrame) == 63, "Command readiness does not invalidate the mouse level");
var ajCard = AjazzBatteryPacket.Apply(ajazzCards[0], AjazzBatteryPacket.Decode(ajFrame), "MI_02 0xF7");
Verify(ajCard.Percent == 63 && ajCard.Key == ajazzCards[0].Key &&
    BatterySourceResolver.Resolve([ajCard], [], DateTime.UtcNow).Single().ReadingSource == "HID / Rongyuan 0xF7",
    "Rongyuan status reaches the original mouse card and journal");
Verify(AjazzBatteryPacket.Apply(ajazzCards[0], null, "offline").Detail == "offline" &&
    AjazzBatteryPacket.Apply(ajCard, null, "offline").Percent == 63,
    "Expose diagnostics without discarding independent readings");
ajFrame[5] = 1;
Verify(AjazzBatteryPacket.Rejection(ajFrame).Contains("спит") &&
    AjazzBatteryPacket.Rejection(new byte[65]).Contains("пустой"), "Offline and empty replies are distinct");
var ajReport = DiagnosticReport.Developer("2.3.5", "Windows", null, [ajCard],
    ["AJAZZ | 3151:402D | MI_02 0xF7: GetFeature: ошибка Windows 5", "WGI | private"], [],
    [ajazzKeyboardInterface, ajazzMouseInterface],
    [(ajPath + "#private", new RazerReceiver.Caps(2, 0xffff, 0, 0, 65))]);
Verify(ajReport.Contains("MI_02 0xF7: GetFeature") && ajReport.Contains("Rongyuan") &&
    !ajReport.Contains("Нет подробных ответов") && !ajReport.Contains("private"),
    "Issue #24: developer report includes status and excludes HID paths");
var redragonComposite = new HidInput.Input("test", DeviceType.Keyboard, "2.4G Wireless Receiver",
    "USB / ресивер", "25A7:FA07", null);
Verify(CommunityDevices.Type(redragonComposite) == DeviceType.Mouse,
    "Known Redragon mouse is not misclassified when Windows exposes Keyboard first");
Verify(CommunityDevices.Identify([redragonComposite], new HashSet<string>())[0].Type == DeviceType.Mouse,
    "Community fallback preserves Mouse type");
// Preview releases must be discoverable even when GitHub /latest points to an old stable.
using (var releaseJson = System.Text.Json.JsonDocument.Parse("""
[
 {"tag_name":"v2.2.2","html_url":"https://github.com/DrowzyX/ChargeTray/releases/tag/v2.2.2",
  "draft":false,"assets":[{"name":"ChargeTray-2.2.2-win-x64.zip",
  "browser_download_url":"https://github.com/DrowzyX/ChargeTray/releases/download/v2.2.2/ChargeTray-2.2.2-win-x64.zip"}]},
 {"tag_name":"v2.3.0-preview.1","html_url":"https://github.com/DrowzyX/ChargeTray/releases/tag/v2.3.0-preview.1",
  "draft":false,"assets":[{"name":"ChargeTray-2.3.0-preview-win-x64.zip",
  "browser_download_url":"https://github.com/DrowzyX/ChargeTray/releases/download/v2.3.0-preview.1/ChargeTray-2.3.0-preview-win-x64.zip"}]}
]
""")) {
    Verify(ReleaseUpdates.SelectBest(releaseJson.RootElement)?.Tag == "v2.3.0-preview.1",
        "Updater selects newer previews when /latest would omit them");
}
Console.WriteLine($"{assertions} checks passed.");
