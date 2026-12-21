<p align="center">
  <img src="assets/icon.png" alt="HuanYi" width="84" height="84">
</p>
<h1 align="center">HuanYi · Tradução offline para Windows</h1>
<p align="center">Selecione um texto para traduzi-lo para o chinês simplificado. Também dá para extrair texto da tela e fazer anotações nas capturas, tudo no próprio computador.</p>
<p align="center">
  <img src="assets/version.svg" alt="v1.8.0">
  <img src="assets/platform.svg" alt="Windows x64">
  <img src="assets/license.svg" alt="Source available · MIT + Commons Clause 1.0">
</p>
<p align="center"><a href="../README.md">简体中文</a> · <a href="README.en.md">English</a> · <a href="README.ar.md">العربية</a> · <a href="README.ja.md">日本語</a> · <a href="README.es.md">Español</a> · <a href="README.pt-BR.md">Português (Brasil)</a></p>

**[Baixar o EXE independente](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-win-x64.exe)** · [ZIP completo](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-win-x64.zip) · [Código-fonte](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-source.zip) · [SHA-256](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/SHA256SUMS.txt) · [Novidades](../CHANGELOG.md)

Selecione uma frase no navegador, em uma conversa ou em um documento. Ao soltar o botão do mouse, você verá o idioma detectado e a tradução para o chinês em uma janela flutuante. Se o texto estiver em uma imagem ou em um documento digitalizado, selecione uma área da tela. O reconhecimento e a tradução usam a CPU do computador, sem conta nem API na nuvem.

<p align="center">
  <img src="assets/selection.png" width="47%" alt="Trechos em inglês e coreano traduzidos dentro de um parágrafo em chinês">
  <img src="assets/ocr.png" width="47%" alt="Resultado do OCR com opções de copiar e traduzir">
</p>
<p align="center">
  <img src="assets/annotation.png" width="94%" alt="Editor de capturas com seta, retângulo e anotação">
</p>

Os exemplos são fictícios. A interface e as traduções estão em chinês simplificado. Os links no topo mudam o idioma da documentação.

## Como usar

| Ação | Resultado | Área de transferência |
| --- | --- | --- |
| Arraste para selecionar ou clique duas vezes em uma palavra | Veja a tradução perto do ponteiro ou em uma posição fixa. Expanda o original para conferir. | Sem cópia automática |
| **Alt + A** | Capture a tela, faça anotações e salve em PNG se quiser | Copia a imagem original ao soltar o mouse e atualiza a cópia a cada edição |
| **Alt + Q** | Reconheça o texto da área. Clique em 复制文字 para copiar ou em 翻译为中文 para traduzir. | Só copia texto quando solicitado |
| **Alt + Z** | Reconheça e traduza diretamente o texto da área | Sem cópia automática |

Em um parágrafo em chinês com poucas palavras de outro idioma, o HuanYi tenta manter o texto em chinês, os links e os identificadores. Por exemplo, `Pending` vira `待处理` e `1시간 전` vira `1 小时前`.

### Como editar a captura

- Arraste para desenhar uma seta ou um retângulo. Segure Shift para desenhar um quadrado ou ajustar a direção da seta em intervalos de 45°. Para mudar a seta depois, arraste uma das pontas.
- Clique em 文字 e depois na imagem para digitar. Use as alças verdes para mover ou redimensionar o texto. Pressione Enter para confirmar e Shift + Enter para pular uma linha. Depois de confirmar, arraste o texto para movê-lo, puxe um dos cantos para mudar o tamanho ou clique duas vezes para editar.
- Ajuste a posição com as setas do teclado. Use Delete para apagar, Ctrl + Z para desfazer e Ctrl + Y para refazer. A imagem se ajusta à janela e mantém a proporção. Use a roda do mouse para mudar o zoom e arraste com a barra de espaço pressionada para navegar. Ctrl + 1 mostra os pixels originais, Ctrl + 0 ajusta à janela e Ctrl + S salva um PNG na resolução original.
- Para [usar o OCR no editor](assets/editor-ocr.png), clique em 识别文字 ou pressione Ctrl + Shift + O. O reconhecimento usa a imagem sem as anotações. Clique em 复制文字 para copiar tudo ou selecione um trecho e clique em 复制选中. O botão 完成 fecha o editor e mantém a última cópia. Para voltar a copiar a imagem, clique em 复制图片 ou faça outra edição. Cole com Ctrl + V.

> Alt + A copia a imagem antes que você possa ocultar dados. Evite capturar informações confidenciais. O HuanYi solicita ao Windows que exclua as cópias do histórico e da sincronização entre dispositivos. Outros aplicativos locais ainda podem acessar a área de transferência. Veja [Segurança e privacidade](../SECURITY.md).

## Instalação

