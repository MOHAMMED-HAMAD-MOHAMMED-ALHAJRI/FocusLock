param([string]$Dotnet="dotnet")
$ErrorActionPreference='Stop'
$file=Join-Path ([IO.Path]::GetTempPath()) ("FocusLock-study-"+[guid]::NewGuid()+'.pdf')
$word=New-Object -ComObject Word.Application
try {
    $word.Visible=$false
    $word.DisplayAlerts=0
    $doc=$word.Documents.Add()
    try {
        $doc.Content.Text='FocusLock lecture fixture'
        if($doc.Content.Text -notmatch 'lecture fixture'){throw 'Word content verification failed'}
        $doc.ExportAsFixedFormat($file,17)
        Write-Output 'PASS Word document creation, reading and PDF export'
    } finally {$doc.Close(0)}
    & $Dotnet run --project (Join-Path $PSScriptRoot PdfProbe) -c Release -- $file
    if($LASTEXITCODE -ne 0){throw "PDF render failed"}
} finally {
    $word.Quit()
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($word)
    if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}
}


