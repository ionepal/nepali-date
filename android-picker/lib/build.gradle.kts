// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Android library com.ionepal:nepali-date-picker: classic Views + Jetpack Compose pickers built on
// com.ionepal:nepali-date (which stays Java 8 bytecode with no dependencies).
// Publishing runs on CI; signing keys come from the CI environment and are never stored in this repository.

import org.jetbrains.kotlin.gradle.dsl.JvmTarget
import org.jetbrains.kotlin.gradle.tasks.KotlinCompile

plugins {
    alias(libs.plugins.android.library)
    alias(libs.plugins.kotlin.android)
    alias(libs.plugins.kotlin.compose)
    `maven-publish`
    signing
}

group = "com.ionepal"
version = "1.0.1"

android {
    namespace = "com.ionepal.nepalidatepicker"
    compileSdk = 35

    defaultConfig {
        minSdk = 21
        testInstrumentationRunner = "androidx.test.runner.AndroidJUnitRunner"
        consumerProguardFiles("consumer-rules.pro")
    }

    buildTypes {
        release {
            isMinifyEnabled = false
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_11
        targetCompatibility = JavaVersion.VERSION_11
    }

    buildFeatures {
        compose = true
    }

    // The instrumented-test APK would otherwise target minSdk (21): on API 23+ devices Android then shows the
    // legacy "review permissions" screen over every test activity and the emulator tests hang.
    testOptions {
        targetSdk = 35
    }
    lint {
        targetSdk = 35
    }

    publishing {
        singleVariant("release") {
            withSourcesJar()
            withJavadocJar()
        }
    }
}

tasks.withType<KotlinCompile>().configureEach {
    compilerOptions {
        jvmTarget.set(JvmTarget.JVM_11)
    }
}

dependencies {
    // The core date library. In this repository it is built from ../java (see settings.gradle.kts).
    api(libs.ionepal.nepali.date)

    implementation(libs.androidx.core.ktx)
    implementation(libs.androidx.customview)

    // Compose types (Modifier, Color, …) are part of the public Compose API, so they are `api`.
    api(platform(libs.compose.bom))
    api(libs.compose.ui)
    api(libs.compose.foundation)
    api(libs.compose.material3)

    testImplementation(libs.junit)

    androidTestImplementation(platform(libs.compose.bom))
    androidTestImplementation(libs.compose.ui.test.junit4)
    androidTestImplementation(libs.androidx.test.ext.junit)
    androidTestImplementation(libs.androidx.test.runner)
    androidTestImplementation(libs.androidx.test.core)
    androidTestImplementation(libs.androidx.test.espresso.core)
    // Declares androidx.activity.ComponentActivity in the test manifest (used by Compose and Espresso tests).
    debugImplementation(libs.compose.ui.test.manifest)
}

publishing {
    publications {
        register<MavenPublication>("release") {
            groupId = "com.ionepal"
            artifactId = "nepali-date-picker"
            version = "1.0.1"
            afterEvaluate {
                from(components["release"])
            }
            pom {
                name.set("ionepal Nepali Date Picker for Android")
                description.set(
                    "Nepali date picker (Bikram Sambat calendar) for Android: classic View, dialog and input field, and " +
                        "Jetpack Compose. Single date or range, AD dates, English, Nepali and Hindi. By Jyotis Patro " +
                        "(ionepal.com)."
                )
                url.set("https://ionepal.com/nepali-date-picker")
                licenses {
                    license {
                        name.set("ionepal Nepali Date Licence")
                        url.set("https://github.com/ionepal/nepali-date/blob/main/LICENSE")
                        distribution.set("repo")
                    }
                }
                developers {
                    developer {
                        name.set("Jyotis Patro")
                        email.set("info@ionepal.com")
                        organization.set("Three Sixty Media House Pvt. Ltd.")
                        organizationUrl.set("https://ionepal.com")
                        url.set("https://ionepal.com")
                    }
                }
                scm {
                    url.set("https://github.com/ionepal/nepali-date")
                    connection.set("scm:git:https://github.com/ionepal/nepali-date.git")
                    developerConnection.set("scm:git:ssh://git@github.com/ionepal/nepali-date.git")
                }
            }
        }
    }
    repositories {
        // The CI release job publishes here (or uploads this staging folder to the Central Portal).
        maven {
            name = "staging"
            url = uri(layout.buildDirectory.dir("staging-deploy"))
        }
    }
}

signing {
    // Signing is required only when a key is provided (on CI). Local builds stay unsigned.
    val signingKey: String? = System.getenv("SIGNING_KEY")
    val signingPassword: String? = System.getenv("SIGNING_PASSWORD")
    isRequired = signingKey != null
    if (signingKey != null) {
        useInMemoryPgpKeys(signingKey, signingPassword)
        sign(publishing.publications)
    }
}
