$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dest=Join-Path $root 'dist\Desktop'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
$exe=Join-Path $dest 'MIRT-Desktop.exe'
$art=$root
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /main:Desk /define:MIRT_DESKTOP /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Net.Http.dll /r:System.Web.Extensions.dll "/win32icon:$art\MIRT.ico" "/resource:$art\MIRT.png,MirtMark" "/resource:$PSScriptRoot\project.html,Project" "/out:$exe" "$PSScriptRoot\Work.cs" "$PSScriptRoot\DeskEngine.cs" "$PSScriptRoot\Desktop.cs"
if ($LASTEXITCODE -ne 0){throw 'Desktop compilation failed'}
foreach($mode in @('--self-test','--ui-test')){
  $p=Start-Process -FilePath $exe -ArgumentList $mode -WindowStyle Hidden -Wait -PassThru
  if ($p.ExitCode -ne 0){throw "Desktop test failed $mode $($p.ExitCode)"}
  Write-Output "$mode passed"
}
Copy-Item -LiteralPath "$root\COPYING","$PSScriptRoot\WORK-BN.txt" -Destination $dest -Force
if(Test-Path "$PSScriptRoot\DESKTOP-BN.txt"){Copy-Item -LiteralPath "$PSScriptRoot\DESKTOP-BN.txt" -Destination $dest -Force}
Get-FileHash -Algorithm SHA256 -LiteralPath $exe
