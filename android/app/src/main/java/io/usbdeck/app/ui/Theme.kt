package io.usbdeck.app.ui

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color

object DeckColors {
    val Background = Color(0xFF000000)
    val Card = Color(0xFF15171C)
    val Track = Color(0xFF2A2E37)
    val Text = Color(0xFFECEFF4)
    val Muted = Color(0xFF8A919E)
    val Cpu = Color(0xFF4FC3F7)
    val Gpu = Color(0xFFE57373)
    val Ram = Color(0xFF81C784)
    val Cool = Color(0xFF81C784)
    val Warm = Color(0xFFFFB74D)
    val Hot = Color(0xFFFF5252)
}

@Composable
fun UsbDeckTheme(content: @Composable () -> Unit) {
    MaterialTheme(
        colorScheme = darkColorScheme(
            background = DeckColors.Background,
            surface = DeckColors.Card,
            onBackground = DeckColors.Text,
            onSurface = DeckColors.Text,
        ),
        content = content,
    )
}
