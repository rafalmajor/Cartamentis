# Run-Cartamentis.ps1
# Skrypt do uruchamiania aplikacji Cartamentis WPF po zakończeniu blokującego procesu.

# Sprawdź, czy proces Cartamentis.Wpf jest uruchomiony
$processes = Get-Process -Name "Cartamentis.Wpf" -ErrorAction SilentlyContinue

if ($processes) {
    foreach ($process in $processes) {
        Write-Host "Proces Cartamentis.Wpf (PID: $($process.Id)) jest już uruchomiony i blokuje plik wykonywalny."
        Write-Host "Próbuję zakończyć proces..."
        
        try {
            Stop-Process -Id $process.Id -Force -ErrorAction Stop
            Write-Host "Proces (PID: $($process.Id)) zakończony pomyślnie."
        }
        catch {
            Write-Host "Nie można zakończyć procesu (PID: $($process.Id)). Spróbuj ręcznie zakończyć proces w Menedżerze Zadań."
        }
        }
    }
}
    
    Write-Host "Naciśnij dowolny klawisz, aby kontynuować po zakończeniu procesów..."
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
# Uruchom aplikację
Write-Host "Uruchamianie aplikacji Cartamentis..."
Start-Process -FilePath "C:\GIT\Cartamentis\src\Cartamentis.Wpf\bin\Debug\net10.0-windows\Cartamentis.Wpf.exe"

Write-Host "Aplikacja została uruchomiona."