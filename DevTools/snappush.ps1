$ErrorActionPreference='Continue'
$env:GIT_TERMINAL_PROMPT='0'; $env:GCM_INTERACTIVE='never'
$P='D:\Unity\Pawtchwork'; $S='D:\Unity\_nyatto_snap.git'; $T='D:\Unity\_pawtools'; $X='D:\Unity\_nyatto_stage'
Set-Location $P
if(-not (Test-Path $S)){ git init -q --bare $S }
$c=@('-c','core.bare=false','-c','core.autocrlf=false','-c','core.longpaths=true','-c','user.name=Ahmed Wagdy','-c','user.email=ahmedoneplusone@users.noreply.github.com')
$g=@("--git-dir=$S","--work-tree=$P")+$c
$g2=@("--git-dir=$S","--work-tree=$X")+$c
git @g fetch -q "$P\.git" main
git @g update-ref refs/heads/unity-source FETCH_HEAD
git @g symbolic-ref HEAD refs/heads/unity-source
git @g read-tree HEAD
"== add project"
git @g add -A -- Assets Packages ProjectSettings Tools Licenses CREDITS.txt .gitignore 2>&1 | Where-Object { $_ -notmatch 'LF will|CRLF will' } | Select-Object -Last 5
"== stage tools"
New-Item -ItemType Directory -Force "$X\DevTools\blender" | Out-Null
Get-ChildItem $T -File | Where-Object { $_.Extension -in '.ps1','.cs','.txt','.json' } | Copy-Item -Destination "$X\DevTools"
$w="$T\blender\work"
Get-ChildItem $w -Recurse -File | Where-Object { $_.Extension -in '.blend','.py','.cs','.ps1','.json','.txt','.shader','.hlsl' } | ForEach-Object { $d="$X\DevTools\blender"+$_.FullName.Substring($w.Length); New-Item -ItemType Directory -Force (Split-Path $d) | Out-Null; Copy-Item $_.FullName $d }
Set-Location $X
git @g2 add -A -f -- DevTools
Set-Location $P
$msg="$X\msg.txt"
@"
Nyatto Unity source as of 5 Dec 2026, with the dev tools

Full project (Assets, Packages, ProjectSettings, Tools, Licenses) moved
from the PC, plus DevTools: editor scripts and Blender sources.

Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
"@ | Set-Content -Encoding ascii $msg
git @g commit -q -F $msg
git @g log --oneline -4
"files: $((git @g ls-tree -r --name-only HEAD | Measure-Object).Count)"
"tree: $(git @g rev-parse 'HEAD^{tree}')  commit: $(git @g rev-parse HEAD)"
"== check project files against the commit"
git @g diff --stat HEAD -- Assets Packages ProjectSettings Tools Licenses CREDITS.txt | Select-Object -Last 3
"== push"
cmd /c "git --git-dir=$S push https://github.com/ahmedoneplusone/Pawtchwork.git unity-source:refs/heads/unity-source 2>&1"
"push exit $LASTEXITCODE"
'END'
