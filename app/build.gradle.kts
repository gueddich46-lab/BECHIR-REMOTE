plugins { id("com.android.application") }
android {
 namespace = "com.bechir.remote"
 compileSdk = 35
 defaultConfig { applicationId = "com.bechir.remote"; minSdk = 26; targetSdk = 34; versionCode = 5; versionName = "0.4.1" }
 compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
}
configurations.configureEach { resolutionStrategy.force("org.jetbrains.kotlin:kotlin-stdlib:1.8.22", "org.jetbrains.kotlin:kotlin-stdlib-jdk7:1.8.22", "org.jetbrains.kotlin:kotlin-stdlib-jdk8:1.8.22") }
dependencies {
 implementation("com.google.zxing:core:3.5.3")
 implementation("com.journeyapps:zxing-android-embedded:4.3.0")
 implementation("androidx.core:core:1.13.1")
 implementation("androidx.fragment:fragment:1.6.2")
}
