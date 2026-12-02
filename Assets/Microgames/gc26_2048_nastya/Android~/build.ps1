# Builds Colours.apk without Unity and without Gradle: aapt2 -> javac -> d8 -> zipalign -> apksigner.
# Uses the Android SDK and the JDK that come with the Unity Editor's Android module (or $env:ANDROID_SDK / $env:JDK).
# Sounds and icons are taken from ../Audio and ../Art, the font from TextMesh Pro, so the game and the APK share one copy.
# Usage:  powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot

$unityAndroid = Get-ChildItem 'C:\Program Files\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer' -ErrorAction SilentlyContinue |
    Sort-Object FullName -Descending | Select-Object -First 1
$sdk = if ($env:ANDROID_SDK) { $env:ANDROID_SDK } else { Join-Path $unityAndroid.FullName 'SDK' }
$jdk = if ($env:JDK) { $env:JDK } else { Join-Path $unityAndroid.FullName 'OpenJDK' }
$bt = Get-ChildItem (Join-Path $sdk 'build-tools') | Sort-Object Name -Descending | Select-Object -First 1
$platform = Join-Path $sdk 'platforms\android-36\android.jar'
if (-not (Test-Path $platform)) { $platform = (Get-ChildItem (Join-Path $sdk 'platforms\*\android.jar') | Sort-Object FullName -Descending | Select-Object -First 1).FullName }
$env:JAVA_HOME = $jdk
$env:PATH = "$jdk\bin;$env:PATH"
$aapt2 = Join-Path $bt.FullName 'aapt2.exe'
$d8 = Join-Path $bt.FullName 'd8.bat'
$zipalign = Join-Path $bt.FullName 'zipalign.exe'
$apksigner = Join-Path $bt.FullName 'apksigner.bat'

function Invoke-Tool { param([string]$exe) & $exe @args; if ($LASTEXITCODE -ne 0) { throw "$([IO.Path]::GetFileName($exe)) failed ($LASTEXITCODE)" } }

$build = Join-Path $here 'build'
if (Test-Path $build) { Remove-Item -Recurse -Force $build }
New-Item -ItemType Directory -Force "$build\classes", "$build\dex", "$build\assets\sfx", "$build\assets\icons", "$build\assets\fonts" | Out-Null

Write-Host '1/6 assets'
Copy-Item (Join-Path $here '..\Audio\*.wav') "$build\assets\sfx"
foreach ($n in 'Undo', 'NewGame', 'Pause', 'Exit', 'Settings', 'SoundOn', 'SoundOff') {
    Copy-Item (Join-Path $here "..\Art\gc26_2048_nastya_${n}Icon.png") "$build\assets\icons"
}
# The Zodiac level: the sign icons (Docs~/generate_icons.py).
Copy-Item (Join-Path $here '..\Art\gc26_2048_nastya_Sign*.png') "$build\assets\icons"
# The font the Unity build uses (TextMesh Pro's LiberationSans, SIL OFL), so no phone font is needed.
Copy-Item (Join-Path $here '..\..\..\TextMesh Pro\Fonts\LiberationSans.ttf') "$build\assets\fonts"

Write-Host '2/6 resources'
Invoke-Tool $aapt2 compile --dir (Join-Path $here 'res') -o "$build\res.zip"
Invoke-Tool $aapt2 link -o "$build\unsigned.apk" -I $platform --manifest (Join-Path $here 'AndroidManifest.xml') `
    "$build\res.zip" --auto-add-overlay

Write-Host '3/6 javac'
$sources = Get-ChildItem (Join-Path $here 'src') -Recurse -Filter *.java | ForEach-Object FullName
Invoke-Tool "$jdk\bin\javac.exe" --release 11 -encoding UTF-8 -classpath $platform -d "$build\classes" @sources

Write-Host '4/6 d8'
$classes = Get-ChildItem "$build\classes" -Recurse -Filter *.class | ForEach-Object FullName
Invoke-Tool $d8 --release --min-api 24 --lib $platform --output "$build\dex" @classes

Write-Host '5/6 package'
# Assets go in with aapt add, not aapt2 -A: on Windows aapt2 writes "assets/icons\x.png" with a backslash, which
# Android cannot open. -0 keeps sounds and icons stored (uncompressed), so SoundPool can open them with openFd.
$aapt = Join-Path $bt.FullName 'aapt.exe'
Copy-Item "$build\dex\classes.dex" $build
Push-Location $build
try {
    $assets = Get-ChildItem assets -Recurse -File | ForEach-Object { 'assets/' + $_.FullName.Substring("$build\assets\".Length).Replace('\', '/') }
    Invoke-Tool $aapt add -0 wav -0 png unsigned.apk classes.dex @assets | Out-Null
}
finally { Pop-Location }
Invoke-Tool $zipalign -f -p 4 "$build\unsigned.apk" "$build\aligned.apk"

Write-Host '6/6 sign'
$keystore = Join-Path $here 'colours-debug.keystore'
if (-not (Test-Path $keystore)) {
    Invoke-Tool "$jdk\bin\keytool.exe" -genkeypair -keystore $keystore -storepass android -keypass android `
        -alias colours -keyalg RSA -keysize 2048 -validity 10000 -dname 'CN=Colours Debug' -noprompt
}
$apk = Join-Path $build 'Colours.apk'
Invoke-Tool $apksigner sign --ks $keystore --ks-pass pass:android --key-pass pass:android --ks-key-alias colours `
    --out $apk "$build\aligned.apk"
Invoke-Tool $apksigner verify $apk
Write-Host ("Done: {0} ({1:N0} KB)" -f $apk, ((Get-Item $apk).Length / 1KB))
