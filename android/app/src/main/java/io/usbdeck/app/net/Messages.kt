package io.usbdeck.app.net

import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.decodeFromJsonElement
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.jsonPrimitive

// Espelha o protocolo do servidor (server/UsbDeck.Server/Protocol.cs). Campos ausentes viram null.

@Serializable
data class CpuInfo(
    val name: String = "",
    val load: Float? = null,
    val temperature: Float? = null,
    val clockMhz: Float? = null,
)

@Serializable
data class GpuInfo(
    val name: String = "",
    val load: Float? = null,
    val temperature: Float? = null,
    val vramUsedMb: Float? = null,
    val vramTotalMb: Float? = null,
)

@Serializable
data class RamInfo(
    val usedGb: Float? = null,
    val totalGb: Float? = null,
    val load: Float? = null,
)

@Serializable
data class Metrics(
    val cpu: CpuInfo? = null,
    val gpu: GpuInfo? = null,
    val ram: RamInfo? = null,
    val timestamp: Long = 0,
)

@Serializable
data class Hello(val protocol: Int = 0, val host: String = "")

sealed interface ServerMessage {
    data class HelloMsg(val hello: Hello) : ServerMessage
    data class MetricsMsg(val metrics: Metrics) : ServerMessage
    data class Unknown(val type: String) : ServerMessage
}

object MessageParser {
    private val json = Json {
        ignoreUnknownKeys = true
        explicitNulls = false
        coerceInputValues = true
    }

    /** Converte uma mensagem {"type": ..., "data": ...} vinda do PC. Nunca lança exceção. */
    fun parse(text: String): ServerMessage = try {
        val root = json.parseToJsonElement(text).jsonObject
        val type = root["type"]?.jsonPrimitive?.content ?: ""
        val data = root["data"] ?: JsonObject(emptyMap())
        when (type) {
            "hello" -> ServerMessage.HelloMsg(json.decodeFromJsonElement<Hello>(data))
            "metrics" -> ServerMessage.MetricsMsg(json.decodeFromJsonElement<Metrics>(data))
            else -> ServerMessage.Unknown(type)
        }
    } catch (e: Exception) {
        ServerMessage.Unknown("invalid")
    }
}
