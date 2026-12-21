// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// How the core library is found
// -----------------------------
// :lib declares the published coordinate `com.ionepal:nepali-date:1.0.0` (gradle/libs.versions.toml), so the
// POM and Gradle module metadata of `com.ionepal:nepali-date-picker` always name that artifact.
//
// During development (and on CI, where this folder sits next to ../java) the Java library is built from source
// as a Gradle *composite build*: `includeBuild("../java")` plus an explicit dependency substitution that replaces
// the module `com.ionepal:nepali-date` with the root project of ../java. Nothing has to be published to Maven
// Local first, and a change in ../java is picked up at once.
//
// To build against the artifact from Maven Central instead (for example to check a release), run Gradle with
// `-Pionepal.useLocalCore=false`, or copy this folder somewhere without ../java next to it.

pluginManagement {
    repositories {
        google()
        mavenCentral()
        gradlePluginPortal()
    }
}

dependencyResolutionManagement {
    repositoriesMode.set(RepositoriesMode.FAIL_ON_PROJECT_REPOS)
    repositories {
        google()
        mavenCentral()
    }
}

rootProject.name = "nepali-date-picker-android"

val useLocalCore: Boolean = (providers.gradleProperty("ionepal.useLocalCore").orNull ?: "true").toBoolean()
val localCore = java.io.File(rootDir, "../java/settings.gradle.kts")

if (useLocalCore && localCore.isFile) {
    includeBuild("../java") {
        dependencySubstitution {
            substitute(module("com.ionepal:nepali-date")).using(project(":"))
        }
    }
}

include(":lib")
include(":sample")
