# ChargeTray 2.3.2 Preview — community device compatibility

This preview consolidates the actual GitHub Issues [#1](https://github.com/DrowzyX/ChargeTray/issues/1), [#18](https://github.com/DrowzyX/ChargeTray/issues/18), [#22](https://github.com/DrowzyX/ChargeTray/issues/22), [#23](https://github.com/DrowzyX/ChargeTray/issues/23), [#24](https://github.com/DrowzyX/ChargeTray/issues/24), and [#25](https://github.com/DrowzyX/ChargeTray/issues/25). Issues are reports, not branches.

## Implemented
- **LAMZU Maya X 8K (`373E:001E`)** recognized as Mouse even when Windows reports its composite receiver as Keyboard.
- **LAMZU Aurora battery reading:** add a model-gated `FFFF:0000`, `MI_02`, 65-byte HID FEATURE reader using the documented Aurora `0x83` power query. Accept only status-marked replies with percentage 1..100 and charging flag 0/1. Reject invalid frames, stale/reconnected receiver replies and the dongle's disconnected zero. Calls are bounded with a worker guard so timeouts don't accumulate. This is a new code path and **must be verified on a real Maya X 8K**.
- **IO Type 68 Magnetic WH keyboard (`0C45:0256`)** now has a specific identity and keyboard icon.
- More descriptive HID diagnostics for LAMZU, IO Type 68, AJAZZ `363C:ED00`, YJX `A8A5:2255`.
- Tests for role classification and LAMZU packet acceptance/rejection. Existing RGB, Dynamic Island, profiles, Windows/BLE, Razer/AULA/Redragon readers remain intact.

## Open compatibility limitations — do not claim these devices now report percent
- **AJAZZ `A8A5:2255` (Issue #25):** a YJX-family receiver already recognized. Exact AJAZZ model/firmware and battery reply are unknown. No speculative command is sent.
- **AJAZZ 159 Pro / Nullify Zero (Issue #24):** the issue contains no actual VID:PID or diagnostic report. Cannot attach a safe model-specific reader until device identifiers are supplied; published AJ159 variants use multiple different chipsets/protocols.
- **Smartbuy SBK755DK (Issue #23):** only a screenshot and a product model were provided; the necessary exact VID:PID and battery protocol remain unverified.
- **Lunacy headset (Issue #22):** model, connection type, and battery interface are absent. A USB audio dongle with no exposed battery interface cannot be decoded by a generic HID lookup. Bluetooth may report a battery percentage only when Windows/device expose it.
- **ARDOR Fury V2 `1D57:FA60` (Issue #1):** supports verified passive tier reports on `000A:0000 IN=5`: ST=13/33/73/F3 = 25/50/75/100%. Requires two matching tiers within 12 seconds, accepts different trailing bytes, 45-second freshness limit. This protocol was validated on Fury V2 by an independent project; **other devices sharing this VID:PID may use different formats**. Original numeric parser remains for other documented packets.
- **Keyboard `258A:0049` (Issue #1):** identification only; battery packet not confirmed.
- **AJAZZ `363C:ED00` and SONiX `0C45:FDFD` (Issue #18):** recognized in 2.3.1; battery support for `363C:ED00` remains unverified, SONiX works only with a valid checksummed `20 01` reply.

## How to verify
1. Exit every old `ChargeTray.exe` process. Unzip the Windows x64 release to a new folder; run `ChargeTray.exe`.
2. Verify version **2.3.2** in Diagnostics.
3. Check that the **LAMZU Maya X 8K** shows **Mouse** and appears only once. Compare any battery % and charging indication against the Aurora OEM app, and test wake/sleep/reconnect.
4. Check **IO Type 68 Magnetic WH** shows **Keyboard**.
5. On still-unsupported devices use **Copy developer report** and post the precise model, VID:PID, connection mode and (if possible) OEM battery reading. Never post raw HID paths, serials or MAC addresses.
6. Verify dark/light/RGB, tray and island. Reports and local settings are not automatically uploaded.

## Reference
LAMZU protocol derived from [BatteryHub's LAMZU driver](https://github.com/maoleng/Wireless-Device-Battery-Monitor/blob/main/src/drivers/lamzu.cpp), which cites the vendor Aurora web driver. The specific user's mouse has not yet been hardware-tested.

ARDOR Fury V2 passive tier decoding is supported by [hardware-observed protocol documentation](https://github.com/maoleng/Wireless-Device-Battery-Monitor/blob/main/docs/ardor_fury_v2.md); not yet validated on every Fury firmware.

**Preview**: GitHub CI compile/tests do not replace physical device validation.
