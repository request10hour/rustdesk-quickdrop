# Primeiros passos com o QuickDrop 2.1.0

[English](../README.md) · [**Downloads**](https://request10hour.github.io/rustdesk-quickdrop/pt-br/#downloads) · [Compatibilidade e testes](compatibility.md)

O QuickDrop é um complemento não oficial do RustDesk. Cole o caminho completo, incluindo o nome do arquivo, e faça a transferência pelo próprio QuickDrop. A janela de transferência do RustDesk pode ficar fechada. O QuickDrop funciona sem macros de teclado ou mouse.

> É necessária uma versão oficial compatível do RustDesk 1.5.5 para desktop. O QuickDrop verifica a biblioteca instalada antes de se conectar. [Notas da versão](https://github.com/request10hour/rustdesk-quickdrop/releases/tag/v2.1.0)

## Antes de começar

- **Windows** · Abra o EXE portátil ou instale o MSI para a sua conta. Escolha a mesma arquitetura do RustDesk. É necessário o .NET Framework 4.8 no x64 ou 4.8.1 no ARM64.
- **Linux** · Instale o pacote da sua distribuição e execute quickdrop. Para a versão compactada, extraia os arquivos e execute ./QuickDrop/quickdrop. Requer Python 3.9 ou posterior e Tk 8.6 ou posterior. Verifique a compatibilidade com quickdrop --doctor.
- **macOS** · Um único ZIP para Intel e Apple Silicon. Instale o RustDesk em Aplicativos e a versão do Python com Tk para a sua arquitetura em python.org. Esta prévia sem assinatura ou autenticação ainda não foi testada em um Mac. O macOS pode bloqueá-la.

Downloads sem assinatura. Confira o SHA-256 antes de abrir. [SHA-256](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt)

## Escolha a sessão

Escolha a sessão no QuickDrop. Se o Linux ou o macOS ocultar o título da janela, digite o ID numérico do RustDesk.

Conecte-se ao dispositivo remoto pelo RustDesk e selecione-o no menu de sessões do QuickDrop. O QuickDrop lê os títulos das janelas e abas do RustDesk para identificar o ID numérico. O formato `ID@computador` é aceito, mas apelidos não são compatíveis. Use a opção **Idioma** no mesmo menu para trocar o idioma da interface. Arraste a margem branca para mover a janela.

O QuickDrop abre uma conexão separada e exclusiva para transferir arquivos, com autorização do dispositivo remoto. O núcleo do RustDesk pode usar um login salvo ou solicitar uma senha, um código de verificação ou a aprovação da outra pessoa. O QuickDrop não lê credenciais salvas nem armazena senhas ou códigos.

## Receba um arquivo

Cole o caminho remoto, como `/home/demo/exports/cover.png`, e clique em **Receber**. Escolha uma pasta local no primeiro download. O QuickDrop se lembra dela mesmo depois de reiniciar. O botão mostra o nome da pasta. Passe o ponteiro sobre ele para ver o caminho completo ou clique para escolher outra pasta.

## Envie arquivos

No Windows, arraste os itens do Explorador de Arquivos. No Linux e macOS, clique com o botão direito no campo de caminho para escolher arquivos ou uma pasta. Ao clicar em **Enviar** pela primeira vez, você verá um campo para a pasta remota. Digite o caminho completo de uma pasta existente, como `/home/demo/inbox`, e clique novamente em **Enviar**. O QuickDrop guarda o destino de cada dispositivo até você fechar o aplicativo. Para alterá-lo, clique com o botão direito em **Enviar**.

## Lotes e cancelamento

- Cole um caminho por linha. As transferências incluem subpastas, itens ocultos e pastas vazias.
- O QuickDrop não sobrescreve arquivos nem mescla pastas. Se um nome já existir, mude o destino. Links e nomes inválidos no Windows são recusados.
- Acompanhe o progresso no QuickDrop. **Esc** cancela a transferência atual e as que estão na fila. Os itens já transferidos são mantidos. Dados incompletos podem permanecer no dispositivo remoto.

## Compatibilidade

Projeto independente sem vínculo com o RustDesk. É necessária uma versão oficial compatível do RustDesk 1.5.5 para desktop. O QuickDrop verifica a biblioteca instalada antes de se conectar. [RustDesk 1.5.5](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5) · [SHA-256](compatibility.md)
