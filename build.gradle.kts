plugins {
    id("java")
    id("application")
    id("org.openjfx.javafxplugin") version "0.1.0"
}

group = "io.github.mrfastwind"
version = "1.0-SNAPSHOT"

repositories {
    mavenCentral()
}

java {
    toolchain {
        languageVersion.set(JavaLanguageVersion.of(25))
    }
}

val javafxVersion = "25"
val javafxPlatform = "linux"

javafx {
    version = "25"
    modules ("javafx.controls","javafx.fxml")
}


dependencies {
    implementation(project(":steam-core"))
    testImplementation(platform("org.junit:junit-bom:6.0.0"))
    testImplementation("org.junit.jupiter:junit-jupiter")
    testRuntimeOnly("org.junit.platform:junit-platform-launcher")
}


application {
    mainClass.set("io.github.mrfastwind.steamlibraryfixer.ui.MainApp")
    applicationDefaultJvmArgs = listOf(
        "--module-path", "/home/fastwind/.gradle/caches/modules-2/files-2.1/org.openjfx/javafx-controls/21/db6e8350bc0dbf96d19adb38e93d6126b4e2f052:/home/fastwind/.gradle/caches/modules-2/files-2.1/org.openjfx/javafx-graphics/21/a734e04a70edc6b76f3628e88ca097513560ab17:/home/fastwind/.gradle/caches/modules-2/files-2.1/org.openjfx/javafx-fxml/21/b750203c47c36fec228b9573782f960464d01ca8:/home/fastwind/.gradle/caches/modules-2/files-2.1/org.openjfx/javafx-base/21/c1ad0fb1259de26d47a7184ebf40bc6bb88e753f",
        "--add-modules", "javafx.controls,javafx.fxml,javafx.graphics",
        "--add-opens", "javafx.graphics/javafx.scene=ALL-UNNAMED"
    )
}

tasks.jar {
    manifest {
        attributes("Main-Class" to "io.github.mrfastwind.steamlibraryfixer.ui.MainApp")
    }
}

tasks.test {
    useJUnitPlatform()
}