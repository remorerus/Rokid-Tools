$ErrorActionPreference='Stop'
if(Get-Service -Name 'RE-Vision PC Bridge' -ErrorAction SilentlyContinue){
 Stop-Service 'RE-Vision PC Bridge' -Force -ErrorAction SilentlyContinue
 sc.exe delete 'RE-Vision PC Bridge' | Out-Null
}
Write-Host 'Service removed. Credentials remain in ProgramData\RokidBridge; delete that folder to erase them.'
