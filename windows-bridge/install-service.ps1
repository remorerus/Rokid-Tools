param(
 [Parameter(Mandatory=$true)][string]$Repo,
 [Parameter(Mandatory=$true)][int]$IssueNumber,
 [Parameter(Mandatory=$true)][string]$OwnerLogin,
 [Parameter(Mandatory=$true)][string]$AdbPath
)
$ErrorActionPreference='Stop'
$dir=Join-Path $env:ProgramData 'RokidBridge'
New-Item -ItemType Directory -Force $dir | Out-Null
$acl=Get-Acl $dir
$acl.SetAccessRuleProtection($true,$false)
foreach($rule in @($acl.Access)){[void]$acl.RemoveAccessRule($rule)}
foreach($account in @('SYSTEM','BUILTIN\Administrators')){
 $rule=New-Object System.Security.AccessControl.FileSystemAccessRule($account,'FullControl','ContainerInherit,ObjectInherit','None','Allow')
 $acl.AddAccessRule($rule)
}
Set-Acl $dir $acl
$secure=Read-Host 'Fine-grained PAT for private queue repo' -AsSecureString
$token=[Net.NetworkCredential]::new('', $secure).Password
$raw=[Text.Encoding]::UTF8.GetBytes($token)
$enc=[Security.Cryptography.ProtectedData]::Protect($raw,$null,[Security.Cryptography.DataProtectionScope]::LocalMachine)
[IO.File]::WriteAllBytes((Join-Path $dir 'token.dpapi'),$enc)
@{repo=$Repo;issueNumber=$IssueNumber;ownerLogin=$OwnerLogin;adbPath=$AdbPath} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $dir 'config.json')
Set-Content -Path (Join-Path $dir 'last-comment-id.txt') -Value '0' -Encoding ASCII
$exe=Join-Path $PSScriptRoot 'RokidBridge.exe'
if(!(Test-Path $exe)){throw 'RokidBridge.exe missing beside installer'}
Copy-Item $exe (Join-Path $dir 'RokidBridge.exe') -Force
if(Get-Service -Name 'RE-Vision PC Bridge' -ErrorAction SilentlyContinue){
 Stop-Service -Name 'RE-Vision PC Bridge' -Force -ErrorAction SilentlyContinue
 sc.exe delete 'RE-Vision PC Bridge' | Out-Null
 Start-Sleep 2
}
$bin='"'+(Join-Path $dir 'RokidBridge.exe')+'"'
sc.exe create 'RE-Vision PC Bridge' binPath= $bin start= auto DisplayName= 'RE-Vision PC Bridge' | Out-Null
sc.exe description 'RE-Vision PC Bridge' 'Read-only ADB diagnostics bridge for Rokid glasses.' | Out-Null
Start-Service 'RE-Vision PC Bridge'
Write-Host 'Installed. Stop/start any time in services.msc.'
