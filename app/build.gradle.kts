plugins {
    id("com.android.application")
}

val gameAssets = layout.buildDirectory.dir("generated/gameAssets")
val prepareGameAssets by tasks.registering(Sync::class) {
    into(gameAssets)
    from(rootProject.file("windows/Assets")) {
        include("worlds.json", "*.wav")
    }
    from(rootProject.file("Face gallery/Crops")) {
        include("*.jpg")
        into("crew")
    }
}

android {
    namespace = "com.gabbiuniverse"
    compileSdk = 34

    defaultConfig {
        applicationId = "com.gabbiuniverse"
        minSdk = 24
        targetSdk = 34
        versionCode = 1
        versionName = "1.0"
    }

    sourceSets["main"].assets.srcDir(gameAssets)
    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    androidResources {
        noCompress += "wav"
    }
}

tasks.named("preBuild") { dependsOn(prepareGameAssets) }
