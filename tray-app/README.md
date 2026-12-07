# Avisos MCHOSE (app da bandeja)

Se você gravou o firmware que tira os avisos de voz do microfone e da bateria, o fone para de
avisar quando você muta, desmuta ou quando a bateria está acabando. Este app devolve esses
avisos, só que pelo PC, com bips baixos e curtos que não atrapalham o dia a dia. E traz o
equalizador do fone, que no V9 Pro faz muita falta, sem precisar do MCHOSE HUB aberto.

É um app nativo do Windows em C#, leve, que fica no canto da barra de tarefas.

## Baixar

Pegue o `AvisosMchose.exe` na página de
[Releases](https://github.com/luuckyozz/Be-Quiet-MCHOSE/releases) e abra. Ele aparece na
bandeja, perto do relógio. Não precisa instalar nada.

## O que ele faz

- **Bip ao mutar e desmutar:** percebe quando o fone mutou pelo próprio sinal do microfone
  (mutado, o fone manda silêncio absoluto) e toca um bip curtinho no fone.
- **Bateria:** lê a bateria do fone pelo receptor 2.4G (HID) e mostra a porcentagem no ícone da
  bandeja, com um bip suave em 20%, 10% e 5%; quando o fone é desligado, ele percebe e não
  confunde isso com bateria zerada.
- **Equalizador:** 10 bandas (20 Hz a 20 kHz, de -20 a +20 dB). Vem com presets feitos para o
  V9 Pro (música, jogos, conversa no Discord, filmes) e você pode salvar os seus. Aplica na hora
  e continua valendo com o app fechado.
- **Painel:** clique no ícone para ver bateria e microfone, abrir o EQ, testar os sons e ligar
  ou desligar cada aviso. Pode iniciar junto com o Windows.

## Requisitos

- Windows 10 ou 11 (usa o .NET Framework 4.8, que já vem no Windows).
- Receptor 2.4G do V9 Pro plugado no PC.
- Para o equalizador: o driver de áudio da C-Media que o **MCHOSE HUB** instala. Pode fechar o
  HUB depois; o EQ continua. Ainda não sabemos se desinstalar o HUB remove esse driver.

## Compilar

Não precisa instalar nada: o projeto compila com o MSBuild que já vem no Windows.

```
build.cmd
```

Gera `bin\Release\AvisosMchose.exe`. O projeto `BeQuiet.Tray.csproj` também abre no Visual
Studio ou no Rider. O código fica em C# 5 de propósito, para continuar compilando sem SDK.

Opções de linha de comando: `--eq` abre o equalizador e `--painel` abre o painel.

Configurações ficam em `HKCU\Software\AvisosMCHOSE`; presets e log em
`%LOCALAPPDATA%\AvisosMCHOSE`.

Cada tag `tray-v*` (por exemplo `tray-v1.0.0`) faz o GitHub Actions compilar e publicar o `.exe`
numa Release.

## Estrutura

```
src/
  Program.cs              entrada, instância única
  TrayApplication.cs      ícone da bandeja; liga detector, bateria, painel e EQ
  Audio/                  detector de mute pelo microfone, sons, interop do winmm
  Headset/                leitura da bateria pelo canal HID do receptor
  Equalizer/              EQ do efeito de áudio da C-Media (Core Audio / COM) e presets
  UI/                     tema, painel, janela do EQ e controles desenhados
  Infrastructure/         configurações, caminhos e log
assets/                   ícone e fonte Nunito Sans (SIL Open Font License, ver assets/fonts/OFL.txt)
tools/                    gerador do ícone (make-icon.cmd), só se o logo mudar
```

## Créditos

O app faz parte do fork de [Be-Quiet-MCHOSE](https://github.com/Ashbborn/Be-Quiet-MCHOSE), projeto
original do **Ashbborn**, que fez a engenharia reversa do firmware do V9 Pro e tornou possível
tirar os avisos de voz.

## Aviso

Projeto da comunidade, sem vínculo com a MCHOSE. Use por sua conta e risco.
