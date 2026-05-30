$root = 'c:\Users\jonadh.ef\OneDrive - NeST Group\Documents\codes\Internship'
$output = Join-Path $root 'codebase-export.txt'

$includeExt = @(
  '.cs', '.json', '.ts', '.html', '.css', '.scss', '.js', '.md', '.http', '.txt', '.xml', '.yml', '.yaml', '.props', '.targets', '.csproj', '.config'
)
$includeNames = @('.editorconfig', '.gitignore', '.prettierrc')
$excludePatterns = @(
  '\\backend\\bin\\',
  '\\backend\\obj\\',
  '\\backend\\wwwroot\\uploads\\',
  '\\frontend-internship\\node_modules\\',
  '\\frontend-internship\\dist\\'
)

$files = Get-ChildItem -Path $root -Recurse -File | Where-Object {
  $fullName = $_.FullName
  $excluded = $false
  foreach ($pattern in $excludePatterns) {
    if ($fullName -match $pattern) {
      $excluded = $true
      break
    }
  }

  -not $excluded -and (
    $includeExt -contains $_.Extension.ToLowerInvariant() -or
    $includeNames -contains $_.Name.ToLowerInvariant()
  )
} | Sort-Object FullName

$utf8NoBom = New-Object System.Text.UTF8Encoding $false
[System.IO.File]::WriteAllText($output, '', $utf8NoBom)

foreach ($file in $files) {
  $relativePath = $file.FullName.Substring($root.Length + 1).Replace([IO.Path]::DirectorySeparatorChar, '/')
  try {
    $content = Get-Content -LiteralPath $file.FullName -Raw -ErrorAction Stop
  } catch {
    $content = "[Could not read file: $($_.Exception.Message)]"
  }

  $section = "===== $relativePath =====`r`n$content`r`n`r`n"
  [System.IO.File]::AppendAllText($output, $section, $utf8NoBom)
}

Write-Host ("Wrote {0} files to {1}" -f $files.Count, $output)
