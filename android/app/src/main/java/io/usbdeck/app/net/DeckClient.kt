package io.usbdeck.app.net

import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.Response
import okhttp3.WebSocket
import okhttp3.WebSocketListener
import java.util.concurrent.TimeUnit

sealed interface ConnectionState {
    data object Searching : ConnectionState
    data class Connected(val host: String) : ConnectionState
}

/**
 * Conexão com o servidor do PC. O endereço é sempre 127.0.0.1: o servidor do PC cria um
 * "adb reverse" que leva essa porta pelo cabo USB. Se o cabo sair, tenta de novo sozinho.
 */
class DeckClient(
    private val scope: CoroutineScope,
    private val url: String = "ws://127.0.0.1:8765/ws",
) {
    private val http = OkHttpClient.Builder()
        .connectTimeout(3, TimeUnit.SECONDS)
        .readTimeout(0, TimeUnit.SECONDS)
        // Ping a cada 5s: detecta cabo desconectado rapidamente.
        .pingInterval(5, TimeUnit.SECONDS)
        .build()

    private val _state = MutableStateFlow<ConnectionState>(ConnectionState.Searching)
    val state: StateFlow<ConnectionState> = _state.asStateFlow()

    private val _metrics = MutableStateFlow<Metrics?>(null)
    val metrics: StateFlow<Metrics?> = _metrics.asStateFlow()

    @Volatile private var socket: WebSocket? = null
    private var job: Job? = null

    fun start() {
        if (job?.isActive == true) return
        job = scope.launch {
            var backoffMs = 500L
            while (isActive) {
                val closed = CompletableDeferred<Unit>()
                var gotHello = false
                val request = Request.Builder().url(url).build()
                socket = http.newWebSocket(request, object : WebSocketListener() {
                    override fun onMessage(webSocket: WebSocket, text: String) {
                        when (val msg = MessageParser.parse(text)) {
                            is ServerMessage.HelloMsg -> {
                                gotHello = true
                                _state.value = ConnectionState.Connected(msg.hello.host)
                            }
                            is ServerMessage.MetricsMsg -> _metrics.value = msg.metrics
                            is ServerMessage.Unknown -> Unit
                        }
                    }

                    override fun onClosing(webSocket: WebSocket, code: Int, reason: String) {
                        webSocket.close(1000, null)
                        closed.complete(Unit)
                    }

                    override fun onClosed(webSocket: WebSocket, code: Int, reason: String) {
                        closed.complete(Unit)
                    }

                    override fun onFailure(webSocket: WebSocket, t: Throwable, response: Response?) {
                        closed.complete(Unit)
                    }
                })

                closed.await()
                socket = null
                _state.value = ConnectionState.Searching

                // Volta rápido depois de uma conexão boa; vai espaçando se o PC não responde.
                backoffMs = if (gotHello) 500L else (backoffMs * 2).coerceAtMost(5_000L)
                delay(backoffMs)
            }
        }
    }

    /** Envia um comando ao PC (usado a partir da Fase 2). */
    fun send(json: String): Boolean = socket?.send(json) ?: false

    fun stop() {
        job?.cancel()
        job = null
        socket?.close(1000, null)
        socket = null
    }
}
