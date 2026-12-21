# The .NET Framework C# compiler varies the PE time and module ID on each build.
# Normalize only these fields on our own unsigned managed outputs. No native or
# third-party files pass through this function.
function Set-StableAssemblyId {
    param([Parameter(Mandatory = $true)][string]$Path)
    $bytes = [IO.File]::ReadAllBytes($Path)
    $pe = [BitConverter]::ToInt32($bytes, 0x3c)
    if ([BitConverter]::ToInt32($bytes, $pe) -ne 17744) { throw 'Invalid PE file' }
    [Array]::Clear($bytes, $pe + 8, 4)
    $ascii = [Text.Encoding]::ASCII
    $data = $ascii.GetString($bytes)
    $marker = $data.IndexOf('#GUID', [StringComparison]::Ordinal)
    if ($marker -lt 8 -or [BitConverter]::ToInt32($bytes, $marker - 4) -ne 16) {
        throw 'Unsupported GUID metadata stream'
    }
    $metadata = $data.LastIndexOf('BSJB', $marker, [StringComparison]::Ordinal)
    if ($metadata -lt 0) { throw 'Missing managed metadata' }
    $offset = $metadata + [BitConverter]::ToInt32($bytes, $marker - 8)
    $previous = [Guid]::new([byte[]]$bytes[$offset..($offset+15)])
    $id = $previous.ToString('D').ToUpperInvariant()
    $strings = [Collections.Generic.List[int]]::new()
    $pos = $data.IndexOf($id, [StringComparison]::Ordinal)
    while ($pos -ge 0) {
        $strings.Add($pos)
        [Array]::Clear($bytes, $pos, $id.Length)
        $pos = $data.IndexOf($id, $pos + $id.Length, [StringComparison]::Ordinal)
    }
    [Array]::Clear($bytes, $offset, 16)
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $uuid = [byte[]]($sha.ComputeHash($bytes)[0..15]) }
    finally { $sha.Dispose() }
    $uuid[7] = ($uuid[7] -band 15) -bor 128
    $uuid[8] = ($uuid[8] -band 63) -bor 128
    $uuid.CopyTo($bytes, $offset)
    $replacement = $ascii.GetBytes([Guid]::new($uuid).ToString('D').ToUpperInvariant())
    foreach ($pos in $strings) { $replacement.CopyTo($bytes, $pos) }
    [IO.File]::WriteAllBytes($Path, $bytes)
}