Use o Windows 10 versão 1809 ou posterior, ou o Windows 11, em x64 com .NET Framework 4.8 e uma versão compatível do [Visual C++ Redistributable x64](https://learn.microsoft.com/pt-br/cpp/windows/latest-supported-vc-redist). O modelo ocupa cerca de 1,47 GB. Reserve pelo menos 4 GB de espaço livre para baixar e extrair o programa.

1. Escolha um pacote em [Versões](https://github.com/JackLumo/huanyi-translator/releases). **Os executáveis não têm assinatura digital.** No PowerShell, execute `Get-FileHash .\HuanYi-1.8.0-win-x64.exe -Algorithm SHA256` e compare o resultado com o valor do mesmo arquivo em SHA256SUMS.txt. Se baixou o ZIP, troque o nome do arquivo no comando.
2. O EXE independente extrai os arquivos em `%LOCALAPPDATA%\HuanYi\1.8.0` na primeira execução. Para usar o ZIP, extraia tudo em uma pasta nova com permissão de gravação e abra `HuanYi.exe`. Mantenha a pasta `离线组件` ao lado dele.
3. Aguarde o carregamento dos componentes. Clique em 译 na área de notificação para testar exemplos. Clique com o botão direito para pausar, retomar, capturar a tela ou sair. Arraste a barra de título da tradução para fixar a janela. Clique no alfinete para voltar a acompanhar o ponteiro.
4. Clique com o botão direito em 译 e marque 登录时自动启动 para iniciar o programa na área de notificação ao entrar na sua conta do Windows. Fechar o editor ou uma janela flutuante mantém o programa em execução. A opção 退出 encerra o aplicativo até você abri-lo novamente ou entrar na conta outra vez.

<p align="center"><img src="assets/trial.png" width="435" alt="Exemplos e atalhos acessíveis pela área de notificação"></p>

## Atualização e remoção

Se o início automático estiver ativado, desative-o antes de mover, atualizar ou remover o aplicativo. Ative-o novamente na nova versão, se desejar.

Saia pelo menu da área de notificação. Instale cada versão em uma pasta separada. Para manter o glossário e as preferências, copie apenas `常用短语.txt` e `位置与选项.ini` da pasta `离线组件` antiga. Para desinstalar, faça backup dos dados que quiser manter e apague a pasta da versão, o arquivo baixado e a pasta de extração do EXE independente. Os arquivos PNG salvos à parte continuam onde você os guardou.

## Dúvidas frequentes

**Por que algumas seleções não funcionam?**

No Chrome, AdsPower, Ego e em outros aplicativos, o acesso à seleção varia conforme o componente exibido. Ative o reconhecimento de texto realçado no menu da área de notificação. Uma tela protegida, uma área desenhada em canvas ou uma dica que já desapareceu pode impedir a leitura. Se o texto ainda estiver visível, use Alt + Z.

**Como melhorar o resultado?**

Aumente o zoom na página de origem e selecione uma linha inteira com pouco fundo. Palavras curtas e textos em japonês escritos só com kanji podem gerar dúvidas. Confira valores, datas e negações no original. Cada tradução aceita até 4.000 unidades de código UTF-16.

**E se outro aplicativo já usar o atalho?**

Use o menu da área de notificação. Resolva o conflito e abra o menu novamente para tentar registrar o atalho. Se o HuanYi estiver em pausa, retome a execução.

**Posso cadastrar termos?**

Feche o aplicativo e edite `离线组件\常用短语.txt` em UTF-8 conforme o [exemplo](phrases.example.txt). Abra o programa novamente. Os rótulos de interface têm regras próprias e a tradução pode variar de acordo com o contexto.

## Compilação do código-fonte

No Windows x64, abra o PowerShell na raiz do repositório e execute `.\tools\Build.ps1 -Test`. A compilação e os testes básicos funcionam offline. Consulte o [guia de compilação e empacotamento](BUILD.md), a [estrutura do projeto](ARCHITECTURE.md) e as [dependências](DEPENDENCIES.md).

## Contato e sugestões

Para problemas comuns, abra um relato no [GitHub Issues](https://github.com/JackLumo/huanyi-translator/issues) com exemplos fictícios. Para assuntos de segurança ou privacidade, siga as orientações de [SECURITY.md](../SECURITY.md) e envie uma mensagem privada a [@YingYingUu](https://t.me/YingYingUu) pelo Telegram.

## Licença e uso comercial

O código próprio do HuanYi tem **código-fonte disponível** sob a licença [MIT com Commons Clause 1.0](../LICENSE). É permitido o uso interno em empresas. A venda do programa exige autorização específica. A restrição também vale para produtos ou serviços pagos cujo valor dependa integralmente ou em grande parte das funções do programa. Os componentes de terceiros mantêm suas próprias licenças. Para licenciamento comercial, fale com [@YingYingUu](https://t.me/YingYingUu) no Telegram.
