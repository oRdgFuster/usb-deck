package io.usbdeck.app

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import io.usbdeck.app.net.DeckClient

class DeckViewModel : ViewModel() {
    val client = DeckClient(viewModelScope).also { it.start() }

    override fun onCleared() {
        client.stop()
    }
}
