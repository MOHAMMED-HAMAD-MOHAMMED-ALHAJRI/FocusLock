$ErrorActionPreference='Stop'
$rsa=[Security.Cryptography.RSA]::Create(2048)
$request=[Security.Cryptography.X509Certificates.CertificateRequest]::new('CN=www.youtube.com',$rsa,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
$cert=$request.CreateSelfSigned([DateTimeOffset]::Now.AddMinutes(-1),[DateTimeOffset]::Now.AddDays(1))
$file=Join-Path ([IO.Path]::GetTempPath()) ("focuslock-probe-"+[guid]::NewGuid()+'.pfx')
try {
    [IO.File]::WriteAllBytes($file,$cert.Export([Security.Cryptography.X509Certificates.X509ContentType]::Pfx,'fixture'))
    & node (Join-Path $PSScriptRoot browser-probe.cjs) $file
    if($LASTEXITCODE -ne 0){throw 'One or more browser probes failed.'}
} finally {Remove-Item -LiteralPath $file -ErrorAction SilentlyContinue; $cert.Dispose();$rsa.Dispose()}
