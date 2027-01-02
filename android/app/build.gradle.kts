import java.util.Properties

plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
    id("org.jetbrains.kotlin.plugin.compose")
}

// 페이지 안에서 도는 코드와 공용 접미사 목록은 PC 판과 같은 파일을 씀 (../src/Scripts)
val shared = tasks.register<Copy>("sharedScripts") { from(rootProject.file("../src/Scripts")) { include("psl.txt", "scriptlets.js", "early.js", "fp.js", "readability.js", "yt.js", "fix.js", "sel.js", "text.js", "mark.js", "ctx.js", "find.js", "here.js", "grab.js", "spot.js", "pins.js", "calm.txt") }; into(layout.buildDirectory.dir("shared/js")) }

android {
    namespace = "com.namulabs.connet"
    compileSdk = 35
    defaultConfig {
        applicationId = "com.namulabs.connet"
        minSdk = 26
        targetSdk = 35
        versionCode = 25
        versionName = "0.14.1"
        buildConfigField("String", "UPDATE_BASE", "\"" + ((findProperty("updateBase") as String?) ?: "") + "\"")   // 업데이트 시험용 주소 (배포판은 빈칸)
        buildConfigField("boolean", "SELF_UPDATE", "true")
        testInstrumentationRunner = "androidx.test.runner.AndroidJUnitRunner"
    }
    // 배포 키: android/signing (저장소에 넣지 말 것 · 잃어버리면 업데이트 불가). 없으면 debug 키
    val ksFile = rootProject.file("signing/keystore.properties")
    val ks = Properties().apply { if (ksFile.exists()) ksFile.inputStream().use { load(it) } }
    signingConfigs {
        if (ksFile.exists()) create("release") {
            storeFile = rootProject.file("signing/" + ks.getProperty("storeFile")); storePassword = ks.getProperty("storePassword")
            keyAlias = ks.getProperty("keyAlias"); keyPassword = ks.getProperty("keyPassword")
        }
    }
    buildTypes {
        debug { applicationIdSuffix = ".test" }          // 시험용: 진짜 앱과 겹치지 않음
        release {
            isMinifyEnabled = true; isShrinkResources = true
            proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"), "proguard-rules.pro")
            signingConfig = signingConfigs.findByName("release") ?: signingConfigs.getByName("debug")
        }
    }
    // 배포판과 같은 방식으로 줄인 시험판 (속도 재기 · 화면 시험). 시험용 문(TestDoor)이 들어 있음
    buildTypes { create("perf") { initWith(getByName("release")); applicationIdSuffix = ".test"; signingConfig = signingConfigs.getByName("debug"); matchingFallbacks += "release" } }
    sourceSets["perf"].java.srcDir("src/debug/java"); sourceSets["perf"].manifest.srcFile("src/debug/AndroidManifest.xml")
    sourceSets["main"].assets.srcDir(layout.buildDirectory.dir("shared"))
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
    kotlinOptions { jvmTarget = "17"; freeCompilerArgs += listOf("-opt-in=androidx.compose.foundation.layout.ExperimentalLayoutApi", "-opt-in=androidx.compose.foundation.ExperimentalFoundationApi") }
    buildFeatures { compose = true; buildConfig = true }
    testOptions { unitTests.isReturnDefaultValues = true; unitTests.all { it.systemProperty("lists", System.getenv("CN_LISTS") ?: ""); it.testLogging.showStandardStreams = true } }
    androidResources { localeFilters += listOf("ko", "en") }
    lint { checkReleaseBuilds = false }
    packaging { resources { excludes += setOf("META-INF/LICENSE*", "META-INF/NOTICE*", "META-INF/DEPENDENCIES", "META-INF/*.version", "META-INF/versions/9/module-info.class", "DebugProbesKt.bin") } }
}
tasks.named("preBuild") { dependsOn(shared) }

dependencies {
    val bom = platform("androidx.compose:compose-bom:2024.12.01")
    implementation(bom)
    implementation("androidx.core:core-ktx:1.15.0")
    implementation("androidx.activity:activity-compose:1.9.3")
    implementation("androidx.lifecycle:lifecycle-runtime-ktx:2.8.7")
    implementation("androidx.compose.ui:ui")
    implementation("androidx.compose.foundation:foundation")
    implementation("androidx.compose.material3:material3")
    implementation("androidx.compose.material:material-icons-extended")
    implementation("org.jetbrains.kotlinx:kotlinx-coroutines-android:1.9.0")
    implementation("androidx.webkit:webkit:1.18.0")
    testImplementation("junit:junit:4.13.2")
    testImplementation("org.json:json:20240303")
}
