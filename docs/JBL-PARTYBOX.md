# JBL PartyBox

Fonte: [PROTOCOL.md](https://github.com/BaggaBruh/jbl-partybox-ha/blob/main/PROTOCOL.md) e `jbl_partybox/app/protocol.py`.

## Transporte

Mesmo serviço GATT dos alto-falantes portáteis. No Linux o repositório original usa GATT-over-BR/EDR (PSM 31) quando o A2DP clássico está ativo. Este aplicativo tenta BLE GATT no endereço pareado.

## Implementado

- Catálogo `JblPartyBoxCatalog` com os produtos da tabela `PRODUCTS`: PartyBox 710, 110, 310, 520, 720, Encore, Encore Essential, Encore 2, Encore Essential 2, Stage 320, Club 120, On-The-Go 2 e Ultimate
- Informação `AA 11 00` (produto `31`, bateria `33`, serial `40`, firmware `41`, nome `C1`)
- Volume 0–32, mudo, bass boost, tons de feedback, volume boost, trava do painel, luzes e padrão
- Equalizer custom `AA 91` / `AA 93`, níveis −2…+2 mapeados para bytes `04`…`00`, gráfico nativo do Equaliser na caixa Avançado
- Heartbeat `AA EA 00` a cada 5 s enquanto a página do PartyBox está aberta

## Pendente

- Cor estática das luzes, karaokê, DJ
- PSM 31 / ATT sobre clássico no Windows
- Renomear no hardware (`AA 13 … C1`) — o nome local do aplicativo já existe
