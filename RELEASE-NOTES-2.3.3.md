# ChargeTray 2.3.3 Preview — AJAZZ 2.4G 8K mouse detection

Fixes [Issue #24](https://github.com/DrowzyX/ChargeTray/issues/24#issuecomment-7991115237) reporting **AJAZZ 2.4G 8K (3151:402D)** incorrectly displayed as a **Keyboard**.

## Changes
- Add `3151:402D` as a known AJAZZ 2.4G 8K **Mouse** receiver.
- Prefer the explicit Mouse classification for this exact ID even if Windows reports the composite keyboard interface first or a prior local device profile assigned Keyboard.
- Keep a single mouse card when Windows enumerates keyboard and mouse collections of one receiver.
- Add regression tests for name, type, duplicate prevention, and no fabricated battery percentage.
- Continue all existing features and supported battery readers from 2.3.2.

## Current limitation
The screenshot confirms VID:PID and mouse role, **not** a battery protocol. This update does not claim that `3151:402D` battery percentage is supported. A fresh extended HID diagnostic report and a verified vendor response are required before implementing a model-specific battery query. The exact product model and firmware can also matter.

## Test checklist
1. Exit all old `ChargeTray.exe` processes, extract this preview into a fresh folder and start it.
2. Open diagnostics and verify **ChargeTray 2.3.3**.
3. Attach the AJAZZ 2.4G 8K receiver `3151:402D` and confirm a **Mouse** icon and only one device card.
4. Unplug/replug the dongle, restart the app, and ensure the type remains Mouse.
5. The percentage must show `Нет данных` until the device provides a validated reading. Please post a developer report and an OEM screenshot if it remains unsupported.
6. Confirm other devices, notifications, themes and Dynamic Island behave normally.

This is a **Preview** release: CI can verify compilation and unit tests, not the physical AJAZZ receiver.
