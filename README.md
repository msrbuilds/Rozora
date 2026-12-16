# Rozora

Rozora is a Windows 11 desktop dashboard for one or more monitors. Preferences are stored in `%LOCALAPPDATA%\LahoreClock` per Windows user. Wallpaper Engine playback rules should target rozora.exe.

## Get started

1. Download **Rozora-win-x64.zip** from [GitHub Releases](https://github.com/msrbuilds/Rozora/releases/latest). Extract all five files into a writable folder on a Windows 11 PC. Run `rozora.exe` from that folder.
2. Choose your city and prayer calculation settings, pick a display, then choose which widgets to show. Select **Open dashboard** to save. You can use the preset city without searching.
3. Reopen **Setup and widgets** from the gear or tray menu to change your choices. The wizard applies to Dashboard mode. The smaller clock layouts have fixed content. Existing installations keep their preferences.

Screen time, Outlook and local AI usage readers are off by default for new installations. Select those widgets to enable them. Outlook requires its own Microsoft sign-in and module. The optional Claude status line also requires separate configuration.

## Updates

Use **Check for updates** in the gear or tray menu. The optional daily check contacts GitHub and notifies you when a newer stable version is available. Installation requires confirmation and restarts Rozora. It verifies the package against the SHA-256 digest in GitHub's release metadata. Settings stay outside the install folder. The package is currently unsigned.

## Controls

 Keep rozora.exe.config beside it. Rozora runs once per Windows session. Use the gear or right-click the tray icon and toggle **Start with Windows** to launch Rozora automatically when you sign in. This setting applies only to your Windows account. If you move the app, enable startup again from its new location.

Drag a smaller layout to move it. Press Esc to hide the dashboard. Right-click the widget or its notification area icon for Panorama, Portrait, Compact, light theme, 24-hour time, always on top, reset position, weather refresh, hide or exit. Click the tray icon to restore a hidden window.

## City and Azan settings

Click the city above the dashboard clock or select **Location and Azan settings** from the gear or tray menu. Enter a city, choose **Search**, check the region and local time, then choose **Apply location**. The city sets the clock, calendar, day progress, weather, forecast and prayer schedule. Windows supplies daylight saving rules for the selected time zone. Lahore remains the default.

[Open-Meteo geocoding](https://open-meteo.com/en/docs/geocoding-api) receives your search text. The selected city coordinates and time zone go to Open-Meteo and AlAdhan. The app saves your city in settings.json and keeps separate local forecast and prayer caches for each location.

Current conditions in °C come from [Open-Meteo](https://open-meteo.com/). Refreshes every 15 minutes, retrying after 3 minutes on failure. Last data indicates a cached or delayed reading. Hover for details. Settings and the last reading are stored in %LOCALAPPDATA%\LahoreClock.

From source, use the Windows .NET Framework compiler and a current Windows 11 SDK. Exit Rozora before running `build.cmd`. The previews use illustrative sample data. Run `rozora.exe --preview previews` to regenerate them.

## Monitor detection at sign-in

Rozora waits in the system tray until the saved display is available, checking once a second with no timeout. On first launch a single screen is preselected, with the Windows taskbar left accessible. With multiple screens, Rozora prefers DISPLAY2, then a secondary display. If that display disconnects, the dashboard returns to the tray and reopens when it reconnects. A dashboard you hide manually stays hidden. While waiting, click the tray icon to see the status, choose **Move to screen** to select another display, or exit.

## Dashboard

On multi-monitor systems the Dashboard fills the selected display. The Move to screen menu recenters any layout. Use the gear or right-click to set dashboard opacity (0–100%), card opacity (0–100%) and foreground opacity (10–100%) independently. The foreground includes text, icons, buttons, artwork and meters. Right-click a card to change its color, or open Card background colors from the gear. Shared color sets the default for cards without individual colors. Choose Use shared color on a card to remove its override. Smaller layouts use the clock card color and card opacity. Changes save immediately. If fully transparent areas pass clicks through, use the tray menu. The dashboard shows seven days including today, with highs on the left and lows on the right. Hover over a forecast icon for conditions.

[AlAdhan](https://aladhan.com/prayer-times-api) supplies prayer start times. The default calculation method is University of Islamic Sciences, Karachi with Hanafi Asr. You can change the method and Asr calculation independently of the city. The next prayer today is highlighted. The schedule refreshes at midnight in the selected city. Mosque Azan and congregation times can differ. No audio plays.

## Desktop panels

The full screen layout uses 25%, 50%, 25% of a 16:9 display. Use the gear or right-click to switch layouts. Click the tray icon to restore it.

- Spotify uses Windows media sessions. Start playback once in the Spotify desktop app to make its session available. The buttons target Spotify only. Artwork and track details stay in memory.
- Screen time measures active foreground use while the widget runs. It skips idle periods after a minute. AI time counts the foreground Claude, Grok Bot and Codex desktop processes. Terminal and browser activity cannot be attributed to individual AI services. The totals in today.json reset at midnight in the selected city. The focus timer tracks finished 25-minute sessions and offers five-minute breaks.
- Codex reports the last available plan limits and credit balance from recent local session reports. Every 30 seconds the widget checks the ends of up to six recent Codex log files. No conversations are saved or sent by this widget. Expired windows disappear.
- Claude Desktop supplies the latest recorded plan percentage from its plan-usage-history.json. The dashboard omits desktop history over 24 hours old. A more recent seven-day Claude Code report takes priority. To use the optional status line, configure Claude Code to run `node "C:/path/to/Rozora/claude-usage.cjs"` as its status line command, using your actual install path. Open a new Claude Code terminal session and send a normal request. If Claude supplies rate limits, the helper stores only window labels, usage percentages and resets in claude.json. The desktop history does not provide a reset time. To remove the integration, remove the statusLine entry that points to this script from ~/.claude/settings.json before moving or deleting this folder.
- Grok Bot supplies the percentage and reset time from its weekly usage cache. Expired readings are hidden. The dashboard checks both desktop apps every 30 seconds. Refresh rereads the local reports. Each app controls when it syncs with its service. The local formats may change with app updates.
- Connect Outlook requests delegated Mail.ReadBasic through Microsoft Graph PowerShell. Every five minutes the card selects up to three flagged messages or unread high-importance messages among the latest 75 Inbox items. Sender and subject are displayed on screen and held in memory. Stop sync clears the panel and stops polling. Microsoft Graph caches its own sign-in for your user. To sign out of that shared Graph PowerShell session, run outlook.ps1 -Disconnect. For optional Outlook integration, use PowerShell to install Microsoft.Graph.Authentication version 2.42.0 with `Save-Module` into `%LOCALAPPDATA%\LahoreClock\Modules`.

## Reset countdowns

Codex, Claude and Grok countdowns tick every second. Hover over a countdown for the exact reset time in the selected city. After expiry the dashboard waits for a new report. Claude shows separate five-hour and weekly rows. The widget reads the cachedUsageUtilization section of the local Claude Code configuration and the status-line report for active windows and reset times. A newer desktop weekly percentage can be shown alongside a still-valid weekly reset time. If no five-hour window is reported, no percentage or deadline is assumed. Opening /usage in Claude Code can refresh its local report.

## Rozora artwork

The brand folder contains the scalable icon, small tray variant and outlined wordmark. Run build-icons.cmd after editing the SVG files, then run build.cmd with Rozora closed. Brand.cs reads the filled paths and linear gradients used by these assets. The executable embeds both the dashboard vectors and the Windows icon, with ten sizes from 16 to 256 pixels.
