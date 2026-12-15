package io.usbdeck.app.ui

import kotlin.math.roundToInt

/** Formatação dos números do painel. "--" quando o PC não informou o valor. */
object Format {
    const val NONE = "--"

    fun percent(v: Float?): String = v?.let { "${it.roundToInt()}%" } ?: NONE

    fun temperature(v: Float?): String = v?.let { "${it.roundToInt()}°C" } ?: NONE

    fun ghz(mhz: Float?): String = mhz?.let { String.format(java.util.Locale.US, "%.2f GHz", it / 1000f) } ?: NONE

    fun gb(v: Float?): String = v?.let { String.format(java.util.Locale.US, "%.1f", it) } ?: NONE

    fun usage(used: Float?, total: Float?, unit: String): String =
        if (used == null && total == null) NONE else "${gb(used)} / ${gb(total)} $unit"

    fun vram(usedMb: Float?, totalMb: Float?): String =
        usage(usedMb?.div(1024f), totalMb?.div(1024f), "GB")

    enum class Heat { COOL, WARM, HOT, UNKNOWN }

    fun heat(temp: Float?): Heat = when {
        temp == null -> Heat.UNKNOWN
        temp < 65f -> Heat.COOL
        temp < 82f -> Heat.WARM
        else -> Heat.HOT
    }
}
