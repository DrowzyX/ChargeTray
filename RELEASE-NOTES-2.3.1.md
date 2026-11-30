# ChargeTray 2.3.1 Preview — AJAZZ / 2.4G HID recognition

## Changes
- Recognize composite USB/HID receiver `363C:ED00` as **AJAZZ 2.4G Wireless Receiver**, with mouse as the display role even when Windows reports additional keyboard collections.
- Recognize `0C45:FDFD` conservatively as a **generic 2.4G Wireless Receiver**, not as a claimed specific product model.
- Preserve one device card per VID:PID instead of one card per HID collection.
- Add regression tests for the two IDs and keyboard/mouse ambiguity.
- Build an x64 self-contained ZIP using the existing Windows CI job.

## Battery limitation
The user report lists FF60:0061, FF59:0061, FFFF:0001 and FFA0/FFDF/FFAA vendor-specific HID collections but **no confirmed battery response**. Sizes and usage pages alone do not prove a battery format. This update intentionally leaves the battery reading as **Нет данных** until a model-specific, verified, safe reader is available. It does **not** send speculative output or feature reports.

## Test checklist on Windows
1. Exit the old ChargeTray process and run the 2.3.1 preview from a separate extracted folder.
2. Connect `0C45:FDFD` and `363C:ED00` and verify their names and Mouse glyphs.
3. Disconnect/reconnect each receiver and verify there is one card per dongle, with no transient phantom percentages.
4. Switch themes and open Device Hub/Island, confirm no clipping and correct colors.
5. Check the extended diagnostic report; battery is shown as unavailable unless a verified source (such as Windows Bluetooth battery service) reports it.
6. Confirm other known devices (AULA, Razer, Redragon) still work.

This is a **preview**, not hardware-verified support for these battery protocols.
