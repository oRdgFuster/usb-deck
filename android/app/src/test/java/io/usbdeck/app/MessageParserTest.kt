package io.usbdeck.app

import io.usbdeck.app.net.MessageParser
import io.usbdeck.app.net.ServerMessage
import io.usbdeck.app.ui.Format
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class MessageParserTest {
    @Test
    fun parsesHello() {
        val msg = MessageParser.parse("""{"type":"hello","data":{"protocol":1,"host":"DESKTOP"}}""")
        assertEquals("DESKTOP", (msg as ServerMessage.HelloMsg).hello.host)
    }

    @Test
    fun parsesMetricsWithNullsAndUnknownFields() {
        // Mesmo formato que o servidor .NET produz (veja ProtocolTests.cs).
        val json = """{"type":"metrics","data":{"cpu":{"name":"Ryzen","load":23.5,"temperature":null,"clockMhz":4451,"extra":1},
            "gpu":null,"ram":{"usedGb":9.9,"totalGb":16,"load":61.7},"timestamp":123}}"""
        val m = (MessageParser.parse(json) as ServerMessage.MetricsMsg).metrics
        assertEquals(23.5f, m.cpu!!.load)
        assertNull(m.cpu!!.temperature)
        assertNull(m.gpu)
        assertEquals(16f, m.ram!!.totalGb)
    }

    @Test
    fun invalidJsonDoesNotCrash() {
        assertTrue(MessageParser.parse("not json") is ServerMessage.Unknown)
        assertTrue(MessageParser.parse("""{"type":"future-thing","data":{}}""") is ServerMessage.Unknown)
    }

    @Test
    fun formatsValues() {
        assertEquals("--", Format.percent(null))
        assertEquals("24%", Format.percent(23.5f))
        assertEquals("61°C", Format.temperature(61.2f))
        assertEquals("4.45 GHz", Format.ghz(4451f))
        assertEquals("2.0 / 8.0 GB", Format.vram(2048f, 8176f))
        assertEquals(Format.Heat.HOT, Format.heat(90f))
    }
}
