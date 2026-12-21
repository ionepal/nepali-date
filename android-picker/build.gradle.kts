// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Root build: declares the plugins (with the versions pinned in gradle/libs.versions.toml) without applying them.

plugins {
    alias(libs.plugins.android.library) apply false
    alias(libs.plugins.android.application) apply false
    alias(libs.plugins.kotlin.android) apply false
    alias(libs.plugins.kotlin.compose) apply false
}
