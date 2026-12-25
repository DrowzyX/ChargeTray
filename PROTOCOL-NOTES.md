# Примечания к протоколам

- Razer: форматы и USB‑ID сверены с публично описанными данными OpenRazer: [идентификаторы](https://github.com/openrazer/openrazer/blob/master/driver/razermouse_driver.h), [параметры запроса](https://github.com/openrazer/openrazer/blob/master/driver/razermouse_driver.c). В ChargeTray используется собственный опрос через Windows HID.
- AULA F108 Pro: исходный запрос батареи описан [здесь](https://github.com/meitar/aula-driver/blob/main/Sources/AulaKit/Hardware/WirelessAulaDevice.swift). Положение поля заряда и контрольная сумма проверены по записи реального Windows‑ответа пользовательского ресивера. Регрессионный тест содержит фиксированный обезличенный пакет.

### AJAZZ AJ159 Pro — issue #24 (experimental, 2.3.4)

The [Windows report](https://github.com/DrowzyX/ChargeTray/issues/24#issuecomment-8067589489)
shows 3151:402D, product AJAZZ 2.4G 8K, MI_02, FFFF:0002, IN/OUT 0, FEATURE 65.
The receiver ID is shared, so the model is not inferred from that ID.
Only request Rongyuan status (report 0, opcode F7). Use byte 3 for an online
mouse (byte 5 zero), never the keyboard level in byte 2. No charging flag inferred.
Protocol references: [BatteryTray](https://github.com/qu1ncky/BatteryTray/blob/main/src/providers/rongyuan.rs)
and [Battery](https://github.com/ahizechi/Battery/blob/main/src/drivers/rongyuan.cpp).
Tests use synthetic reports. On firmware ID1754_V303, verify the reading with the
mouse awake, then asleep and after reconnect. The OEM app shows only an icon.
