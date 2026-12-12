# SPI Tides & Wind

South Padre Island wind, gusts, waves, weather and tides with 24h / 3 / 5 / 10 day views.
Live at https://tides.kiteboardokoboji.com (Cloudflare Pages project `spi-tides`).

- `web/` — the whole web app (static `index.html`, manifest, icons). No build step.
- Data: NOAA CO-OPS tide predictions and Open-Meteo (forecast + marine).

Cloudflare Pages settings: build command empty, build output directory `web`.

## Android app

`android/` wraps the web app in a small native app (WebView) for Android 7+.
GitHub Actions (`.github/workflows/android.yml`) copies `web/` into the app and builds
`app-debug.apk` on every push to `main` and on pull requests. Download it from the
workflow run's **Artifacts** section.

## Windows screen saver

`windows/` is a small Windows screen saver (`SPI Tides.scr`, .NET Framework 4.8 + WebView2,
one file) that shows the live app full screen. Its settings pick the location and whether it
shows on every monitor; the app's own gear Settings are shared with it.
`.github/workflows/windows.yml` builds it, runs a quick smoke test with screenshots, and on
`main` uploads `SPI-Tides-Screensaver.zip` to the `windows-screensaver` release.
Install steps are in `windows/INSTALL.txt`.
