param([int]$Port=7165)
# Только локальный тест Kestrel с временным сертификатом.
foreach ($version in 'Tls11','Tls12','Tls13') {
    $tcp=[Net.Sockets.TcpClient]::new('127.0.0.1',$Port)
    $stream=[Net.Security.SslStream]::new($tcp.GetStream(),$false, { $true })
    try {
        $stream.AuthenticateAsClient('localhost',$null,[Security.Authentication.SslProtocols]$version,$false)
        "$version -> $($stream.SslProtocol)"
        if ($version -eq 'Tls11') { $failed=$true }
    } catch {
        "$version -> connection failed"
        if ($version -eq 'Tls12') { $failed=$true }
    } finally { $stream.Dispose(); $tcp.Dispose() }
}
if ($failed) { throw 'TLS policy failed' }
