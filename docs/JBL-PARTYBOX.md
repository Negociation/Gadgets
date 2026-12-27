# JBL PartyBox

Source: [PROTOCOL.md](https://github.com/BaggaBruh/jbl-partybox-ha/blob/main/PROTOCOL.md) and `jbl_partybox/app/protocol.py`.

## Transport

Uses the same GATT service as the portable speakers. On Linux, the original repository uses GATT-over-BR/EDR (PSM 31) when classic A2DP is active. This application tries BLE GATT on the paired address.

## Implemented

- `JblPartyBoxCatalog` contains the products from the `PRODUCTS` table: PartyBox 710, 110, 310, 520, 720, Encore, Encore Essential, Encore 2, Encore Essential 2, Stage 320, Club 120, On-The-Go 2, and Ultimate.
- Information request `AA 11 00` (product `31`, battery `33`, serial `40`, firmware `41`, name `C1`).
- Volume 0–32, mute, bass boost, feedback tones, volume boost, panel lock, lights, and light pattern.
- Custom equalizer `AA 91` / `AA 93`; levels −2…+2 map to bytes `04`…`00`. Displayed with the native Equaliser chart in the Advanced section.
- Heartbeat `AA EA 00` every 5 seconds while the PartyBox page is open.

## Pending

- Static light color, karaoke, DJ.
- PSM 31 / ATT over classic Bluetooth on Windows.
- Renaming on the hardware (`AA 13 … C1`). The application already supports a local name.
