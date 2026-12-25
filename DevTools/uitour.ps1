param([string]$prefix = 't')
# capture the main screens one after another (play mode must be running): title, map, settings, daily, a level with
# Helping Paws, pause, win
$uc = 'D:\Unity\_pawtools\uc.ps1'
$shot = 'D:\Unity\_pawtools\shot.ps1'
function ui([string]$a) { Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $a; & $uc script eval --file D:\Unity\_pawtools\ui2.cs 2>&1 | Out-Null }
function ev([string]$code) { Set-Content -Path D:\Unity\_pawtools\tour_ev.cs -Value $code; & $uc script eval --file D:\Unity\_pawtools\tour_ev.cs 2>&1 | Out-Null }
ui 'closeall'; ui 'title'; Start-Sleep -Milliseconds 2500; & $shot ($prefix + '_title') | Out-Null
ev 'Pawtchwork.GameController.I.GoToLevelSelect(); return "map";'; Start-Sleep -Milliseconds 2600; & $shot ($prefix + '_map') | Out-Null
ui 'title'; Start-Sleep -Milliseconds 1500; ui 'settings'; Start-Sleep -Milliseconds 1500; & $shot ($prefix + '_settings') | Out-Null
ui 'closeall'; Start-Sleep -Milliseconds 400; ui 'daily'; Start-Sleep -Milliseconds 1500; & $shot ($prefix + '_daily') | Out-Null
ui 'closeall'; Start-Sleep -Milliseconds 400; ui 'level:11'; Start-Sleep -Milliseconds 3800; & $shot ($prefix + '_level') | Out-Null
ev 'Pawtchwork.GameController.I.Pause(); return "paused";'; Start-Sleep -Milliseconds 1500; & $shot ($prefix + '_pause') | Out-Null
ev 'Pawtchwork.GameController.I.Resume(); var gc = Pawtchwork.GameController.I; Pawtchwork.GameUI.I.ShowWin(gc.Level, true, gc.Cats.Count, 2); return "win";'; Start-Sleep -Milliseconds 3200; & $shot ($prefix + '_win') | Out-Null
"done"
