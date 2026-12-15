package io.usbdeck.app.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import io.usbdeck.app.DeckViewModel
import io.usbdeck.app.net.ConnectionState
import io.usbdeck.app.net.Metrics

@Composable
fun Dashboard(vm: DeckViewModel = viewModel()) {
    val state by vm.client.state.collectAsStateWithLifecycle()
    val metrics by vm.client.metrics.collectAsStateWithLifecycle()
    val connected = state is ConnectionState.Connected

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(DeckColors.Background)
            .padding(horizontal = 16.dp, vertical = 10.dp),
    ) {
        StatusBar(state)
        Spacer(Modifier.size(10.dp))
        // Sem conexão, mostra os últimos valores apagados em vez de uma tela vazia.
        MetricsRow(metrics, Modifier.weight(1f).alpha(if (connected) 1f else 0.35f))
    }
}

@Composable
private fun StatusBar(state: ConnectionState) {
    val (color, label) = when (state) {
        is ConnectionState.Connected -> DeckColors.Cool to "Conectado a ${state.host} via USB"
        ConnectionState.Searching -> DeckColors.Warm to "Procurando o PC pelo cabo USB…"
    }
    Row(verticalAlignment = Alignment.CenterVertically) {
        Box(Modifier.size(10.dp).clip(CircleShape).background(color))
        Spacer(Modifier.width(8.dp))
        Text(label, color = DeckColors.Muted, fontSize = 14.sp)
    }
}

@Composable
private fun MetricsRow(m: Metrics?, modifier: Modifier) {
    Row(modifier = modifier.fillMaxWidth(), horizontalArrangement = Arrangement.spacedBy(12.dp)) {
        MetricCard(
            title = "CPU",
            subtitle = m?.cpu?.name,
            load = m?.cpu?.load,
            color = DeckColors.Cpu,
            temperature = m?.cpu?.temperature,
            detail = Format.ghz(m?.cpu?.clockMhz),
        )
        MetricCard(
            title = "GPU",
            subtitle = m?.gpu?.name,
            load = m?.gpu?.load,
            color = DeckColors.Gpu,
            temperature = m?.gpu?.temperature,
            detail = "VRAM " + Format.vram(m?.gpu?.vramUsedMb, m?.gpu?.vramTotalMb),
        )
        MetricCard(
            title = "RAM",
            subtitle = null,
            load = m?.ram?.load,
            color = DeckColors.Ram,
            temperature = null,
            showTemperature = false,
            detail = Format.usage(m?.ram?.usedGb, m?.ram?.totalGb, "GB"),
        )
    }
}

@Composable
private fun RowScope.MetricCard(
    title: String,
    subtitle: String?,
    load: Float?,
    color: Color,
    temperature: Float?,
    detail: String,
    showTemperature: Boolean = true,
) {
    Column(
        modifier = Modifier
            .weight(1f)
            .fillMaxHeight()
            .clip(RoundedCornerShape(16.dp))
            .background(DeckColors.Card)
            .padding(12.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
    ) {
        Text(title, color = color, fontSize = 18.sp, fontWeight = FontWeight.Bold)
        Text(
            subtitle ?: " ",
            color = DeckColors.Muted,
            fontSize = 11.sp,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis,
        )
        Gauge(
            percent = load,
            color = color,
            modifier = Modifier.weight(1f).padding(vertical = 6.dp),
        )
        if (showTemperature) {
            Text(
                Format.temperature(temperature),
                color = heatColor(temperature),
                fontSize = 22.sp,
                fontWeight = FontWeight.SemiBold,
            )
        }
        Text(detail, color = DeckColors.Muted, fontSize = 13.sp, maxLines = 1)
    }
}

private fun heatColor(temp: Float?): Color = when (Format.heat(temp)) {
    Format.Heat.COOL -> DeckColors.Cool
    Format.Heat.WARM -> DeckColors.Warm
    Format.Heat.HOT -> DeckColors.Hot
    Format.Heat.UNKNOWN -> DeckColors.Muted
}
