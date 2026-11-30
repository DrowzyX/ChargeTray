# ChargeTray 2.3.1 Preview — HID receivers & SONiX battery

## Fixed
- `0C45:FDFD` is now identified conservatively as a **SONiX 2.4G keyboard-family receiver**, not a mouse. It can correspond to AJAZZ AK820 Pro and other keyboard variants; VID:PID alone does not prove an exact product.
- `363C:ED00` recognized as AJAZZ 2.4G mouse-family receiver. Its specific power protocol remains unconfirmed and is not guessed.
- A single card per detected receiver, without showing each HID collection as a separate device.
- A scoped SONiX `20 01` battery read for `0C45:FDFD` only when the interface has FF60:0061, input=33 and output=33. Reuses strict checksum-validated SONiX frame decoding, rejects echoed/invalid/zero packets, and reports timeouts safely.
- Unknown charging flags for SONiX/AULA are **never** treated as confirmed charging.
- Adds tests for model classification and SONiX packet validation, plus Windows x64 single-file CI ZIP.

## Critical limits
- A valid SONiX reply is expected on some AK820-series 2.4G dongles, but the user's exact device and firmware have not been tested with ChargeTray.
- `363C:ED00` AJAZZ AJ200P series exposes vendor pages FFA0, FFDF, FFAA and FFB1, which differ from the documented AJ-series FFFF control protocol. Do not send unverified FEATURE/OUTPUT commands to this device; status stays **Нет данных** unless Windows provides a verified reading.
- AULA F108 Pro USB cable detection does not prove charging. Charging from a wall outlet cannot be seen over the PC USB bus. The application marks percentage-rise inference as approximate, not a confirmed status.

## Windows verification
1. Exit old ChargeTray. Extract the full 2.3.1 ZIP to a new folder.
2. Confirm `0C45:FDFD` appears once with a keyboard icon, `363C:ED00` once with a mouse icon.
3. Wake devices, press Refresh, inspect the developer report.
4. For `0C45:FDFD`, compare a returned percentage (if any) to OEM software. If no valid response arrives, it must stay **Нет данных**.
5. For AULA, compare USB from PC, unplugged, and power-bank/wall charging; only USB data detection is reliable without a charging flag.
6. Re-test Razer, Redragon, Xenta, tray, light/dark/RGB, and notifications.

## External protocol references
- https://github.com/ZGMFX01A/Wireless-Device-Battery-Monitor
- https://github.com/Aiacos/ajazz-control-center/blob/develop/docs/protocols/mouse/aj_series.md

Preview only — real-device verification is still required.
