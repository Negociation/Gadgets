# JBL Portable

Sources: [JBLControl](https://github.com/ffrafat/JBLControl) (MIT) and its notes `docs/PROTOCOL-FLIP7.md` / `docs/SUPPORTED_MODELS.md`.

## Transport

- GATT service `65786365-6C70-6F69-6E74-2E636F6D0000`
- Notifications `…0001`, writes `…0002`
- Frames `AA | cmd | len | payload`. Commands `92/96/97/98/99` use a 2-byte big-endian length.

## Application behavior

- Recognizes the models in JBLControl's `SUPPORTED_MODELS.md` (`JblPortableCatalog`) and the Charge, Flip, Xtreme, Boombox, Pulse, Go, Clip, Grip, and Tuner families by Bluetooth name.
- Icon: generic JBL wordmark. PlayUp and PowerUp keep their original artwork.
- Reads `AA 11 00` → `AA 12` (name, PID, battery, serial, firmware).
- Equalizer under Customize, in the **Advanced** section, using the native Windows 10 Mobile Equaliser chart: stepped bars, a line connecting the bands, a dB scale, and frequencies in Hz (maximum 800 px). Touching the chart changes the band.

| Family | Models | Read | Write |
|---|---|---|---|
| Bass/mid/treble | Charge 5, Flip 6, Pulse 5, Xtreme 3, Boombox 2/3 | `AA 6C 01 00` | `AA 6E`, category `C1` |
| 7-band parametric | Flip 7, Charge 6 | `AA 98 00 00` | `AA 97`, category `C2` |
| Levels | Xtreme 4, Go 4, Clip 5, Tuner 3 | `AA 98 00 00` | `AA 97`, integer levels |
| Protocol 4 | Boombox 4, Xtreme 5, Go 5, Grip, Essential 3 SE | feature `0E01` | `0E02` / `0E7F` |
| Information only | Charge 3/4, Flip 4/5, Pulse 3/4, original Boombox, Xtreme 2 | `AA 11` | No equalizer |

Charge 5, Charge 6, and Flip 7 are marked as verified in JBLControl. The other models follow the catalog and remain experimental.

## Pending

- Playtime Boost, Auracast, auto standby.
- GATT-over-BR/EDR when Windows hides the BLE service while A2DP is already connected.
