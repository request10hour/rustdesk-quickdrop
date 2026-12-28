# Primeiros passos com o QuickDrop 2.0.0

[English](../README.md) · [Baixar QuickDrop.exe](https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe)

O QuickDrop é um complemento não oficial do RustDesk. Cole o caminho completo, incluindo o nome do arquivo, e faça a transferência pelo próprio QuickDrop. A janela de transferência do RustDesk pode ficar fechada. O QuickDrop funciona sem macros de teclado ou mouse.

> É preciso ter Windows x64, .NET Framework 4.8 e **RustDesk 1.5.5+73 para Windows x64** instalado. Apenas a compilação com o [SHA-256 verificado](../README.md#compatibility-and-privacy) é compatível.

## Escolha a sessão

Conecte-se ao dispositivo remoto pelo RustDesk e selecione-o no menu de sessões do QuickDrop. O QuickDrop lê os títulos das janelas e abas do RustDesk para identificar o ID numérico. O formato `ID@computador` é aceito, mas apelidos não são compatíveis. Use a opção **Idioma** no mesmo menu para trocar o idioma da interface. Arraste a margem branca para mover a janela.

O QuickDrop abre uma conexão separada e exclusiva para transferir arquivos, com autorização do dispositivo remoto. O núcleo do RustDesk pode usar um login salvo ou solicitar uma senha, um código de verificação ou a aprovação da outra pessoa. O QuickDrop não lê credenciais salvas nem armazena senhas ou códigos.

## Receba um arquivo

Cole o caminho remoto, como `/home/demo/exports/cover.png`, e clique em **Receber**. Escolha uma pasta local no primeiro download. O QuickDrop se lembra dela mesmo depois de reiniciar. O botão mostra o nome da pasta. Passe o ponteiro sobre ele para ver o caminho completo ou clique para escolher outra pasta.

## Envie arquivos

Arraste arquivos ou pastas do Explorador de Arquivos para o QuickDrop ou cole um caminho local completo. Ao clicar em **Enviar** pela primeira vez, você verá um campo para a pasta remota. Digite o caminho completo de uma pasta existente, como `/home/demo/inbox`, e clique novamente em **Enviar**. O QuickDrop guarda o destino de cada dispositivo até você fechar o aplicativo. Para alterá-lo, clique com o botão direito em **Enviar**.

## Lotes e cancelamento

- Cole um caminho por linha. As transferências incluem subpastas, itens ocultos e pastas vazias.
- O QuickDrop não sobrescreve arquivos nem mescla pastas. Se um nome já existir, mude o destino. Links e nomes inválidos no Windows são recusados.
- Acompanhe o progresso no QuickDrop. **Esc** cancela a transferência atual e as que estão na fila. Os itens já transferidos são mantidos. Dados incompletos podem permanecer no dispositivo remoto.

## Compatibilidade

O RustDesk é distribuído separadamente. O QuickDrop usa a biblioteca `librustdesk.dll` da instalação local. A [interface interna do Flutter](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs) pode mudar a cada compilação. Por isso, o QuickDrop só carrega a DLL se o SHA-256 corresponder à versão testada.
