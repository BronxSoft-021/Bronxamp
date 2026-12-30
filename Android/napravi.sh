#!/usr/bin/env bash
# Builds the phone app without Gradle or any library: aapt2, javac, d8, zipalign, apksigner.
# The signing key lives outside the repository; updates must be signed with the same one.
set -euo pipefail
cd "$(dirname "$0")"
VERZIJA=$(grep -oE '<Version>[0-9.]+' ../Bronxamp.csproj | cut -d'>' -f2)
KOD=${VERZIJA##*.}$(echo "$VERZIJA" | cut -d. -f3)
RAZVOJ=${RAZVOJ:-/c/Users/$USERNAME/develop}
JDK=$(ls -d "$RAZVOJ"/jdk/*/ | head -1)
export JAVA_HOME=$(cygpath -w "$JDK")
BT=$RAZVOJ/android-sdk/build-tools/35.0.0
JAR=$(cygpath -w "$RAZVOJ/android-sdk/platforms/android-35/android.jar")
POTPIS=$RAZVOJ/bronxamp-potpis
for audio in prekid odbrojavanje; do
    if [ ! -s "res/raw/$audio.mp3" ]; then
        echo "Missing or empty audio: res/raw/$audio.mp3" >&2
        exit 1
    fi
done
B=build
rm -rf $B && mkdir -p $B/gen $B/classes $B/dex $B/test ../dist

"$JDK/bin/javac" -encoding utf-8 -d $B/test src/rs/bronxsoft/bronxamp/Dogadjaji.java test/DogadjajiTest.java
"$JDK/bin/java" -cp $B/test rs.bronxsoft.bronxamp.DogadjajiTest

"$BT/aapt2" compile --dir res -o $B/res.zip
"$BT/aapt2" link -o $B/app.apk -I "$JAR" --manifest AndroidManifest.xml --java $B/gen \
    --min-sdk-version 26 --target-sdk-version 35 --version-code "$KOD" --version-name "$VERZIJA" $B/res.zip
"$JDK/bin/javac" -encoding utf-8 -Xlint:-options -source 11 -target 11 -classpath "$JAR" -d $B/classes \
    $(find src $B/gen -name '*.java')
"$BT/d8.bat" --min-api 26 --lib "$JAR" --output $B/dex $(find $B/classes -name '*.class')
"$JDK/bin/jar" uf $B/app.apk -C $B/dex classes.dex
"$BT/zipalign" -f -p 4 $B/app.apk $B/aligned.apk

if [ ! -f "$POTPIS/bronxamp.keystore" ]; then
    mkdir -p "$POTPIS"
    head -c 24 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' > "$POTPIS/lozinka.txt"
    "$JDK/bin/keytool" -genkeypair -keystore "$(cygpath -w "$POTPIS/bronxamp.keystore")" -alias bronxamp -keyalg RSA -keysize 2048 \
        -validity 36500 -dname "CN=BronxSoft" -storepass:file "$(cygpath -w "$POTPIS/lozinka.txt")"
fi
IZLAZ=../dist/Bronxamp-telefon-$VERZIJA.apk
"$BT/apksigner.bat" sign --ks "$(cygpath -w "$POTPIS/bronxamp.keystore")" --ks-pass "file:$(cygpath -w "$POTPIS/lozinka.txt")" --out "$IZLAZ" $B/aligned.apk
rm -f "$IZLAZ.idsig"
"$BT/apksigner.bat" verify "$IZLAZ"
for audio in prekid odbrojavanje; do
    "$JDK/bin/jar" tf "$IZLAZ" | grep -Fx "res/raw/$audio.mp3"
done
ls -l "$IZLAZ"
