PATCH DO DEVICE HUB - NOKIA GADGETS

O que faz
  Troca somente o servico de Update2:
    Data\SharedData\OEM\Public\Nokia\DeviceHub\Service\update2\NokCgSvc.dll
  O NokCgSvc.dll de Windows\System32 e so o host do plugin e nao e alterado.
  Com o toggle "Usar Gadgets moderno" desligado, o servico continua no Gadgets legado.
  Com o toggle ligado, o servico copia DeviceHub\Devices para o LocalState do app
  (devicehub-drop) e tambem para DeviceHub\NokiaGadgets\devicehub-drop.
  O servico grava nokia-gadgets-patch.log nessa pasta DeviceHub.
  O app le o drop, mostra a bateria e, com "Executar em segundo plano",
  pode notificar mesmo com a tela fechada.

O que voce precisa
  1. Telefone Windows 10 Mobile ARM32 com Device Hub 4.3, arquivo Update2 com o hash original.
  2. Root Access ligado (no Lumia, WPInternals). Sem o ci.dll do WPInternals o telefone nao carrega a DLL patchada.
  3. PC com Windows 10/11, cabo, Python 3, e os pacotes pefile e keystone-engine.
  4. Telefone em Mass Storage. No Este Computador deve aparecer o disco MainOS.
     Se o Windows pedir para formatar, recuse.

Instalar
  1. Deixe esta pasta no PC. Nao apague depois: o original fica em backup\ e o uninstall precisa dele.
  2. Ligue o telefone em Mass Storage.
  3. Rode install.cmd e aceite o administrador.
  4. Espere a palavra Pronto. Nao desconecte o cabo.
  5. Ejecte o disco e segure o botao de energia ate o telefone reiniciar.

Desinstalar
  1. Telefone de novo em Mass Storage.
  2. Rode uninstall.cmd a partir desta mesma pasta.
  3. O original volta para Update2. A copia NokCgSvc.nokia.dll e removida.

Seguranca
  Antes de gravar, o kit copia o original para o PC e confere o SHA256.
  Tambem deixa NokCgSvc.nokia.dll ao lado do arquivo no telefone.
  Se o arquivo no telefone nao for o original nem o nosso patch, o kit para e nao escreve nada.
  Se o telefone ainda tiver o patch anterior, o install troca para o patch novo
  usando o original em backup\ ou em NokCgSvc.nokia.dll.
  Se a gravacao cair no meio, rode install.cmd ou uninstall.cmd de novo com o telefone ainda em Mass Storage.
