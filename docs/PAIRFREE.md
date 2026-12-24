# PairFree

Fonte: [PairFree](https://github.com/Omega-Destroyer/PairFree) (GPL-3.0). Este aplicativo **não copia** o código GPL. Só usa fatos públicos de nomes Bluetooth e o que já é padrão GATT.

## Implementado agora

O catálogo `PairFreeDeviceCatalog` reconhece os modelos das tabelas oficiais do PairFree (cerca de 1.330 nomes Bluetooth). O nome mais longo contido no nome do aparelho vence. Nomes curtos demais só valem com a marca no nome ou se o nome Bluetooth for exatamente o modelo.

Cada modelo recebe a chave de ícone da marca. Enquanto o PNG da marca não existir em `Assets/Devices`, o tile cai no ícone genérico (`generic-bluetooth`). JBL continua com o wordmark `jbl`. PlayUp e PowerUp mantêm a arte original.

Também há bateria BLE `0x180F` quando o Windows/GATT expõe, e identidade DIS `0x180A` quando existir.

Marcas do catálogo: 1MORE, Apple, Beats, Baseus, Beyerdynamic, Bose, Cambridge Audio, CMF, Dell, EarFun, Fairphone, Google/Pixel, Honor, Huawei, Jabra, KZ, Moondrop, Motorola, Nothing, OnePlus, OPPO, POCO, QCY, realme, Redmi, Samsung, Sennheiser, Skullcandy, Sony, Soundcore, SOUNDPEATS, Teufel, TOZO, Xiaomi, Yandex.

## JBL Headphones (além dos alto-falantes)

Os fones JBL usam o mesmo serviço `excelpoint`, mas o layout de `AA 11` e os comandos são outros. Implementado:

- Catálogo `JblHeadphoneCatalog` com os modelos da tabela PairFree (Tune, Live, Tour, Wave, Endurance, Quantum, RFL FLOW PRO, etc.)
- Informação e bateria no layout Harman
- Controle de ruído Harman gravado pelo JblTray: `AA 91` (NC, Ambient Aware, TalkThru, desligado)

Pendente: equalizer de 10 bandas, toque, Airoha RACE, Protocol 4 com passo de segurança, Quantum serial, Avnera.

## Pendente por marca

| Marca | Transporte típico | Estado |
|---|---|---|
| SOUNDPEATS, QCY, TOZO, Baseus | BLE/RFCOMM próprio | só catálogo + bateria padrão |
| Soundcore | protocolo OpenSCQ30 | pendente |
| Galaxy Buds | SPP Samsung | pendente |
| Sony | RFCOMM Sony | pendente |
| Bose | RFCOMM / USB-C | pendente |
| AirPods / Beats | canal Apple | pendente no Windows |
| Nothing / CMF | BLE Nothing | pendente |
| Pixel Buds | Maestro | pendente |
| Demais marcas da tabela PairFree | varia | pendente |

## Logos pendentes

Ainda não há PNG para: 1MORE, Apple, Beats, Baseus, Beyerdynamic, Bose, Cambridge Audio, CMF, Dell, EarFun, Fairphone, Google, Honor, Huawei, Jabra, KZ, Moondrop, Motorola, Nothing, OnePlus, OPPO, POCO, QCY, realme, Redmi, Samsung, Sennheiser, Skullcandy, Sony, Soundcore, SOUNDPEATS, Teufel, TOZO, Xiaomi, Yandex.

JBL, Nokia, Surface e Edifier W820BT já têm arte.
