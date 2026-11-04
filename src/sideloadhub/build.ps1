# build.ps1 -- build 侧载管家 (com.dsh.sideloadhub) with the bundled SDK/JDK
# usage:  pwsh -File build.ps1
$ErrorActionPreference = "Continue"   # native tools print warnings on stderr; we check exit codes instead

$here   = Split-Path -Parent $MyInvocation.MyCommand.Path
$ws     = Split-Path -Parent $here
$jdk    = Join-Path $ws "toolchain\jdk\bin"
$bt     = Join-Path $ws "toolchain\sdk\build-tools\33.0.0\android-13"
$androidJar = Join-Path $ws "toolchain\sdk\platforms\_tmp\android-13\android.jar"

$env:JAVA_HOME = Split-Path -Parent $jdk
$env:Path = "$jdk;$bt;" + $env:Path

$out    = Join-Path $here "build"
$classes= Join-Path $out "classes"
$dex    = Join-Path $out "dex"
$apkUn  = Join-Path $out "unsigned.apk"
$apkAli  = Join-Path $out "aligned.apk"
$apkOut  = Join-Path $here "侧载管家.apk"
$ks     = Join-Path $here "q2pro.keystore"

Write-Host "== JDK   : $jdk"
Write-Host "== SDK   : $bt"
Write-Host "== android.jar : $androidJar"

if (Test-Path $out) { Remove-Item -Recurse -Force $out }
New-Item -ItemType Directory -Force $classes, $dex | Out-Null

# ---- 1. javac -------------------------------------------------------
Write-Host "`n[1/6] javac ..."
$sources = Get-ChildItem -Recurse -Filter *.java (Join-Path $here "src") | ForEach-Object { $_.FullName }
& (Join-Path $jdk "javac.exe") -encoding UTF-8 -source 8 -target 8 -nowarn `
    -bootclasspath $androidJar -d $classes $sources
if ($LASTEXITCODE -ne 0) { throw "javac failed" }

# ---- 2. d8 ----------------------------------------------------------
Write-Host "[2/6] d8 ..."
$classFiles = Get-ChildItem -Recurse -Filter *.class $classes | ForEach-Object { $_.FullName }
# d8.bat passes -Djava.ext.dirs, which JDK 17 rejects -> call d8.jar directly
& (Join-Path $jdk "java.exe") -cp (Join-Path $bt "lib\d8.jar") com.android.tools.r8.D8 `
    --min-api 21 --lib $androidJar --output $dex $classFiles
if ($LASTEXITCODE -ne 0) { throw "d8 failed" }

# ---- 3. aapt package ------------------------------------------------
Write-Host "[3/6] aapt package ..."
& (Join-Path $bt "aapt.exe") package -f -M (Join-Path $here "AndroidManifest.xml") `
    -I $androidJar -F $apkUn
if ($LASTEXITCODE -ne 0) { throw "aapt package failed" }

# ---- 4. add classes.dex --------------------------------------------
Write-Host "[4/6] add dex ..."
Push-Location $dex
& (Join-Path $bt "aapt.exe") add $apkUn "classes.dex"
$rc = $LASTEXITCODE
Pop-Location
if ($rc -ne 0) { throw "aapt add failed" }

# ---- 5. zipalign ----------------------------------------------------
Write-Host "[5/6] zipalign ..."
& (Join-Path $bt "zipalign.exe") -f 4 $apkUn $apkAli
if ($LASTEXITCODE -ne 0) { throw "zipalign failed" }

# ---- 6. sign --------------------------------------------------------
Write-Host "[6/6] apksigner ..."
if (-not (Test-Path $ks)) {
    & (Join-Path $jdk "keytool.exe") -genkeypair -keystore $ks -alias q2pro `
        -keyalg RSA -keysize 2048 -validity 10000 `
        -storepass 123456 -keypass 123456 -dname "CN=QiYu2Pro, O=Local, C=CN"
    if ($LASTEXITCODE -ne 0) { throw "keytool failed" }
}
& (Join-Path $bt "apksigner.bat") sign --ks $ks --ks-pass pass:123456 `
    --key-pass pass:123456 --ks-key-alias q2pro --min-sdk-version 21 `
    --v1-signing-enabled true --v2-signing-enabled true `
    --out $apkOut $apkAli
if ($LASTEXITCODE -ne 0) { throw "apksigner failed" }

& (Join-Path $bt "apksigner.bat") verify --min-sdk-version 21 --print-certs $apkOut | Select-Object -First 4

$f = Get-Item $apkOut
Write-Host "`nOK -> $($f.FullName)  ($([math]::Round($f.Length/1KB,1)) KB)"
