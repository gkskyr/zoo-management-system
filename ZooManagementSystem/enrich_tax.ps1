$csvPath = "eu_listings_2026-01-04 15_31_semicolon_separated.csv"
$outputPath = "eu_listings_enriched.csv"
$targetClasses = @("Mammalia", "Aves", "Reptilia", "Amphibia", "Elasmobranchii", "Actinopteri")

Write-Host "Reading CSV..."
$data = Import-Csv $csvPath -Delimiter ";"

# Add CommonName column if missing
if (!($data[0].PSObject.Properties.Match("CommonName").Count)) {
    $data | Add-Member -MemberType NoteProperty -Name "CommonName" -Value ""
}

$relevantData = $data | Where-Object { $targetClasses -Contains $_.Class }
$total = $relevantData.Count
$current = 0

Write-Host "Found $total relevant records. Starting enrichment..."

foreach ($item in $relevantData) {
    $current++
    $pct = [math]::Round(($current / $total) * 100)
    Write-Progress -Activity "Enriching Data" -Status "$current / $total ($pct%)" -PercentComplete $pct -CurrentOperation "$($item.ScientificName)"

    if ([string]::IsNullOrWhiteSpace($item.ScientificName)) { continue }
    if (![string]::IsNullOrWhiteSpace($item.CommonName)) { continue } # Skip if already has info (if re-running)

    try {
        # Step 1: Match
        # Use simple caching or just hit API (rate limit is generous for GBIF usually, but be nice)
        $matchUri = "http://api.gbif.org/v1/species/match?name=$($item.ScientificName)&kingdom=Animalia"
        $match = Invoke-RestMethod -Uri $matchUri -ErrorAction SilentlyContinue

        if ($match -and $match.usageKey) {
            # Step 2: Vernaculars
            $verUri = "http://api.gbif.org/v1/species/$($match.usageKey)/vernacularNames"
            $ver = Invoke-RestMethod -Uri $verUri -ErrorAction SilentlyContinue
            
            # Find English name (or first available)
            $common = $ver.results | Where-Object { $_.language -eq "eng" } | Select-Object -First 1 -ExpandProperty vernacularName
            
            if (!$common) {
                # Fallback to any vernacular? Maybe not.
                # Try Turkish?
                # $common = $ver.results | Where-Object { $_.language -eq "tur" } ...
            }

            if ($common) {
                $item.CommonName = $common
            }
        }
    }
    catch {
        Write-Warning "Error processing $($item.ScientificName)"
    }
    
    # Simple rate limiting
    Start-Sleep -Milliseconds 50
}

Write-Host "Saving to $outputPath..."
$data | Export-Csv $outputPath -Delimiter ";" -NoTypeInformation -Encoding UTF8
Write-Host "Done!"
