$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dest=Join-Path $root 'dist\Desktop'
$installer=Join-Path $dest 'MIRT-Desktop-1.1-Setup.exe'
$art=$root
$resources=foreach($item in @('MIRT-Desktop.exe','DESKTOP-BN.txt','WORK-BN.txt','COPYING')){"/resource:$dest\$item,$item"}
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll "/win32icon:$art\MIRT.ico" $resources "/out:$installer" "$PSScriptRoot\Setup.cs"
if ($LASTEXITCODE -ne 0){throw 'Setup compilation failed'}
$p=Start-Process -FilePath $installer -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode -ne 0){throw "Setup test failed $($p.ExitCode)"}
Write-Output 'Setup verified in disposable directory'
Get-FileHash -Algorithm SHA256 -LiteralPath $installer
