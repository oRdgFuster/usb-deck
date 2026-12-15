# Arquitetura do USB-Deck

## Decisões

| Tema | Escolha | Por quê |
|---|---|---|
| Servidor no PC | C# / .NET 10, executável único | Acesso nativo no Windows a sensores (LibreHardwareMonitor), à mídia do sistema e ao volume. Um `.exe` sem dependências. |
| App Android | Kotlin + Jetpack Compose, minSdk 26 | Compatível com Android 11 (API 30), leve, UI reativa. |
| Transporte | WebSocket + JSON | Bidirecional (métricas descem, comandos sobem), baixa latência, fácil de depurar. |
| Conexão física | `adb reverse` pelo cabo USB | O celular sempre fala com `127.0.0.1:8765`; nada de IP nem Wi-Fi. |

## Conexão USB

1. O servidor procura o `adb.exe` e roda `adb devices` a cada 2 s.
2. Para cada celular autorizado, roda `adb -s <serial> reverse tcp:8765 tcp:8765` e reaplica a cada 20 s
   (se o servidor do adb reiniciar, o túnel some sem aviso).
3. Opcionalmente abre o app (`adb shell am start`).
4. O app tenta conectar em `ws://127.0.0.1:8765/ws` em loop (0,5 s a 5 s de espera) e usa ping a cada 5 s
   para perceber rápido que o cabo saiu.

Segurança: o servidor escuta só em `127.0.0.1` e recusa conexões que trazem o cabeçalho `Origin`
(ou seja, vindas de páginas web no navegador do PC). Isso importa a partir da Fase 4, quando o celular
poderá disparar atalhos no PC.

## Protocolo (versão 1)

Toda mensagem é `{ "type": "...", "data": { ... } }`.

PC → celular:

| type | data |
|---|---|
| `hello` | `{ protocol, host }`, enviado ao conectar |
| `metrics` | `{ cpu: {name, load, temperature, clockMhz}, gpu: {name, load, temperature, vramUsedMb, vramTotalMb}, ram: {usedGb, totalGb, load}, timestamp }` |

Qualquer campo pode ser `null` quando o sensor não existe. Tipos desconhecidos são ignorados pelos dois
lados, então versões diferentes de app e servidor convivem.

Celular → PC: comandos a partir da Fase 2 (`{ "type": "media", "data": { "action": "playPause" } }` etc.).

## Fases

1. **Conexão USB + monitor de sistema** (esta entrega): CPU, GPU AMD, RAM e temperaturas.
2. **Mídia**: música atual, artista e capa do Spotify pela API de mídia do Windows
   (`GlobalSystemMediaTransportControlsSessionManager`), play/pause, próxima, anterior e volume do sistema.
3. **Claude**: uso do plano Pro no Claude Desktop. Não há API pública para os limites do plano,
   então as opções serão avaliadas no início da fase (ver abaixo).
4. **Atalhos estilo Stream Deck**: grade de botões configuráveis (abrir app, tecla de atalho, URL, script),
   definidos num arquivo de configuração no PC.
5. **Acabamento**: ícone na bandeja, iniciar com o Windows sem pedir administrador toda vez
   (Agendador de Tarefas), instalador.

## Fase 3: de onde tirar os dados do Claude

Contexto: Claude Desktop, plano Pro.

- **Página de uso do claude.ai**: é o único lugar que mostra o uso da sessão e o limite semanal do plano.
  Ler isso exige a sessão logada (cookie), por um endpoint não documentado que pode mudar sem aviso.
  Caminho mais seguro: uma pequena extensão de navegador que lê a página enquanto você está logado e manda só
  os números para o servidor local, sem que o servidor guarde credenciais.
- **Claude Code**: o plano Pro inclui o Claude Code. Se você usar, ele grava logs locais com tokens por
  sessão e projeto, que o servidor lê de forma estável e oficial.
- **API da Anthropic**: só cobre uso de chaves de API (cobrança separada), não o plano Pro.
