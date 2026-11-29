# Gabbi Universe for Android

Install the APK on Android 7 or later. Use the orbit icon to open the solar-system view and the magnifier to zoom in to the selected world. Tap a world to select it or move through the catalogue with the arrow buttons. Tap the face to change its expression and the dancing figure to start a dance. Drag the close-up world to turn it.

The app plays offline. It includes the same worlds, narration, and face crops as the Windows version.

## Build from source

Open the project root in Android Studio with JDK 17 and Android SDK 34. To build from a terminal with Gradle 8.2.1, run `gradle :app:assembleDebug` from the project root. The Gradle task packages the shared game assets and writes the installable debug APK to `app/build/outputs/apk/debug/app-debug.apk`.
