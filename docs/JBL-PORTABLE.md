# JBL Portable

Fontes: [JBLControl](https://github.com/ffrafat/JBLControl) (MIT) e as notas `docs/PROTOCOL-FLIP7.md` / `docs/SUPPORTED_MODELS.md`.

## Transporte

- Serviço GATT `65786365-6C70-6F69-6E74-2E636F6D0000`
- Notify `…0001`, escrita `…0002`
- Quadros `AA | cmd | len | payload`. Os comandos `92/96/97/98/99` usam comprimento de 2 bytes big-endian.

## O que o aplicativo faz

- Reconhece os modelos da tabela `SUPPORTED_MODELS.md` do JBLControl (`JblPortableCatalog`) e as famílias Charge, Flip, Xtreme, Boombox, Pulse, Go, Clip, Grip e Tuner pelo nome Bluetooth.
- Ícone: wordmark JBL genérico. PlayUp e PowerUp continuam com a arte original.
- Lê `AA 11 00` → `AA 12` (nome, PID, bateria, serial, firmware).
- Equalizer no Personalizar, caixa **Avançado** no gráfico do Equaliser nativo do Windows 10 Mobile: barras em degrau, linha ligando as bandas, escala em dB e frequências em Hz (máx. 800 px). O toque no gráfico altera a banda.

| Família | Modelos | Leitura | Escrita |
|---|---|---|---|
| Bass/mid/treble | Charge 5, Flip 6, Pulse 5, Xtreme 3, Boombox 2/3 | `AA 6C 01 00` | `AA 6E` categoria `C1` |
| 7 bandas paramétricas | Flip 7, Charge 6 | `AA 98 00 00` | `AA 97` categoria `C2` |
| Níveis | Xtreme 4, Go 4, Clip 5, Tuner 3 | `AA 98 00 00` | `AA 97` níveis inteiros |
| Protocol 4 | Boombox 4, Xtreme 5, Go 5, Grip, Essential 3 SE | feature `0E01` | `0E02` / `0E7F` |
| Só informação | Charge 3/4, Flip 4/5, Pulse 3/4, Boombox original, Xtreme 2 | `AA 11` | sem EQ |

Charge 5, Charge 6 e Flip 7 estão marcados como verificados no JBLControl. Os demais seguem o catálogo, ainda experimentais.

## Pendente

- Playtime Boost, Auracast, auto standby
- GATT-over-BR/EDR quando o Windows esconde o serviço BLE com o A2DP clássico já ligado
