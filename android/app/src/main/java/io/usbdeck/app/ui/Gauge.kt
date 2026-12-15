package io.usbdeck.app.ui

import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.sp

private const val START_ANGLE = 135f
private const val SWEEP = 270f

/** Medidor circular de 0 a 100%, com animação suave entre leituras. */
@Composable
fun Gauge(
    percent: Float?,
    color: Color,
    modifier: Modifier = Modifier,
) {
    val target = (percent ?: 0f).coerceIn(0f, 100f) / 100f
    val animated by animateFloatAsState(targetValue = target, animationSpec = tween(600), label = "gauge")

    Box(modifier = modifier.aspectRatio(1f), contentAlignment = Alignment.Center) {
        Canvas(modifier = Modifier.fillMaxSize()) {
            val stroke = size.minDimension * 0.09f
            val topLeft = Offset(stroke / 2, stroke / 2)
            val arcSize = Size(size.width - stroke, size.height - stroke)
            val style = Stroke(width = stroke, cap = StrokeCap.Round)
            drawArc(DeckColors.Track, START_ANGLE, SWEEP, false, topLeft, arcSize, style = style)
            if (percent != null) {
                drawArc(color, START_ANGLE, SWEEP * animated, false, topLeft, arcSize, style = style)
            }
        }
        Text(
            text = Format.percent(percent),
            color = DeckColors.Text,
            fontSize = 30.sp,
            fontWeight = FontWeight.Bold,
        )
    }
}
