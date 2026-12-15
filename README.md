# USB-Deck

Painel de controle e monitoramento para o PC rodando num celular Android (Motorola One Fusion, Android 11),
conectado **só pelo cabo USB**. Estilo Stream Deck + dashboard secundário.

```
┌──────────── PC (Windows) ────────────┐          cabo USB          ┌──── Celular (Android) ────┐
│ UsbDeck.Server.exe                   │                            │ App USB-Deck              │
│  • lê CPU/GPU/RAM/temperaturas       │  adb reverse tcp:8765      │  • conecta em             │
│  • WebSocket em 127.0.0.1:8765       │ ◀────────────────────────▶ │    ws://127.0.0.1:8765    │
│  • cria o túnel adb sozinho          │                            │  • tela sempre ligada     │
└──────────────────────────────────────┘                            └───────────────────────────┘
```

Detalhes de arquitetura, protocolo e fases: [docs/ARQUITETURA.md](docs/ARQUITETURA.md).

## Estrutura

| Pasta | O que é |
|---|---|
| `server/` | Servidor do PC em C# / .NET 10 (`UsbDeck.Server`) e seus testes |
| `android/` | App Android em Kotlin + Jetpack Compose |
| `.github/workflows/build.yml` | Gera o `.exe` e o `.apk` automaticamente a cada push |

## Primeiro teste (Fase 1), sem Android Studio

Você não precisa instalar Android Studio nem .NET: o GitHub compila tudo.

1. **Baixe os arquivos compilados.** No GitHub, abra a aba **Actions**, clique na execução mais recente
   do workflow `build` e baixe os dois artefatos: `UsbDeck-Server-win-x64` e `UsbDeck-Android-apk`.
2. **Baixe o adb.** Em <https://developer.android.com/tools/releases/platform-tools>, baixe
   "SDK Platform-Tools for Windows" e extraia. Copie a pasta `platform-tools` para dentro da pasta do
   servidor, ficando assim:
   ```
   UsbDeck-Server\
     UsbDeck.Server.exe
     appsettings.json
     platform-tools\adb.exe
   ```
3. **Plugue o celular** com a depuração USB ativada. Na primeira vez, o celular mostra
   "Permitir depuração USB?": marque "Sempre permitir neste computador" e toque em Permitir.
4. **Instale o app** (só na primeira vez e a cada versão nova). Abra um terminal na pasta do servidor:
   ```powershell
   .\platform-tools\adb.exe install -r C:\caminho\para\usbdeck.apk
   ```
5. **Rode o servidor**: dê dois cliques em `UsbDeck.Server.exe` e aceite o pedido de administrador
   (necessário para ler temperaturas). Ele cria o túnel USB e abre o app no celular sozinho.

Pronto: o painel mostra CPU, GPU e RAM atualizando a cada segundo. Se você tirar o cabo e plugar de novo,
tudo reconecta sem fazer nada.

### Se algo não aparecer

- **Temperatura da CPU mostra `--`**: rode como administrador. Se continuar, instale o driver PawnIO
  (usado pela LibreHardwareMonitor): `winget install namazso.PawnIO` e reinicie o servidor.
- **"adb.exe não encontrado"** no console: confira o passo 2 ou preencha `AdbPath` no `appsettings.json`.
- **"pediu autorização"** no console: desbloqueie o celular e aceite o aviso de depuração USB.
- **App fica em "Procurando o PC pelo cabo USB…"**: veja se o console do servidor mostra
  "Túnel USB ativo". Teste manual: `.\platform-tools\adb.exe reverse --list` deve listar `tcp:8765`.

## Configuração (`appsettings.json`)

| Chave | Padrão | Para que serve |
|---|---|---|
| `Port` | `8765` | Porta do WebSocket (no PC e no túnel) |
| `MetricsIntervalMs` | `1000` | Intervalo entre leituras de sensores |
| `AdbPath` | vazio | Caminho do `adb.exe`, se não estiver ao lado do servidor nem no PATH |
| `AutoLaunchApp` | `true` | Abre o app no celular quando ele é plugado |

## Desenvolvimento

```bash
# Servidor (compila em qualquer SO; roda só no Windows)
dotnet test server/UsbDeck.slnx

# App (precisa do Android SDK; no CI isso já está pronto)
cd android && ./gradlew testDebugUnitTest assembleDebug
```
