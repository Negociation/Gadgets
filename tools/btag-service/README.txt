PATCH DO HANDS-FREE - NOKIA GADGETS

O que faz
  Altera somente Windows\System32\BTAGService.dll, versao 10.0.15254.603,
  verificada pelo SHA256.
  Com "Usar Gadgets moderno" ligado, responde aos comandos de bateria dos fones
  pela conexao Hands-Free que ja existe (XAPL/IPHONEACCEV e BIND/BIEV).
  Grava o nivel em:
    Data\SharedData\OEM\Public\Nokia\DeviceHub\NokiaGadgets\handsfree\
  O Nokia Gadgets 1.0.18 ou mais recente le esses arquivos.
  Os comandos de chamada continuam no tratamento original.
  Os acessorios Nokia ja mapeados mantem o comportamento original.
  Com o modo moderno desligado, o servico mantem o comportamento original.
  Este patch e independente do patch do Device Hub.

Requisitos
  1. Lumia com Windows 10 Mobile ARM32 e o BTAGService.dll verificado.
  2. Root Access ligado no WPInternals.
  3. PC com Python 3 e o pacote pefile.
  4. Telefone em Mass Storage. Se o Windows pedir para formatar, recuse.

Instalar
  1. Guarde esta pasta no PC: o backup original fica em backup\.
  2. Coloque o telefone em Mass Storage.
  3. Rode install.cmd e aceite o administrador.
  4. Espere a palavra Pronto.
  5. Ejecte o disco com seguranca e reinicie o telefone.
  6. Instale o Nokia Gadgets 1.0.18, ligue "Usar Gadgets moderno" e reconecte o fone.

Desinstalar
  1. Coloque o telefone em Mass Storage.
  2. Rode uninstall.cmd.
  3. Ejecte o disco e reinicie o telefone.
  O original e suas permissoes sao restaurados. O patch do Device Hub permanece.

Backups
  Antes de gravar, o original e copiado para backup\BTAGService.dll no PC e para
  Windows\System32\BTAGService.original.dll no telefone.
  O arquivo original pertence ao TrustedInstaller. O instalador libera a gravacao
  somente durante a troca e depois restaura o proprietario e as permissoes.

Permissoes
  O BTAGService roda com a conta WPNONETWORK. O instalador concede ao identificador
  desse servico permissao para gravar na pasta handsfree e para ler a pasta
  NokiaGadgets, onde fica a preferencia do modo moderno.

Recompilar o codigo nativo
  python build_btag_battery.py
  Se o codigo mudar, atualize $PatchedSha256 em setup.ps1.
