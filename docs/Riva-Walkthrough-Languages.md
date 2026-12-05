
# Riva walkthrough languages

The app reads the original German help and maps from the user's game installation.
No original text, illustrations, language model, or translated cache is distributed in
the build. An English cache is optional and tied to the SHA-256 of that local archive.
When present, the English app interface selects the translation automatically; the
user can show the German original again. Map images and their printed labels are untouched.

To make a cache for a local copy, install Python dependencies in a dedicated environment
(CTranslate2 4.6.1 and SentencePiece) and obtain the German-to-English model from the
[Argos model index](https://data.argosopentech.com/argospm/v1/).
From the repository root in PowerShell, with the environment's Python active:

    $archive = 'X:\your-installed-copy\DATA\RIVAHINT.ALF'
    $model = 'X:\your-models\translate-de_en-1_3.argosmodel'
    $temp = New-TemporaryFile
    try {
      $dest = (dotnet run --project tests/AdapterChecks -- riva-translation-export $archive $temp.FullName | Select-Object -Last 1).Trim()
      if ($LASTEXITCODE -ne 0) { throw 'Export failed' }
      python tools/translate-riva-guide.py $temp.FullName $model $dest
      if ($LASTEXITCODE -ne 0) { throw 'Translation failed' }
    } finally { Remove-Item -LiteralPath $temp.FullName }

No text leaves the machine. The output is stored in the user's local app data, not in
the game directory. Translated paragraphs and section titles remain anchored to the
original numbering. An incomplete chapter falls back as a whole with a visible message.

