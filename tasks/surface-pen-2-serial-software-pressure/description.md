# Surface Slim Pen 2: série, software, curvas de pressão e Windows Ink

## 🧩 Descrição

A Surface Slim Pen 2 já entra no catálogo como acessório BLE GATT (`AccessoryKind.SurfaceSlimPen2`) e a listagem lê a bateria pelo serviço padrão `0x180F`. A página do dispositivo ainda não mostra o número de série nem a versão de software.

A decompilação do pacote `Microsoft.SurfaceHub_76.9122.158.0` confirma que o app Surface lê esses dados por GATT padrão em `BtPenDeviceCommander` / `BluetoothDeviceExtensions`:

- Serviço Device Information `GattService.DeviceInformation` (`0x180A`)
- Serial Number String `0x2A25`
- Firmware Revision String `0x2A26`
- Software Revision String `0x2A28`
- PnP ID `0x2A50` para VID/PID
- Battery Level `0x2A19` no Battery Service `0x180F`

A UI do Surface mostra Firmware e Software como versões (`Version.Parse`). A Slim Pen 2 usa cache GATT padrão nessas strings. Pen 3 interpreta firmware como hex empacotado 10/12/10 bits; Slim Pen 1 corta o serial em 12 caracteres e Pen 3 em 13. A Slim Pen 2 não aplica esse corte.

No Nokia Gadgets, o perfil da caneta já declara Device Information (`0x180A`), mas só mapeia Battery Level (`0x2A19`). `IGattAccessoryClient` só lê um byte.

A seção Personalizar da caneta hoje cai no perfil genérico. No app Surface 76.x, a pressão **não é GATT**: `CapCardPenPressureViewModel` lê e grava a curva no digitizer HID (`IPenDigitizerService.GetCurveAsync` / `SetCurveAsync` / `ResetCurveAsync`), com throttle de 250 ms. Regras de `PenPressureConstants`: mínimo 1, padrão 6, máximo 12. `PenPressureCurves.DefaultIndex` é 5 (curva 6). Há 12 tabelas de 256 valores `ushort`. Reset volta para 6. Os assets `PressureCurve1.png` a `PressureCurve12.png` não devem ser copiados.

O card **Configurações** do app Surface (`SettingsCapCardProvider`) abre `Uris.PenSettings` = `ms-settings:pen`. Essa sessão entra na página inicial do dispositivo, depois de Personalizar, com o ícone de abrir fora do app.

O wizard não abriu na reconexão porque `device_oobe` já marca `F5:11:82:D1:F4:A7` como OOBE concluído. `AutoWizardPolicy` só dispara quando o OOBE ainda não foi feito.

Nenhum card será criado no Businessmap.

## 🎯 Objetivos

- Ler e exibir o número de série da Surface Slim Pen 2 quando a característica GATT estiver disponível.
- Ler e exibir firmware e software quando as características GATT estiverem disponíveis.
- Colocar em Personalizar um controle local de sensibilidade à pressão, com o gráfico da curva correspondente.
- Manter a alteração de pressão apenas visual/local nesta etapa, sem gravar HID/NCP na caneta.
- Abrir as configurações de Caneta e Windows Ink por URI na página do dispositivo.

## 📐 Regras de Negócio

- Serial, firmware e software só aparecem se a leitura GATT devolver texto não vazio.
- Device Information (`0x180A`) já está mapeado no perfil da caneta; as características de string precisam ser incluídas.
- Software na UI usa Software Revision (`0x2A28`); firmware usa Firmware Revision (`0x2A26`). Os dois campos do Surface devem aparecer quando existirem.
- Versões GATT usam `Version.Parse` como o Surface, salvo Pen 3, que não é o aparelho desta etapa.
- A página do dispositivo já tem `HeroSerial` para NFC; a caneta Bluetooth precisa da mesma área, preenchida pelo GATT.
- A sensibilidade local usa 12 níveis, mínimo 1, padrão 6, máximo 12, um gráfico por curva.
- O valor da sensibilidade fica salvo nas configurações locais do dispositivo, como os outros ajustes de Personalizar.
- Os PNGs e as tabelas proprietárias do Surface Hub não entram no repositório; as 12 curvas são redesenhadas no app.
- A sessão Configurações da caneta abre `ms-settings:pen`, o mesmo URI do app Surface.
- O wizard automático continua condicionado a OOBE incompleto.
- A pressão real continua no digitizer HID do Windows; esta etapa não grava curva no hardware.

