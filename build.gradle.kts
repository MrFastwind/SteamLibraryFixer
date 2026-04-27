plugins {
    id("java")
    id("application")
}

group = "io.github.mrfastwind"
version = "1.0-SNAPSHOT"

repositories {
    mavenCentral()
}

dependencies {
    implementation(project(":steam-core"))
    testImplementation(platform("org.junit:junit-bom:6.0.0"))
    testImplementation("org.junit.jupiter:junit-jupiter")
    testRuntimeOnly("org.junit.platform:junit-platform-launcher")
}

application {
    mainClass.set("io.github.mrfastwind.steamlibraryfixer.ui.Main")
}

tasks.test {
    useJUnitPlatform()
}