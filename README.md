<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="brand/logo-dark.svg">
    <img src="brand/Logo.png" width="300" alt="Rozora">
  </picture>
</h1>

<p align="center">
  <strong>A customizable desktop dashboard for Windows 11</strong><br>
  Keep your schedule, weather, music and AI limits in view on one screen or a dedicated second display.
</p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9N9LBQTR4HFB"><img src="site/public/store-badge.svg" width="220" alt="Get Rozora from Microsoft Store"></a><br>
  <sub>Windows 11 x64 · Recommended · <a href="https://github.com/msrbuilds/Rozora/releases/latest/download/Rozora-win-x64.zip">Portable ZIP</a></sub>
</p>

<p align="center">
  <a href="https://rozora.msrbuilds.com/">Website</a> ·
  <a href="https://rozora.msrbuilds.com/docs/">Documentation</a> ·
  <a href="https://rozora.msrbuilds.com/policies/">Code signing policy</a> ·
  <a href="https://rozora.msrbuilds.com/policies/#privacy">Privacy policy</a> ·
  <a href="#features">Features</a> ·
  <a href="#clock-layouts">Clock layouts</a> ·
  <a href="#get-started">Get started</a> ·
  <a href="https://github.com/msrbuilds/Rozora/releases/latest">Release notes</a> ·
  <a href="https://github.com/msrbuilds/Rozora/releases/latest/download/Rozora-win-x64.zip.sha256">SHA-256</a>
</p>

![Classic, Liquid Glass and Dot Matrix widgets on one dashboard](site/public/showcase/01-Styles.webp)

