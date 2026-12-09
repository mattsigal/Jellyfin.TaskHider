# Jellyfin TaskHider

A lightweight Jellyfin server plugin that lets you hide individual vanilla (`Jellyfin Base`) and plugin-provided scheduled tasks from the **Scheduled Tasks** dashboard — without disabling them.

## Why?

Plugins often register background tasks that you might never intend to run manually, cluttering **Dashboard -> Scheduled Tasks** and making it easy to trigger the wrong task by misclicking its play button. Task Hider removes chosen tasks from the dashboard list across all clients while leaving their triggers, schedules, and API endpoints untouched.

## Screenshots

The plug-in UI showing an assortment of both visible and hidden tasks:

<img width="2077" height="1055" alt="2026-12-08_21-57-10_brave" src="https://github.com/user-attachments/assets/6829a130-d212-43a8-bbd3-19c823006f17" />

Filtered list via Moonfin's Administration panel:

<img width="2534" height="1529" alt="2026-12-08_22-02-28_moonfin" src="https://github.com/user-attachments/assets/255c403c-a407-4932-8e8b-c6fd6b79146e" />

## Features

- **Hides both vanilla and plugin tasks** without disabling schedules or breaking internal `TaskManager` queueing.
- **Works across all clients** (Jellyfin Web, Moonfin, mobile apps, etc.) by filtering server-side on both `GET /ScheduledTasks` and live WebSocket `ScheduledTasksInfo` pushes.
- **Sortable & filterable management table** under **Dashboard -> Plugins -> Task Hider**:
  - **Source** (`Jellyfin Base` or the owning plugin name)
  - **Category** (the section heading on the Scheduled Tasks page)
  - **Task** (name and description)
  - **Last Run** (relative time with local timestamp tooltip)
  - **Task Length** (duration of the last run)
  - **Visibility** (checkbox enabled by default; uncheck to hide)
- **Live search & dropdown filters** for Source, Category, and Visibility.
- **Zero external runtime dependencies** (single ~50 KB DLL).

## Installation

### Via Jellyfin Plugin Repository (Recommended)

1. Open Jellyfin and go to **Dashboard -> Plugins -> Repositories**.
2. Click **+** to add a new repository:
   - **Repository Name:** `Task Hider`
   - **Repository URL:** `https://raw.githubusercontent.com/mattsigal/Jellyfin.TaskHider/main/manifest.json`
3. Go to **Dashboard -> Plugins -> Catalog**, find **Task Hider** under **Administration**, and click **Install**.
4. Restart Jellyfin.

### Usage

1. Go to **Dashboard -> Plugins -> Task Hider**.
2. Uncheck the **Visibility** box for any tasks you want hidden from **Dashboard -> Scheduled Tasks**.
3. Click **Save**. Changes take effect immediately (including live WebSocket updates to open dashboard tabs).

To unhide a task later, return to **Dashboard -> Plugins -> Task Hider** (which always displays the full list), re-check its box, and click **Save**.

## Building & Releasing

### Local Build & Test

```bash
dotnet test -c Release
dotnet publish Jellyfin.TaskHider/Jellyfin.TaskHider.csproj -c Release -o publish
```

### Automated Releases

Pushing a version tag (for example, `v1.0.0.0`) triggers [publish.yaml](.github/workflows/publish.yaml), which runs the test suite, builds and zips `Jellyfin.TaskHider.dll`, updates `manifest.json` with the new MD5 checksum, and publishes a GitHub Release ready for Jellyfin's plugin catalog.

## License

[MIT](LICENSE)
