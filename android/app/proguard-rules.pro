# kotlinx.serialization
-keepattributes *Annotation*, InnerClasses
-keepclassmembers @kotlinx.serialization.Serializable class io.usbdeck.app.** {
    *** Companion;
    kotlinx.serialization.KSerializer serializer(...);
}
