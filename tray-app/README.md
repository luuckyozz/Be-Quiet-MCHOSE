# Avisos MCHOSE (app da bandeja)

Se você gravou o firmware que tira os avisos de voz do microfone e da bateria, o fone para de
avisar quando você muta, desmuta ou quando a bateria está acabando. Este app devolve esses
avisos, só que pelo PC, com bips baixos e curtos que não atrapalham o dia a dia. E traz o
equalizador do fone, que no V9 Pro faz muita falta, sem precisar do MCHOSE HUB aberto.

É um app nativo do Windows em C#, leve (por volta de 12 MB de RAM), que fica no canto da barra
de tarefas.

## O que ele faz

- **Bip ao mutar e desmutar:** percebe quando o fone mutou pelo próprio sinal do microfone
  (mutado, o fone manda silêncio absoluto) e toca um bip curtinho no fone.
- **Bateria:** lê a bateria do fone pelo receptor 2.4G (HID) e mostra a porcentagem no ícone da
  bandeja. Avisa com um bip suave em 20%, 10% e 5%. Sabe quando o fone foi desligado e não
  confunde isso com bateria zerada.
- **Equalizador:** 10 bandas (20 Hz a 20 kHz, de -20 a +20 dB), com os presets do app oficial
  (Música e Jogos) e os seus próprios. Aplica na hora e continua valendo com o app fechado.
- **Painel:** clique no ícone para ver bateria e microfone, abrir o EQ, testar os sons e ligar
  ou desligar cada aviso. Pode iniciar junto com o Windows.

## Requisitos

- Windows 10 ou 11.
- Receptor 2.4G do V9 Pro plugado no PC.
- Para o equalizador: o driver de áudio da C-Media que o **MCHOSE HUB** instala. Pode fechar o
  HUB depois; o EQ continua. Ainda não sabemos se desinstalar o HUB remove esse driver.

## Como compilar

Não precisa instalar nada: o compilador de C# já vem no Windows (.NET Framework 4).

```
compilar.cmd
```

Gera o `AvisosMchose.exe` nesta pasta. Dê dois cliques para abrir; ele aparece na bandeja.
Opções de linha de comando: `--eq` abre o equalizador e `--painel` abre o painel.

Configurações ficam em `HKCU\Software\AvisosMCHOSE`, os presets e o log em
`%LOCALAPPDATA%\AvisosMCHOSE`.

## Arquivos

| Arquivo | O que é |
| --- | --- |
| `AvisosMchose.cs` | bandeja, detector do microfone, leitura da bateria e sons |
| `EqCMedia.cs` | conversa com o efeito de áudio da C-Media (o EQ do driver) |
| `EqJanela.cs` | janela do equalizador, presets e tema |
| `Painel.cs` | painel que abre ao clicar no ícone |
| `Visual.cs` | fonte, logo, ícone da bandeja e botões |
| `gerar_icone.cs` | gera o `icone.ico` durante a compilação |
| `fontes/` | Nunito Sans, sob a [SIL Open Font License](fontes/OFL.txt) |

## Aviso

Projeto da comunidade, sem vínculo com a MCHOSE. Use por sua conta e risco.
