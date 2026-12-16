param([switch]$Connect,[switch]$Disconnect)
$ErrorActionPreference='Stop'
$WarningPreference='SilentlyContinue'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$module=Join-Path $env:LOCALAPPDATA 'LahoreClock\Modules\Microsoft.Graph.Authentication\2.42.0\Microsoft.Graph.Authentication.psd1'
Import-Module $module
if ($Disconnect) { Disconnect-MgGraph | Out-Null; return }
if ($Connect) { Connect-MgGraph -Scopes 'Mail.ReadBasic' -ContextScope CurrentUser -NoWelcome | Out-Null }
if (!(Get-MgContext)) { throw 'Connect Outlook first' }
$uri='https://graph.microsoft.com/v1.0/me/mailFolders/inbox/messages?$select=subject,from,importance,flag,receivedDateTime,isRead,webLink&$orderby=receivedDateTime%20desc&$top=75'
$messages=(Invoke-MgGraphRequest -Method GET -Uri $uri).value
$rows=@($messages | Where-Object { $_.flag.flagStatus -eq 'flagged' -or ($_.importance -eq 'high' -and !$_.isRead) } | Select-Object -First 3 | ForEach-Object {
    [PSCustomObject]@{sender=$_.from.emailAddress.name;subject=$_.subject;link=$_.webLink}
})
ConvertTo-Json -InputObject $rows -Compress
