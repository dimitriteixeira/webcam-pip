<div align="center">

<img src="docs/icone.png" width="88" alt="">

# Webcam PiP

**Sua webcam flutuando na tela, do jeito que você quiser. Feito para quem grava aulas, tutoriais e vídeos.**

**Português** · [English](README.en.md) · [Español](README.es.md)

[![Baixar](https://img.shields.io/badge/Baixar-WebcamPip.exe-1478E6?style=for-the-badge)](https://github.com/dimitriteixeira/webcam-pip/releases/latest/download/WebcamPip.exe)

![Windows 11](https://img.shields.io/badge/Windows-11-1478E6) ![C# WPF](https://img.shields.io/badge/C%23-WPF-7A5CFF) ![Dependências: 0](https://img.shields.io/badge/depend%C3%AAncias-0-2BB673)

<img src="docs/demo.gif" width="820" alt="A webcam deslizando entre os cantos, trocando de estilo e encaixando na lateral">

</div>

O Webcam PiP mostra a sua câmera em uma janelinha sem moldura, sempre por cima das outras. Você arrasta para onde quiser, troca o estilo por atalhos e grava a tela com o OBS ou com qualquer outro gravador. Sem janela de configuração: tudo fica em um menu ao lado do relógio.

## O que ele faz

- **Três formatos:** circular, arredondado e quadrado, em qualquer tamanho.
- **Bordas e neon:** lisa ou neon, em três espessuras, com nove cores simples e seis misturas animadas, como Cyberpunk, Aurora e Arco-íris.
- **Sombras:** suave, forte, colorida ou nenhuma.
- **Cor da imagem:** balanço de branco da câmera e oito opções de filtro.
- **Movimento suave:** pelos atalhos, a webcam desliza até o novo lugar.
- **Encaixe na tela:** a webcam ocupa uma faixa vertical 9:16 e a outra janela se ajusta sozinha ao resto.
- **Não atrapalha:** o programa que você está usando continua em foco, mesmo ao arrastar a webcam.
- **Três idiomas:** português, inglês e espanhol.

<img src="docs/estilos.png" alt="Exemplos de formatos, bordas, neon e sombras">

## Como começar

1. Baixe o [`WebcamPip.exe`](https://github.com/dimitriteixeira/webcam-pip/releases/latest/download/WebcamPip.exe). Não precisa instalar nada.
2. Abra o arquivo. A webcam aparece no canto da tela.
3. Clique no ícone ao lado do relógio, ou com o botão direito na webcam, para abrir o menu.

Se o ícone não aparecer, procure na setinha `^` da bandeja. Para ter o programa sempre à mão, clique com o botão direito no arquivo e escolha **Fixar na barra de tarefas**. Depois de abrir o programa uma vez, o botão direito no ícone fixado também mostra as ações principais e o item **Abrir menu completo**.

Feito e testado no Windows 11. Deve funcionar também no Windows 10 versão 1903 ou mais nova, mas isso ainda não foi testado.

> [!NOTE]
> O executável não tem assinatura digital, então o Windows pode mostrar um aviso do SmartScreen na primeira vez. Se preferir, [compile você mesmo](#compilar) em poucos segundos.

## Atalhos

Segure <kbd>Ctrl</kbd> + <kbd>Alt</kbd> e use o **teclado numérico**, com o Num Lock ligado:

| Tecla | O que faz |
|:---:|---|
| <kbd>1</kbd> | Troca o formato |
| <kbd>2</kbd> | Troca a borda |
| <kbd>3</kbd> | Troca a cor |
| <kbd>4</kbd> | Encaixa à esquerda |
| <kbd>6</kbd> | Encaixa à direita |
| <kbd>0</kbd> | Volta ao modo solto |
| <kbd>7</kbd> | Cantos da esquerda: embaixo, depois em cima |
| <kbd>9</kbd> | Cantos da direita: embaixo, depois em cima |
| <kbd>5</kbd> | Centro |
| <kbd>8</kbd> | Troca o filtro |
| <kbd>+</kbd> <kbd>-</kbd> | Aumenta ou diminui (encaixado, muda a largura da faixa) |

<kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>H</kbd> mostra ou oculta a webcam. Com o mouse, arraste para mover e use a roda para mudar o tamanho.

## Cor da imagem

<img src="docs/filtros.png" alt="A mesma imagem com os oito filtros">

- **Balanço de branco:** no automático, a câmera compensa a cor da luz e pode apagar o clima do cenário. Com uma luz azul no fundo, por exemplo, escolha **Frio** ou **Muito frio** para manter o azul. O ajuste é feito na própria câmera, então continua valendo em outros programas. Para voltar, escolha **Automático**.
- **Filtros:** Natural, Frio, Quente, Vívido, Suave, Cinema, Retrô e Preto e branco. Funcionam com qualquer webcam e mudam só a imagem, não a borda nem o neon.

O balanço de branco depende da câmera: se ela não tiver esse controle, o menu avisa, e os filtros continuam disponíveis.

## Encaixe na tela

<img src="docs/encaixe.png" alt="Webcam em uma faixa vertical, com outra janela ocupando o resto da tela">

Ideal para apresentar um programa: você fica na lateral e o conteúdo ocupa o resto da tela, sem nada escondido atrás da webcam.

A faixa pode ter um quarto da tela, a proporção 9:16 ou metade. O programa reserva esse espaço do mesmo jeito que a barra de tarefas, então qualquer janela maximizada respeita o limite. Ao soltar, as janelas voltam ao tamanho e ao lugar de antes.

## Gravando com o OBS

- Use a fonte **Captura de Tela**. A Captura de Janela grava só a janela escolhida, sem a webcam.
- Não adicione a mesma webcam como fonte no OBS: muitas câmeras só funcionam em um programa por vez.

## Privacidade

A imagem da câmera é só mostrada na tela. O programa não grava, não envia nada e não acessa a internet. Ocultar a webcam desliga a câmera. As preferências e um registro curto da última execução ficam em `%APPDATA%\WebcamPip`.

## Compilar

Não precisa de Visual Studio nem de SDK: o script usa o compilador C# que já vem no Windows.

```powershell
git clone https://github.com/dimitriteixeira/webcam-pip.git
cd webcam-pip
powershell -ExecutionPolicy Bypass -File build.ps1
```

O código fica em `src/`, com comentários em português:

| Arquivo | Responsabilidade |
|---|---|
| `App.cs` | Início, atalhos e coordenação |
| `PipWindow.cs` | Janela flutuante, estilos e animação |
| `Camera.cs` | Captura da webcam |
| `Dock.cs` | Faixa reservada e ajuste das outras janelas |
| `TrayMenu.cs`, `Menu.xaml` | Menu da bandeja |
| `TaskbarMenu.cs` | Ações no ícone da barra de tarefas |
| `Lang.cs` | Traduções |
| `Style.cs`, `Filter.cs`, `Settings.cs` | Cores, filtros e preferências |

Para testar sem ligar a câmera, use `WebcamPip.exe --teste` ou `WebcamPip.exe --teste foto.png`. Quer ajudar com outro idioma? Basta uma coluna nova em `Lang.cs`.

## Licença

[MIT](LICENSE): use, mude e compartilhe à vontade, mantendo o aviso de autoria.

---

<sub>A pessoa nas imagens é fictícia, gerada por IA.</sub>
