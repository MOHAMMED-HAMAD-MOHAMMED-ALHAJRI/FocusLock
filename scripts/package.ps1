param([string]$Dotnet="dotnet",[Parameter(Mandatory)][string]$WixTools)
$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot '..')
function Invoke-Checked([string]$Program,[string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program exited with $LASTEXITCODE" }
}
foreach ($project in 'Desktop','Service') {
    Invoke-Checked $Dotnet @('publish',"src/FocusLock.$project",'-c','Release','-r','win-x64','--self-contained','true','-p:PublishSingleFile=true','-o',"artifacts/payload/$project")
}
$components=@()
$refs=@()
function Add-Asset([string]$Directory,[System.IO.FileInfo]$File) {
    $id=$Directory+'_'+($File.Name -replace '[^a-zA-Z0-9_]','_')
    $source=[System.Security.SecurityElement]::Escape($File.FullName)
    $script:components+="<DirectoryRef Id=`"$Directory`"><Component Id=`"$id`" Guid=`"*`" Win64=`"yes`"><File Id=`"File_$id`" Source=`"$source`" KeyPath=`"yes`"/></Component></DirectoryRef>"
    $script:refs+="<ComponentRef Id=`"$id`"/>"
}
Get-ChildItem installer/licenses -File | ForEach-Object { Add-Asset NOTICES $_ }
Get-ChildItem artifacts/payload/Desktop/*.dll | ForEach-Object { Add-Asset DESKTOP $_ }
foreach ($browser in 'chrome','edge') { Get-ChildItem "browser-extension/$browser" -File | ForEach-Object { Add-Asset $browser.ToUpperInvariant() $_ } }
foreach ($name in 'LICENSE','README.md','SECURITY.md','THIRD-PARTY.md') { Add-Asset INSTALL (Get-Item $name) }
$assets='<Wix xmlns="http://schemas.microsoft.com/wix/2006/wi"><Fragment>'+($components -join '')+'<ComponentGroup Id="Assets">'+($refs -join '')+'</ComponentGroup></Fragment></Wix>'
Set-Content artifacts/Assets.wxs $assets -Encoding utf8
Invoke-Checked (Join-Path $WixTools candle.exe) @('-nologo','-arch','x64','-ext','WixUtilExtension','-out','artifacts/','installer/Product.wxs','artifacts/Assets.wxs')
Invoke-Checked (Join-Path $WixTools light.exe) @('-nologo','-ext','WixUtilExtension','-ext','WixUIExtension','-cultures:en-us','-out','artifacts/FocusLock-x64.msi','artifacts/Product.wixobj','artifacts/Assets.wixobj')


