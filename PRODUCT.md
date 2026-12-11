# Product

<!-- impeccable:product-schema 1 -->

## Platform

windows (native WPF desktop app on Windows 11 x64; none of web/ios/android/adaptive applies)

## Users
A single student who installs FocusLock on their own PC to lock themselves out of distracting apps and websites while studying. They use it at night in a quiet room and during the day at a desk; both happen regularly. Every task matters to them: starting a session quickly, glancing at a running session mid-study, and editing the block lists.

## Product Purpose
Self-imposed study sessions: pick a duration, and until the timer ends the selected apps are closed and the listed websites are blocked in every browser. A PIN protects lists and early stops; strict mode needs a recovery key. Success means a session starts in seconds and cannot be talked out of mid-study.

## Positioning
Local, free, open source (GPL-3.0-or-later), no account, no cloud, no tracking. Enforcement runs in a SYSTEM service (process sweep, hosts-file block, WFP filters, Chrome/Edge extension), not in the window, so closing the window never ends a session.

## Operating Context
Opened from the Start menu or the tray icon. Lives beside study material (lecture tabs, PDFs, Word). Sessions run 25 minutes to several hours; the window is often minimized to the tray during a session.

## Capabilities and Constraints
- Pages: dashboard, start session, block list, allowed list, schedule, statistics, diagnostics, about, settings.
- Arabic-first with right-to-left layout; English must stay fully supported.
- Dark and light themes must both stay.
- Built in WPF with code-behind (MainWindow.xaml.cs builds most pages imperatively); styles in Controls.xaml and FocusControls.xaml.
- App icon and name "FocusLock" exist (src/FocusLock.Desktop/Assets).

## Brand Commitments
- Name: FocusLock.
- No gamification: no points, badges, streak hype, or loud colors.
- Calm and uncluttered: no long explanatory text on the main screen.
- Nothing that distracts during study: minimal motion, no sounds.

## Evidence on Hand
Real data comes from the service: remaining seconds, block/allow lists, completed and interrupted session counts, browser extension heartbeat. No testimonials or usage figures exist; do not invent any.

## Product Principles
1. Starting a session is the shortest path in the app.
2. A running session is readable at a glance from across the desk.
3. The interface stays quiet so studying stays the focus.
4. Arabic and English, dark and light, are equal citizens.

## Accessibility & Inclusion
Keyboard focus visible on every control; screen-reader names exist (AutomationProperties) and must be kept. Respect the Windows "show animations" setting.