## ✅ Requisitos Funcionais

### Front-end
- Na página da Surface Slim Pen 2 conectada, mostrar número de série quando a leitura GATT existir.
- Na mesma página, mostrar firmware e software quando a leitura GATT existir.
- Em Personalizar, incluir o slider **Sensibilidade à pressão** (1 a 12, padrão 6) e o gráfico da curva correspondente.
- Ao mover o slider, atualizar o gráfico na hora e persistir o nível localmente.
- Textos de baixa e alta sensibilidade seguem o significado do app Surface: baixa exige mais força para linha espessa; alta exige menos força.
- Na página inicial do dispositivo, mostrar a sessão **Configurações** com ícone de link externo, abrindo `ms-settings:pen`.

### Back-end
- Mapear no perfil da caneta as características `0x2A25`, `0x2A26` e `0x2A28`.
- Estender `IGattAccessoryClient` com leitura de string UTF-8, além de `ReadByteAsync`.
- `WinRtGattAccessoryClient` lê o valor uncached e decodifica UTF-8, com o mesmo retry já usado no GATT.
- `AccessoryPivotCatalog` deixa de tratar a caneta como genérica e passa a expor o slider local de pressão.

### Outros
- Testes Core cobrem o mapeamento GATT da caneta, a escolha da curva pelo nível, a visibilidade de serial/software e a sessão Windows Ink.
- Mock Bluetooth pode devolver serial e software fixos para a página da caneta.

## ✅ Requisitos Não Funcionais

- A leitura de serial/software não pode voltar a travar a listagem; continua no fluxo da página do dispositivo.
- Falha ou ausência da característica esconde o campo, sem erro bloqueante.
- Sem copiar assets proprietários do Surface Hub.
- Sem gravar pressão na caneta nesta etapa.

## 🧪 Critérios de Aceitação

- Dado que a Surface Slim Pen 2 está conectada e o GATT devolve Serial Number, quando a página do dispositivo abre, então o número de série aparece.
- Dado que a caneta devolve Software Revision ou Firmware Revision, quando a página abre, então as versões disponíveis aparecem.
- Dado que a característica de serial ou software não existe ou a leitura falha, quando a página abre, então o campo correspondente fica oculto.
- Dado que o usuário abre Personalizar da caneta, quando a seção carrega, então vê o slider de sensibilidade (padrão 6) e o gráfico da curva do nível atual.
- Dado que o usuário move o slider de 1 a 12, quando o valor muda, então o gráfico troca para a curva daquele nível e o valor permanece ao reabrir a página.
- Dado que a página da Surface Slim Pen 2 está aberta, quando o usuário toca em Configurações, então o Windows abre `ms-settings:pen`.
- Dado que o OOBE da caneta já foi concluído, quando ela reconecta, então o wizard automático não abre de novo.

## 📦 Outros dispositivos Surface

Neste PC o único acessório Surface pareado é a Slim Pen 2.

Vale adicionar depois, no mesmo recorte BLE/GATT do Nokia Gadgets:

- Surface Slim Pen (`SlimPen1`, VID/PID Microsoft `2387`): BLE, serial, firmware, software e bateria, no mesmo commander da Slim Pen 2.
- Surface Arc Mouse (`2354`), Surface Mouse, Precision Mouse Bluetooth (`2081`) e Mouse 2022 (`2132`): o commander BLE do Surface só consulta bateria, mas a listagem com percentual já encaixa no app.

Menos alinhados agora, porque o Surface os trata como HID/USB ou protocolo próprio, não como gadget BLE simples:

- Surface Pen 1/2/3 e Hub 2 Pen: Bluetooth clássico, não BLE.
- Slim Pen 2 CR/STH: filtro HID `PenCommunication`.
- Teclados Surface, Type Cover/Blade, docks e touchpad do Pro.

Recomendação: na próxima leva, Slim Pen 1 e Arc Mouse, se esses nomes aparecerem no rádio. Não misturar Type Cover/dock neste catálogo Bluetooth.