*Sample data. [Explore all ten feature previews](https://rozora.msrbuilds.com/).*

## [v1.9.0 Islamic Essentials](https://github.com/msrbuilds/Rozora/releases/tag/v1.9.0)

[Illustrated guide](https://rozora.msrbuilds.com/docs/#islamic) · [Windows x64 ZIP](https://github.com/msrbuilds/Rozora/releases/download/v1.9.0/Rozora-win-x64.zip)

![Islamic dashboard in Urdu with prayer times, Hijri date and Qibla](site/public/docs/islamic-rtl.png)

Press **Ctrl+Alt+G → Islamic** to add any of ten optional widgets. Under **F10 → Desktop Freedom**, preview the Islamic template and create a profile with the clock, Hijri date, Qibla, Azan times, fasting times and prayer tracker.

Use **F10 → Location** to set the city, calculation method, Asr convention and Islamic widget language. English, Arabic and Urdu are supported on these cards. The main app controls remain in English. The executable includes [Amiri](https://github.com/google/fonts/tree/main/ofl/amiri) for Arabic and [Noto Nastaliq Urdu](https://github.com/google/fonts/tree/main/ofl/notonastaliqurdu) for Urdu. Both fonts work offline without installation. Their SIL Open Font Licenses are embedded and available in [brand/fonts](brand/fonts).

The Qibla compass uses north at the top. Each petal on the tracker represents a prayer, the Tasbeeh beads show progress toward your goal and the fasting sun moves from Fajr to Maghrib.

- **Hijri calendar**, **Ramadan companion** and **Islamic events** use Umm al-Qura estimates. Browse months, follow fasting progress and see upcoming dates. Adjust by up to two days either way for local moon sightings. The day changes at midnight in the selected city.
- **Sehri and Iftar** counts down to Fajr or Maghrib using the prayer schedule. **Qibla** shows the bearing clockwise from true north and distance from your selected city. Check local timings before relying on estimates.
- **Daily Quran** and **Daily Hadith** rotate offline through eight verses (94:5–8 and 112:1–4) and seven selections from Sahih al-Bukhari (1, 10, 13, 5027, 6018, 6021 and 6024). Open details for Arabic, brief English and Urdu meanings, and links to [Quran.com](https://quran.com/94/5) or [Sunnah.com](https://sunnah.com/bukhari:1).
- **Digital Tasbeeh** tracks a daily goal with undo. **Prayer tracker** lets you check off individual prayers, review the last seven days and follow your streak.
- **Azan reminders** start off. Enable individual prayers in Location and choose an advance notice or a notification at prayer time. Reminders use the main city while Rozora runs, including in the tray, even if the reminder card is hidden. Optional audio plays at prayer time using your own local MP3, WAV or M4A. Use Test and Stop to check playback.

Run `build.cmd islamic` to build `dist\islamic\rozora.exe`. Run `build.cmd verify` followed by `dist\Verify.exe --islamic` for focused checks.

## [v1.8.0 Smart Workspaces](https://github.com/msrbuilds/Rozora/releases/tag/v1.8.0)

[Smart Workspaces guide](https://rozora.msrbuilds.com/docs/#workspaces) · [Download the Windows x64 ZIP](https://github.com/msrbuilds/Rozora/releases/download/v1.8.0/Rozora-win-x64.zip)

![Automatic profile rules, quick actions and additional dashboards](site/public/docs/panel7.png)

- **Stacks** — Right-click a dashboard widget, choose **Widget stack → Stack with…**, then select another card. Click the page indicator to advance. Right-click to select a page, unstack, or rotate every 10, 30 or 60 seconds.
- **Groups** — Choose **Widget group → Group with…**. In Edit mode, move or resize a member to transform the group. Invalid moves are rejected. Lock or ungroup from the same menu. Creating a stack or group switches to free placement. A widget can belong to one stack or group.
- **Copies** — Use the duplicate icon on an active gallery tile or right-click a card. Copies have independent settings, including location on supported widgets.
- **Quick actions** — The lightning button opens pinned Quick launcher targets and named shortcuts. Add one per line, for example `Docs | https://rozora.msrbuilds.com/docs/`. Local folders and full executable paths also work.
- **Layout history** — Use Ctrl+Z and Ctrl+Y while editing. The lightning menu restores up to 20 committed geometry, column and grouping changes during the session. Changing profiles or adding or removing a copy clears this history.

Open **F10 → Desktop Freedom** for the remaining controls.

- **Smart profiles** — Create profiles first, then enter one rule per line, such as `08:00 | Work`, `19:00 | Default` or `Code.exe | Developer`. Enable automatic profiles. Foreground apps take priority over dashboard city time. Automatic switching pauses while editing or browsing settings and the gallery.
- **Additional dashboards** — Assign a saved profile to another display. It opens as a read-only live dashboard with floating cards docked. Select Off and reselect the profile to refresh its layout.
- **Community layouts** — Browse one or more shared JSON files, preview them with sample data and import a selection as a new profile. Export a layout to share it. Rules, actions, monitor assignments and private content stay local.
- **Transitions** — Toggle fades between profiles, stack pages and themes. Windows animation preferences take priority.
- **Smart alerts** — Select CPU, RAM, GPU or AI plan thresholds and a reminder interval for upcoming events and deadlines. Usage alerts depend on active widgets and available reports. Windows notification settings apply.

## [v1.7.0 Personalization](https://github.com/msrbuilds/Rozora/releases/tag/v1.7.0)

Open **F10 → Appearance** to compare five clock faces and seven card themes. Schedule day and night styles, add a wallpaper and share your theme. **Desktop Freedom** lets you preview five dashboard templates and create a separate profile. Right-click a widget to choose a size, font, accent or corner shape.

Codex and Claude Code now show daily, monthly and lifetime token totals from available local sessions. Hover over the counts for exact values and the first recorded date.

[Personalization guide](https://rozora.msrbuilds.com/docs/#personalization) · [Local token history](https://rozora.msrbuilds.com/docs/#ai)

![Productivity dashboard preview](site/public/docs/template-dialog.png)

## v1.6.0 Developer Dashboard

Mix [card styles](#card-themes), open the gallery with **Ctrl+Alt+G**, and check system and network activity on circular gauges. Media Player follows active Windows sessions, including Firefox. Claude usage combines available reports separately for each active window.

Open **Widget gallery → Developer**. Add a card, then use its header controls to configure it, move to the next item or view all results. Duplicate a card to watch two repositories or providers side by side.

| Widget | Setup and refresh behavior |
| --- | --- |
| Docker monitor | Start Docker Desktop. Every 15 seconds the card reads container state, health when configured, CPU and memory from the Docker CLI's current context. |
| Website uptime | Enter up to six HTTPS addresses, one per line. Each minute Rozora measures time to response headers and reports redirects without following them. Use public paths without credentials. |
| Repository stats | Enter a public GitHub repository such as `msrbuilds/Rozora`. Stars, forks, latest release and open issues excluding pull requests refresh every ten minutes. |
| Deployments | Enter a Vercel project ID and optional team ID, a Netlify site ID, or a Dokploy application ID and trusted HTTPS server origin. The card checks the five most recent deployments every two minutes. |
| AI API costs | Use an OpenAI or Anthropic organization admin key with cost report access. Reported USD totals refresh every 15 minutes and follow UTC days and months. Billing can lag. Subscription limits stay on their own cards. |
| Domain & TLS | Enter a bare domain such as `example.com`. Every six hours Rozora checks the exact host on port 443 and uses the IANA RDAP directory to query the registry. Subdomains, unsupported registries and invalid certificates can leave a date unavailable. |
| Service status | Every two minutes Rozora checks the public status pages for OpenAI, Anthropic, GitHub and Cloudflare. Active incidents appear first. |

Keys for deployments and API costs use Windows data protection and stay outside layout exports. Copies and profiles share one key per provider or Dokploy origin. **Edit → Forget shared key** removes it locally. Revoke the key at the provider to disable it everywhere. Never put tokens in a URL or project ID.

## [v1.5.0 Connected Productivity](https://github.com/msrbuilds/Rozora/releases/tag/v1.5.0)

Open **Widget gallery → Connected**. All seven new widgets are optional. Updating keeps your existing layout.

![Connected widgets with sample data](site/public/docs/connected.png)

- **Kanban board** saves tasks locally. Choose Open board, type a task and press Enter. Drag the title or use the arrows to change its column.
- **Unified agenda** brings together local appointments, incomplete daily tasks, deadlines, Kanban cards in Doing, connected calendars and today’s Todoist tasks. Times follow the primary dashboard city.
- **Google Calendar** and **Outlook Calendar** show up to 100 upcoming events over 14 days. Open a meeting link or the event page. The running dashboard checks for reminders within ten minutes of a timed event.
- **Gmail** shows the unread inbox count and up to five important unread messages. Rozora requests metadata access for subject and sender.
- **Todoist** shows up to 100 tasks due today in priority order. Done asks for confirmation before completing the task in Todoist.
- **Notion** lists recent pages. Choose View and select a shared data source to see its entries and status. The selector and list each use the first response page.

### Widget controls and spacing

Hover over an icon beside a widget title to see its action. Use **Tab** to move between controls and **Enter** or **Space** to activate one. The pencil edits a card, the circular arrow refreshes it, and the arrow pointing out of a square opens a linked item.

Widgets adjust their spacing as you resize them. Azan times highlights the next prayer today and shows how long remains. The five times switch to a list on taller cards.

![Compact widget controls and sample readings](site/public/docs/collection.png)

### Connect a service

1. For Google, enable the Calendar or Gmail API in your project and create a [Desktop OAuth client](https://developers.google.com/identity/protocols/oauth2/native-app). Enter its ID and client secret in Connect. Grant access in the browser separately for each widget.
2. For Outlook Calendar, register a [Microsoft public desktop client](https://learn.microsoft.com/en-us/entra/identity-platform/scenario-desktop-app-registration) for your account type. Use the redirect URI `http://localhost` and delegated `Calendars.Read`. Enter the application ID and sign in. This is separate from priority mail.
3. For Todoist, enter a personal API token. For Notion, enter an internal integration secret with read access and share the relevant pages with that integration. Use the password field in the widget. Keep credentials out of notes and layout files.

While the dashboard is active, connected widgets refresh about every five minutes. Unified agenda can refresh connected calendars and Todoist even when their cards are hidden. Each provider connection is shared across copies and profiles. **View → Disconnect** removes its local credentials and cached items. Use the provider’s own settings to revoke access. Credentials are encrypted with Windows data protection under the current user and kept outside settings and layout exports. Board entries are local plain text.

## [v1.4.0 Everyday Essentials](https://github.com/msrbuilds/Rozora/releases/tag/v1.4.0)

![Eight Everyday widgets with sample data](site/public/docs/everyday.png)

[Illustrated setup guide](https://rozora.msrbuilds.com/docs/#everyday) · [Explore all 74 widgets](#widget-gallery)

Open **Widget gallery → Everyday**. All eight cards are optional. They support duplicate copies, floating windows, saved layouts and the dashboard editor. Existing profiles keep their current widgets.

| Widget | How to use it |
| --- | --- |
| Media Player | Rozora follows playing Windows media sessions, including Firefox. Select **Source** to cycle players manually until new playback starts. Only controls supported by that session are active. The Spotify card stays Spotify-specific. |
| Audio mixer | Select **Mix** to see volume sliders and mute buttons for apps on the default output. Release a slider to apply it. Sessions with the same process name are grouped. |
| Quick controls | **Adjust** controls speaker volume, microphone level, mute and the default playback output. Windows sound settings are available if switching is unsupported. **Display** checks for built-in brightness controls and DDC/CI monitors. Select **Apply** for the chosen display. |
| Smart calculator | Type an expression or use the keypad. Try 240 × 15% for 36. **Convert** supports length, mass, volume, time, data and temperature in both directions. Each copy keeps its last 20 results in memory. |
| Air quality | See the US AQI and PM2.5 in µg/m³. Hover over bars for readings. **24 hours** includes six earlier hours for comparison. Data from [CAMS ENSEMBLE](https://open-meteo.com/en/docs/air-quality-api#citation) via [Open-Meteo](https://open-meteo.com/en/docs/air-quality-api). |
| Hourly weather | See temperature and precipitation probability by local hour. Hover over the temperature graph or select **24 hours** for the full table. The dashboard city applies to the originals. Duplicate a card for a different city. |
| Process monitor | Toggle CPU or working-set memory, then browse three processes at a time. CPU is sampled over an interval and normalized across logical processors. Protected processes may be omitted. |
| Quick search | **Apps** searches Start menu shortcuts. **Files** opens a Windows Explorer search for files and folders. **Web** opens a Bing search in the default browser only when submitted. |

Audio controls change Windows settings for the selected device or app. Rozora reads microphone volume and mute state without recording audio. Media metadata, search terms and process samples are not saved in layouts. Enabled forecast cards send city coordinates to Open-Meteo and refresh every 15 minutes, retrying after five minutes on failure.

## [v1.3.0 Desktop Freedom](https://github.com/msrbuilds/Rozora/releases/tag/v1.3.0)

<p align="center"><img src="site/public/docs/clock-local.png" width="42%" alt="Floating Lahore clock"> <img src="site/public/docs/clock-tokyo.png" width="42%" alt="Floating copy set to Tokyo"></p>

[Desktop Freedom guide](https://rozora.msrbuilds.com/docs/#desktop-freedom) · [Profiles and shortcuts](https://rozora.msrbuilds.com/docs/#profiles)

Open **Settings → Desktop Freedom** or right-click a dashboard widget to get started. Existing dashboards become the **Default** profile.

- **Detach** a widget, drag its background and resize it from the lower-right corner. Right-click it to move it to another screen, pin it above other apps or return it to the dashboard. Choose **Show only floating widgets** to clear the rest of the screen. Restore the dashboard from a floating widget or the tray.
- **Duplicate** any of the 74 widget types. Each profile supports 32 additional copies. For example, duplicate Weather and right-click the copy to choose a second city. Copies can have their own content, size, color and opacity. Removing a copy deletes its saved content.
- **New profile** starts from the current dashboard. Changes save automatically. Switch profiles from settings or the tray. Layout, visibility, appearance and copies belong to the profile. Original widget data, primary city, connected accounts and startup preferences are shared.
- **Export** saves a layout as JSON without widget content, city, account details or launcher paths. **Import** previews the widget types and creates a new named profile using local data and connections.
- **Click-through mode** lets clicks reach the windows underneath Rozora. Right-click the tray icon and choose **Restore mouse input** to turn it off. Click-through and floating-only mode reset when Rozora restarts.

| Global shortcut | Action |
| --- | --- |
| Ctrl + Alt + R | Show or hide Rozora and its floating widgets |
| Ctrl + Alt + E | Edit the dashboard |
| Ctrl + Alt + D | Toggle click-through |
| Ctrl + Alt + P | Cycle through profiles alphabetically |
| Ctrl + Alt + S | Open Desktop Freedom settings |

Disable shortcuts or check for conflicts under **Settings → Desktop Freedom**.

## New in v1.2.2

GitHub activity now shows open issues alongside pull requests for public profiles and organizations. Select **Next** to browse recently updated items and **Open** to view the selected issue or pull request on GitHub.

## New in [v1.2.0](https://github.com/msrbuilds/Rozora/releases/tag/v1.2.0)

Browse **74 widgets** in the [widget gallery](https://rozora.msrbuilds.com/docs/#gallery). The 63 additions are optional. Search by name, check how many cards you use in each category and add a preview to your dashboard.

![Searchable widget gallery](site/public/docs/gallery.png)

Track CPU frequency, installed RAM and dedicated GPU memory alongside live usage gauges. Network monitor keeps your last speed test alongside live traffic. A manual test uses three parallel connections for six seconds each way after warm-up and can transfer hundreds of MB.

Select **Edit** beside the gear to move and resize widgets. Give the forecast more room, separate prayer times from the clock or swap the music player with your focus timer. Hold **Alt** for fine placement. **Undo** reverses the last move, **Cancel** discards the draft and **Done** saves it.

![Edit mode showing each widget with its own resize handles](site/public/docs/editor.png)

| Settings → Widgets | Settings → Layout |
| --- | --- |
| ![Widget visibility switches](site/public/docs/panel0.png) | ![Six presets and column controls](site/public/docs/panel6.png) |
| Toggle widgets without rerunning setup. Right-click a card for its actions, color, opacity and visibility. | Start with six presets or adjust one to four columns, spacing and card sizes. Switch back with **Restore freeform**. |

[Read the layout guide](https://rozora.msrbuilds.com/docs/#layouts) · [Learn the editor controls](https://rozora.msrbuilds.com/docs/#editor)

## Features

| | What you can do |
| --- | --- |
| **Clock and weather** | Choose a city to see its local time, date, current conditions and seven-day forecast. |
| **Prayer times** | See the next prayer at a glance and choose your calculation method and Asr convention. |
| **AI usage** | Track Codex, Claude and Grok Bot limits and reset countdowns when local reports provide them. Claude supports separate five-hour and weekly windows. |
| **Focus and activity** | Start a 25-minute focus session, take a five-minute break and see active screen time, AI app time and day progress. |
| **Music and mail** | Control Spotify playback and see flagged or high-priority unread Outlook messages. |
| **Appearance** | Choose individual card colors and adjust the opacity of the dashboard, cards and foreground separately. |
| **Multiple displays** | Start with Windows on your preferred screen. If it connects late, Rozora waits in the tray and opens when it becomes available. |

## Widget gallery

Use the **Widget gallery** button beside Edit, press **Ctrl+Alt+G**, or right-click empty dashboard space and choose **Widget gallery**. Use **Ctrl+F** to search 74 sample previews or filter by category. Utility (3/8) means three of its eight widgets are on your dashboard. The 63 additional widgets start disabled. Add a card, close the gallery and use its controls to configure it. Right-click to hide it. Existing column presets and freeform editing work with the new cards. Crowded columns scroll to keep cards readable.

Set the **Dot Matrix accent** under **Settings → Appearance**. Reset restores the default red for light or dark cards.

Smaller widgets automatically adjust spacing, text and controls in both columns and freeform layouts. Resize a card in **Edit** and release it to see the new layout. Wide, shallow cards spread readings and controls across the available width while keeping artwork and puzzle tiles in proportion. Tall forecasts and prayer schedules switch to lists. Short agenda cards put the time beside the event title. Hover over a shortened appointment for its full date and title. The gallery category is hidden on compact cards to leave more space for content.

| Category | Cards |
| --- | --- |
| Islamic | Hijri calendar, Ramadan companion, Sehri and Iftar, Quran verse, Daily Hadith, Digital Tasbeeh, Qibla direction, Azan reminders, Islamic events, Prayer tracker |
| Developer | Docker monitor, Website uptime, Repository stats, Deployments, AI API costs, Domain & TLS, Service status |
| Connected | Google Calendar, Outlook Calendar, Gmail, Unified agenda, Kanban board, Todoist, Notion |
| Everyday | Media Player, Audio mixer, Quick controls, Smart calculator, Air quality, Hourly weather, Process monitor, Quick search |
| Utility | System monitor, Network monitor, World clocks, Quick launcher, Battery & devices, Currency converter, Storage monitor, Clipboard manager |
| Productivity | Today’s tasks, Calendar & agenda, Sticky notes, Habit tracker, Event countdown, GitHub activity, Break reminder, Work sessions |
| Entertainment | Photo frame, Live sports, Audio visualizer, Ambient sounds, News feed, Movie & TV tracker, Daily discovery, Mini games |
| Signature | Developer Pulse, Internet Health, Desk Garden, Meeting Mode, On This Day, Sky Watch, Cricket Companion |

### Getting started with the new cards

- **Plan your day.** Put one task, habit or project on each line. Start a task with `!` to give it priority. Task checks reset daily. Enable Desk Garden to earn growth points for completed focus sessions and tasks. Break reminders and project timers run while the dashboard is visible.
- **Schedule.** Calendar and Meeting Mode share a local agenda. Enter one appointment per line, such as `2027-05-12 14:30 | Design review | https://example.org/meeting`. The HTTPS link is optional. Event countdown uses its own list in the same format. Times use the dashboard city. For World clocks, enter IANA names like `Asia/Karachi`, one per line.
- **Media.** Select a JPEG or PNG folder for Photo frame or On This Day. Anniversaries use file modification dates. Mini games includes 4×4 Sudoku and sliding tiles. The five ambient loops are synthesized locally. Start the visualizer to analyze the default playback device in memory. It requires a supported floating-point mix format. Hiding the dashboard stops audio and clears unpinned clipboard history.
- **Monitoring.** System monitor shows CPU, RAM and GPU usage on circular gauges, with Windows-reported CPU frequency, installed RAM and dedicated GPU memory. Hover over a gauge for recent usage history. On multi-GPU systems it tracks the busiest engine on the adapter with the most dedicated memory. Hover over the VRAM value for the adapter name. A dash indicates an unavailable reading. Network monitor and Internet Health time HTTPS requests to Cloudflare about once a minute. The 24-hour graph marks failed checks in amber and leaves unmeasured intervals blank. A failed request may also mean the endpoint is blocked.
- **Speed test.** Network monitor shows live traffic and the last test as two pairs of gauges. Green points down for downloads and blue points up for uploads. Each pair shares an automatic scale. Hover over a gauge to see its range. Choose **Speed test** to measure download and upload through Cloudflare. After warming up three parallel connections, Rozora transfers data for six seconds per direction and includes the time to finish outstanding requests. Uploads use generated data. Fast connections can transfer hundreds of MB or more per test. The result is an estimate in Mbps, saved locally with the test time. Canceling or losing connectivity preserves the previous result.
- **Developer tools.** Enter a username or organization name for GitHub activity or `owner/repository` for Developer Pulse. Personal profiles show contributions or recent public events and count open issues and pull requests authored by that user. Organizations show up to 100 public events from the last 28 days and count open issues and pull requests across their public repositories. Select **Next** to browse the five most recently updated items of each kind and **Open** to view an item on GitHub. Optional notifications require a token with notifications read access in the `ROZORA_GITHUB_TOKEN` environment variable. Restart Rozora, then select **Alerts**. The token is used only for the GitHub notifications request and is never saved in Rozora settings.

### Data and privacy

Widget configuration, agenda links, task history, notes, pinned snippets and project totals are stored as plain text in `%LOCALAPPDATA%\LahoreClock\settings.json`. Hiding a card preserves its configuration. Clipboard history requires **Start capture** and is held in memory unless you choose to pin text. Avoid storing passwords or private keys. Photo files and audio samples stay on the PC.

Enabled connected cards request data from their respective providers. Currency converter uses [ExchangeRate-API](https://www.exchangerate-api.com/) reference rates. Enter an amount and two codes such as `25 USD PKR`. Live sports and Cricket Companion use ESPN scoreboards, prioritize Pakistan in Cricket Companion and show available live innings details for the first live cricket match. Coverage varies. News accepts up to five direct HTTPS RSS or Atom feeds and defaults to BBC Technology. Movie & TV tracker combines a local watchlist with US Apple movie listings and the next day's [TVmaze](https://www.tvmaze.com/) schedule. Add a release reminder with `2027-05-12 | Title`. On This Day includes Wikipedia history via Wikimedia. Sky Watch uses the city's Open-Meteo forecast and estimates the lunar phase. Public feeds can change or become unavailable. Stale results are labeled.

## Card themes

Choose **Settings → Appearance → Card theme** for the whole dashboard. Right-click a card or a floating copy and choose **Card theme** to give it its own look. Choose **Use shared theme** to follow the dashboard again. Profiles and exported layouts remember both choices.

- **Classic** keeps the original card surfaces and typography.
- **Liquid Glass** uses translucent tints, curved highlights, circular controls and light or dark text shadows. Dark tints retain a soft reflection. A highlight follows the pointer along the rim when Windows animations are enabled. Enable **Live wallpaper glass** in Appearance and lower Dashboard opacity to see Windows blur and optical refraction along the edges. Each screen shares a reduced-resolution wallpaper frame across its glass cards, updated up to 11 times per second. The dashboard pauses this work when hidden or minimized. Turn the switch off for the lighter translucent effect.
- **Dot Matrix** uses a dot alphabet for headings, timers and numeric readouts, with dotted charts and progress meters. Names, longer labels and unsupported characters use the regular font.

- **Minimal** removes the card outlines. **Solid** adds a flat blue surface. **Neon** combines a gradient and a bright rim. **Monochrome** uses neutral text and accents.

### Personalization · v1.7.0

Open **F10 → Appearance** to compare Digital, Flip, Analog, Minimalist and Dot Matrix previews. Select a thumbnail to apply the shared face. Right-click a clock and choose **Personalize → Clock face** to preview and override it individually. Enable **Reveal actions on hover** to hide action icons until the pointer or keyboard focus enters a widget. Right-click a widget and open **Personalize** for its typeface, accent, corners and clock face. **Background color** and **Card theme** are in the same right-click menu.

**Automatic themes** follows the dashboard city’s time. Choose day and night start hours and styles. Choosing a manual shared style pauses the schedule. **Dashboard wallpaper** offers three gradients or a local image up to 32 MB, with optional blur. The wallpaper is confined to Rozora.

**Share a theme** exports appearance settings for the original widgets as JSON. Import replaces appearance in the current profile after confirmation. Local pictures, copies, layout, account information and widget content stay out of the theme file.

In **Desktop Freedom**, select a Productivity, Developer, Gaming or Minimal thumbnail to preview the dashboard with sample data. Choose **Back** to keep browsing or **Create profile…** to name a separate profile. Right-click a dashboard widget and choose **Size in editor** for Small, Medium, Large or Wide. Choose **Done** to save a freeform arrangement. Floating widgets resize immediately. Drag to snap to the grid and follow the cyan edge and center guides. Hold **Alt** for precise placement without snapping.

## Clock layouts

Switch from the full dashboard to a smaller, draggable clock. Each layout has a light and dark theme.

| Panorama | Portrait | Compact |
| :---: | :---: | :---: |
| ![Wide dark clock with weather alongside the time](previews/Lahore0.png) | ![Tall dark clock and weather card](previews/Lahore1.png) | ![Compact dark clock and temperature](previews/Lahore2.png) |
| ![Wide light clock with weather alongside the time](previews/Lahore3.png) | ![Tall light clock and weather card](previews/Lahore4.png) | ![Compact light clock and temperature](previews/Lahore5.png) |

## Get started

**Recommended** — [Get Rozora from Microsoft Store](https://apps.microsoft.com/detail/9N9LBQTR4HFB), select **Install**, then **Open**. Exit any running portable copy first. Microsoft Store manages updates.

**Portable option** — [Download the Windows ZIP](https://github.com/msrbuilds/Rozora/releases/latest/download/Rozora-win-x64.zip), extract all five files to a writable folder and run `rozora.exe`. The portable build is unsigned and may trigger a SmartScreen warning.

Choose your city, display and widgets, then select **Open dashboard**. You can revisit the wizard in **Settings → General → Run setup**.

Screen time, Outlook and AI usage readers are off by default. Widget selection applies to the full dashboard. The smaller clock layouts have fixed content.

## Using Rozora

Click the gear to open **Settings**, or press **F10** while Rozora has keyboard focus and edit mode is closed. Outside edit mode, press **Esc** to hide Rozora and click its tray icon to bring it back.


<details>
<summary><strong>Display, startup and appearance</strong></summary>

For the Store edition, use **Windows Settings → Apps → Startup**. For the portable edition, keep `rozora.exe.config` beside `rozora.exe`. Rozora runs once per Windows session. Open **Settings → General** or right-click the tray icon and toggle **Start with Windows** to launch Rozora automatically when you sign in. This setting applies only to your Windows account. If you move the app, enable startup again from its new location.

Drag a smaller layout to move it. Press Esc to hide the dashboard. Right-click the notification area icon for Panorama, Portrait, Compact, light theme, 24-hour time, always on top, reset position, weather refresh, hide or exit. Click the tray icon to restore a hidden window.

Rozora waits in the system tray until the saved display is available, checking once a second with no timeout. On first launch a single screen is preselected, with the Windows taskbar left accessible. With multiple screens, Rozora prefers DISPLAY2, then a secondary display. If that display disconnects, the dashboard returns to the tray and reopens when it reconnects. A dashboard you hide manually stays hidden. While waiting, click the tray icon to see the status, choose **Move to screen** to select another display, or exit.

On multi-monitor systems the Dashboard fills the selected display. The Move to screen menu recenters any layout. Use **Settings → Appearance** to set dashboard opacity (0–100%), card opacity (0–100%) and foreground opacity (10–100%) independently. The foreground includes text, icons, buttons, artwork and meters. Right-click a card to change its color, or use **Settings → Appearance**. Shared color sets the default for cards without individual colors. Choose Use shared color on a card to remove its override. Smaller layouts use the clock card color and card opacity. Changes save immediately. If fully transparent areas pass clicks through, use the tray menu. The dashboard shows seven days including today, with highs on the left and lows on the right. Hover over a forecast icon for conditions.

For Wallpaper Engine, set the focused, maximized and fullscreen playback rules for `rozora.exe` to **Run**. Rozora reads the wallpaper window or an isolated Windows wallpaper layer in memory. For regular Windows backgrounds it can also read the configured wallpaper image. It does not capture the entire screen, save frames or send them anywhere. If the renderer cannot supply a wallpaper frame, the card keeps its translucent tint.

</details>

<details>
<summary><strong>City, weather and Azan settings</strong></summary>

Click the city above the dashboard clock or choose **Settings → Location → Change**. Enter a city, choose **Search**, check the region and local time, then choose **Apply location**. The city sets the clock, calendar, day progress, weather, forecast and prayer schedule. Windows supplies daylight saving rules for the selected time zone. Lahore remains the default.

[Open-Meteo geocoding](https://open-meteo.com/en/docs/geocoding-api) receives your search text. The selected city coordinates and time zone go to Open-Meteo and AlAdhan. The app saves your city in settings.json and keeps separate local forecast and prayer caches for each location.

Current conditions in °C come from [Open-Meteo](https://open-meteo.com/). Refreshes every 15 minutes, retrying after 3 minutes on failure. Last data indicates a cached or delayed reading. Hover for details. Settings and the last reading are stored in %LOCALAPPDATA%\LahoreClock.

[AlAdhan](https://aladhan.com/prayer-times-api) supplies prayer start times. The default calculation method is University of Islamic Sciences, Karachi with Hanafi Asr. You can change the method and Asr calculation independently of the city. The next prayer today is highlighted. The schedule refreshes at midnight in the selected city. Mosque Azan and congregation times can differ. Audio is off by default.

</details>

<details>
<summary><strong>Spotify, screen time and Outlook</strong></summary>

- Spotify uses Windows media sessions. Start playback once in the Spotify desktop app to make its session available. The buttons target Spotify only. Artwork and track details stay in memory.

- Screen time measures active foreground use while the widget runs. It skips idle periods after a minute. AI time counts the foreground Claude, Grok Bot and Codex desktop processes. Terminal and browser activity cannot be attributed to individual AI services. The totals in today.json reset at midnight in the selected city. The focus timer tracks finished 25-minute sessions and offers five-minute breaks.

- Connect Outlook requests delegated Mail.ReadBasic through Microsoft Graph PowerShell. Every five minutes the card selects up to three flagged messages or unread high-importance messages among the latest 75 Inbox items. Sender and subject are displayed on screen and held in memory. Stop sync clears the panel and stops polling. Microsoft Graph caches its own sign-in for your user. To sign out of that shared Graph PowerShell session, run outlook.ps1 -Disconnect. For optional Outlook integration, use PowerShell to install Microsoft.Graph.Authentication version 2.42.0 with `Save-Module` into `%LOCALAPPDATA%\LahoreClock\Modules`.

</details>

<details>
<summary><strong>Codex, Claude and Grok Bot usage and reset times</strong></summary>

**Local tokens** shows today, the current calendar month and the lifetime of the session history available on this computer. Hover over the totals for exact counts and the earliest included date. Calendar boundaries follow the dashboard city. Removing session files can reduce the lifetime total. Missing history and incomplete scans are labeled.

- Codex counts increases in cumulative token totals from local JSONL files in `~/.codex/sessions` and `~/.codex/archived_sessions`. Claude Code counts input, output, cache reads and cache writes from `~/.claude/projects`, counting each assistant message once. Claude Desktop and Grok Bot plan percentages cannot be converted into token counts.
- The first scan runs in the background. Rozora checks for changes every 30 seconds. The local token index in `%LOCALAPPDATA%\LahoreClock` contains counts, timestamps, file metadata and hashed identifiers. It excludes message text and stays out of profile and theme exports.
- Codex reports the last available plan limits and credit balance from recent local session reports. Every 30 seconds the widget checks the ends of up to six recent Codex log files. No conversations are saved or sent by this widget. Expired windows disappear.

- Claude Desktop supplies the latest recorded plan percentage from its plan-usage-history.json. The dashboard omits desktop history over 24 hours old. A more recent seven-day Claude Code report takes priority. To use the optional status line, configure Claude Code to run `node "C:/path/to/Rozora/claude-usage.cjs"` as its status line command, using your actual install path. Open a new Claude Code terminal session and send a normal request. If Claude supplies rate limits, the helper stores only window labels, usage percentages and resets in claude.json. The desktop history does not provide a reset time. To remove the integration, remove the statusLine entry that points to this script from ~/.claude/settings.json before moving or deleting this folder.

- Grok Bot supplies the percentage and reset time from its weekly usage cache. Expired readings are hidden. The dashboard checks both desktop apps every 30 seconds. Refresh rereads the local reports. Each app controls when it syncs with its service. The local formats may change with app updates.

Codex, Claude and Grok countdowns tick every second. Hover over a countdown for the exact reset time in the selected city. After expiry the dashboard waits for a new report. Claude shows separate five-hour and weekly rows. The widget reads the cachedUsageUtilization section of the local Claude Code configuration and the status-line report for active windows and reset times. A newer desktop weekly percentage can be shown alongside a still-valid weekly reset time. If no five-hour window is reported, no percentage or deadline is assumed. If readings are stale, run /usage in Claude Code. Rozora checks local reports every 30 seconds and cannot force Claude to fetch account usage.

</details>

## Updates

Microsoft Store handles Store updates. For the portable edition, use **Check for updates** under **Settings → Updates** or in the tray menu. The optional daily check contacts GitHub and notifies you when a newer stable version is available. Installation requires confirmation and restarts Rozora. It verifies the package against the SHA-256 digest in GitHub's release metadata. Settings stay outside the install folder. The package is currently unsigned.

## Build from source

Install .NET Framework 4.8 and a Windows 11 SDK. Close Rozora, then run `build.cmd` from the project directory. Run `rozora.exe --preview previews` to regenerate the screenshots. See the [release guide](https://github.com/msrbuilds/Rozora/blob/main/RELEASING.md) for tests and packaging.

After a verification build, run `dist\Verify.exe --feeds` for an optional network smoke test with public examples. The results are written to `dist\feeds.log`. The regular widget tests use isolated settings and sample data.

The brand folder contains the scalable icon, small tray variant and outlined wordmark. Run build-icons.cmd after editing the SVG files, then run build.cmd with Rozora closed. Brand.cs reads the filled paths and linear gradients used by these assets. The executable embeds both the dashboard vectors and the Windows icon, with ten sizes from 16 to 256 pixels.

## Code signing policy

[@wpacademy](https://github.com/wpacademy) maintains Rozora, reviews contributions and approves signing requests. Microsoft Store packages are signed. Portable GitHub builds are currently unsigned. We are applying to SignPath Foundation for future releases. See the [code signing policy](https://rozora.msrbuilds.com/policies/) and [privacy policy](https://rozora.msrbuilds.com/policies/#privacy).

## License

Rozora’s code is available under the [MIT License](https://github.com/msrbuilds/Rozora/blob/main/LICENSE). This license grants no trademark rights to the Rozora or MSR Builds names and logos.

<details>
<summary>Full license text</summary>

```text
MIT License

Copyright (c) 2026 MSR Builds

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

</details>
