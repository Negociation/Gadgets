# PairFree

Source: [PairFree](https://github.com/Omega-Destroyer/PairFree) (GPL-3.0). This application uses only public Bluetooth name facts and standard GATT behavior from that source.

## Implemented

The `PairFreeDeviceCatalog` catalog recognizes the models in the official PairFree tables (about 1,330 Bluetooth names). The longest name contained in the device name wins. Very short names match only when the brand is present or the Bluetooth name is exactly the model.

Each model receives its brand's icon key. If the brand PNG does not exist in `Assets/Devices`, the tile falls back to the generic icon (`generic-bluetooth`). JBL uses the `jbl` wordmark. PlayUp and PowerUp keep their original artwork.

The app also reads BLE battery service `0x180F` when Windows/GATT exposes it, and device identity from DIS `0x180A` when available. On Windows 10 Mobile, the separate Hands-Free patch also provides battery levels for classic headsets; see [MOBILE-ARCHITECTURE.md](MOBILE-ARCHITECTURE.md).

Catalog brands: 1MORE, Apple, Beats, Baseus, Beyerdynamic, Bose, Cambridge Audio, CMF, Dell, EarFun, Fairphone, Google/Pixel, Honor, Huawei, Jabra, KZ, Moondrop, Motorola, Nothing, OnePlus, OPPO, POCO, QCY, realme, Redmi, Samsung, Sennheiser, Skullcandy, Sony, Soundcore, SOUNDPEATS, Teufel, TOZO, Xiaomi, Yandex.

## JBL headphones

JBL headphones use the same `excelpoint` service as the speakers, with a different `AA 11` layout and different commands. Implemented:

- `JblHeadphoneCatalog` with models from the PairFree table (Tune, Live, Tour, Wave, Endurance, Quantum, RFL FLOW PRO, etc.).
- Information and battery in the Harman layout.
- Harman noise control written by JblTray: `AA 91` (noise cancellation, Ambient Aware, TalkThru, off).

Pending: 10-band equalizer, touch controls, Airoha RACE, Protocol 4 with a security step, Quantum serial, Avnera.

## Pending by brand

| Brand | Typical transport | Status |
|---|---|---|
| SOUNDPEATS, QCY, TOZO, Baseus | Proprietary BLE/RFCOMM | Catalog and standard battery only |
| Soundcore | OpenSCQ30 protocol | Pending |
| Galaxy Buds | Samsung SPP | Pending |
| Sony | Sony RFCOMM | Pending |
| Bose | RFCOMM / USB-C | Pending |
| AirPods / Beats | Apple channel | Pending on Windows |
| Nothing / CMF | Nothing BLE | Pending |
| Pixel Buds | Maestro | Pending |
| Other brands in the PairFree table | Varies | Pending |

## Pending logos

There is no PNG yet for: 1MORE, Apple, Beats, Baseus, Beyerdynamic, Bose, Cambridge Audio, CMF, Dell, EarFun, Fairphone, Google, Honor, Huawei, Jabra, KZ, Moondrop, Motorola, Nothing, OnePlus, OPPO, POCO, QCY, realme, Redmi, Samsung, Sennheiser, Skullcandy, Sony, Soundcore, SOUNDPEATS, Teufel, TOZO, Xiaomi, Yandex.

JBL, Nokia, Surface, and Edifier W820BT already have artwork.
