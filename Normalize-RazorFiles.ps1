[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $false)]
    [string]$RootPath = "."
)

$canonicalNames = @{
    "_viewstart.cshtml"   = "_ViewStart.cshtml"
    "_viewimports.cshtml" = "_ViewImports.cshtml"
    "_layout.cshtml"      = "_Layout.cshtml"
}

$resolvedRoot = (Resolve-Path -Path $RootPath).Path
Write-Host "Сканирование каталога: $resolvedRoot" -ForegroundColor Cyan

$files = Get-ChildItem -Path $resolvedRoot -Filter "*.cshtml" -Recurse -File |
    Where-Object {
        $_.FullName -notmatch '\\(bin|obj|\.git|\.vs)\\'
    }

$renamedCount = 0

foreach ($file in $files) {
    $lowerName = $file.Name.ToLowerInvariant()
    if (-not $canonicalNames.ContainsKey($lowerName)) {
        continue
    }

    $targetName = $canonicalNames[$lowerName]

    # Сравнение с учетом регистра (-cne = case-sensitive not equal)
    if ($file.Name -cne $targetName) {
        $relPath = [System.IO.Path]::GetRelativePath($resolvedRoot, $file.FullName)
        if ($PSCmdlet.ShouldProcess($relPath, "Переименовать в $targetName")) {
            $tempPath = "$($file.FullName).__tmp"
            $finalPath = Join-Path -Path $file.DirectoryName -ChildPath $targetName

            Move-Item -LiteralPath $file.FullName -Destination $tempPath -Force
            Move-Item -LiteralPath $tempPath -Destination $finalPath -Force

            Write-Host "[OK] $relPath -> $targetName" -ForegroundColor Green
            $renamedCount++
        }
    }
}

Write-Host "Готово. Переименовано файлов: $renamedCount" -ForegroundColor Cyan


# Пробный прогон без изменения файлов (-WhatIf):
# .\Normalize-RazorFiles.ps1 -RootPath "C:\Projects\MyOldPortal" -WhatIf

# Боевое переименование:
# .\Normalize-RazorFiles.ps1 -RootPath "C:\Projects\MyOldPortal"
