# Rozora · Microsoft Store listing (en-US)

## Short description

Build a Windows dashboard with a clock, weather, prayer times, music controls, a focus timer and optional AI usage cards.

## Description

Give your second screen a job, or keep a compact clock on your main desktop. Rozora brings the parts of your day you want to see into one Windows 11 dashboard.

Pick a city and display, then choose from 57 widgets. Start with a column layout or drag and resize individual cards. Give the forecast more room, keep your focus timer beside your music, or hide everything except the clock. Adjust colors and opacity to let your wallpaper show through.

See local time, a seven-day forecast and daily prayer times. Start a 25-minute focus session or follow your day’s progress. Optional widgets show active screen time, priority Outlook messages and usage limits from supported AI apps.

No Rozora account is required. Weather and prayer times need internet access. Spotify controls require an active desktop session. Priority Outlook mail requires a Microsoft account and separate Microsoft Graph PowerShell setup. AI cards depend on compatible local reports from Codex, Claude or Grok Bot. Available limits and reset times vary. Screen time, mail and AI readers start off. Screenshots use sample data.

Use the searchable gallery to add tasks, world clocks, system graphs, network speed tests, photo frames and mini games. Connected widgets need internet access. Speed tests can transfer hundreds of MB.

## What’s new in v1.5.0 Connected Productivity

Open Settings → Widgets → Browse widget gallery → Connected. Plan projects on a local Kanban board and review meetings and deadlines in Unified agenda. Optional Google Calendar, Outlook Calendar and Gmail connections require a desktop app registration. Todoist and Notion require provider tokens. All seven widgets start disabled. Compact icon controls leave more space for readings, and Azan times shows a countdown to the next prayer today.

## Features

- Search 57 widgets, choose a layout preset or drag and resize individual cards.
- Choose a city for local time, seven-day weather and prayer times.
- Use a dedicated monitor or switch to a smaller clock.
- Set card colors and control background, card and text opacity.
- Run focus sessions and track optional screen time locally.
- Control Spotify and see important unread Outlook messages.
- Follow supported AI usage windows and reset countdowns.

## Search terms

desktop dashboard, clock widget, second monitor, focus timer, weather, prayer times, screen time

## Desktop screenshot captions

1. See your day, forecast and activity together.
2. Drag, swap and resize widgets in edit mode.
3. Spread widgets across four columns in the light theme.
4. Keep your clock and focus timer together in a two-column layout.

## Product details

- Publisher: MSR Builds
- Category: Productivity
- Website: https://rozora.msrbuilds.com/
- Privacy: https://rozora.msrbuilds.com/policies/#privacy
- Support: https://github.com/msrbuilds/Rozora/issues
- Documentation: https://rozora.msrbuilds.com/docs/
- Copyright © 2026 MSR Builds. MIT License.
- Windows 11 desktop, x64. English (United States).

## Certification notes (private)

Rozora is a WPF desktop app. It needs runFullTrust to display a transparent multi-monitor desktop window, provide a system tray icon, use the Windows media session, and access optional local activity and AI reports. The Outlook integration runs the bundled outlook.ps1 through Windows PowerShell and needs the Microsoft Graph authentication module and user consent for Mail.ReadBasic. None of these optional integrations is required to test the dashboard.

Exit any portable instance first. Launch Rozora, keep the default city, select a connected monitor and leave the default widgets selected. Open the dashboard, choose Edit, resize a card and choose Done. Open Settings to switch layouts. Esc hides the dashboard outside edit mode. Click the tray icon to restore or right-click it to exit. Startup is opt-in through Windows Startup apps. Microsoft Store manages updates.
