#!/bin/sh
# ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
# Compiles the library for Java 8 (every Android version) and runs the shared conformance vectors.
# Needs only a JDK (9 or later, for --release); no Gradle, Maven or test library.
set -e
cd "$(dirname "$0")"
# class path separator: ";" on Windows (Git Bash, MSYS, Cygwin), ":" elsewhere
case "$(uname -s)" in MINGW*|MSYS*|CYGWIN*) SEP=";" ;; *) SEP=":" ;; esac
rm -rf build/classes build/test-classes
javac --release 8 -encoding UTF-8 -Xlint:all -d build/classes $(find src/main/java -name '*.java')
javac --release 8 -encoding UTF-8 -cp build/classes -d build/test-classes $(find src/test/java -name '*.java')
java -cp "build/classes${SEP}build/test-classes" com.ionepal.nepalidate.ConformanceTest ../conformance/vectors.json
