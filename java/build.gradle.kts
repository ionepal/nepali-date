// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Java library for Android Studio, Kotlin and any JVM. Compiled for Java 8 so it runs on every Android version.
// Publishing to Maven Central runs on CI (see README.md); signing keys and credentials come from the CI
// environment and are never stored in this repository.

plugins {
    `java-library`
    `maven-publish`
    signing
}

group = "com.ionepal"
version = "1.0.1"

repositories {
    mavenCentral()
}

java {
    withSourcesJar()
    withJavadocJar()
}

tasks.withType<JavaCompile>().configureEach {
    options.release.set(8)
    options.encoding = "UTF-8"
}

tasks.withType<Javadoc>().configureEach {
    options.encoding = "UTF-8"
    (options as StandardJavadocDocletOptions).addBooleanOption("Xdoclint:all,-missing", true)
}

tasks.jar {
    from("LICENSE") { into("META-INF") }
    manifest {
        attributes(
            "Implementation-Title" to "ionepal Nepali Date",
            "Implementation-Version" to project.version,
            "Implementation-Vendor" to "Jyotis Patro (ionepal.com)",
            "Automatic-Module-Name" to "com.ionepal.nepalidate",
        )
    }
}

// The conformance test is a plain Java program (no test framework). It reads the shared vectors in
// ../conformance/vectors.json and fails the build if any vector differs.
val conformanceTest by tasks.registering(JavaExec::class) {
    group = "verification"
    description = "Runs the shared ionepal conformance vectors."
    dependsOn(tasks.named("testClasses"))
    classpath = sourceSets["test"].runtimeClasspath
    mainClass.set("com.ionepal.nepalidate.ConformanceTest")
    args(rootProject.file("../conformance/vectors.json").absolutePath)
}
tasks.named("check") { dependsOn(conformanceTest) }

publishing {
    publications {
        create<MavenPublication>("maven") {
            artifactId = "nepali-date"
            from(components["java"])
            pom {
                name.set("ionepal Nepali Date")
                description.set(
                    "Nepali date converter (BS to AD, AD to BS) and Nepali calendar library for Java, Kotlin and " +
                        "Android: Bikram Sambat 1000-5001, date arithmetic, Nepal fiscal year, month grids, formatting " +
                        "in English, Nepali and Hindi. By Jyotis Patro (ionepal.com)."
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
        sign(publishing.publications["maven"])
    }
}
