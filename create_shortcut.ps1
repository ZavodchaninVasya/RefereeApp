$s=(New-Object -ComObject WScript.Shell).CreateShortcut('C:\\AI\\Hermes Workspace\\RefereeApp\\refereeapp v1\\RefereeApp.lnk')
$s.TargetPath='C:\\AI\\Hermes Workspace\\RefereeApp\\refereeapp v1\\RefereeApp.exe'
$s.WorkingDirectory='C:\\AI\\Hermes Workspace\\RefereeApp\\refereeapp v1'
$s.Save()
