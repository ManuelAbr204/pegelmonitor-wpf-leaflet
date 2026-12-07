# PegelMonitor — water-level & weather data viewer

**University group project · Environmental Informatics, HTW Berlin**

This repository is a **curated frontend source-code sample** from the SemicolonSociety university project. It illustrates how a C#/.NET WPF desktop UI can display environmental station data and communicate with an interactive Leaflet map using WebView2.

## Project context

The group project explored the integration and visualization of water-level and weather-station information. The larger original project contains backend data services, including connections to PEGELONLINE and German Weather Service (DWD) data, as well as file import/export logic. Those backend components are **not included** in this portfolio excerpt.

## My contribution

My main responsibility was **frontend development** within the team, focusing on the user interface for environmental station data. The excerpts show WPF windows, station detail and editing views, and the integration of a Leaflet-based map through WebView2. Other parts of the application were developed collaboratively.

## Technologies used in these excerpts

- **C# / .NET / WPF** — desktop application user interface
- **XAML** — UI layout
- **WebView2, HTML, JavaScript, Leaflet** — embedded interactive map, marker interactions, and communication between JavaScript and C#
- **LiveCharts.Wpf** — charts referenced by the station-detail view

## Files

- `frontend/View/MapWindow.xaml` and `.xaml.cs` — main map view and its C# event-handling code
- `frontend/Assets/Assetsmap.html` — Leaflet map and JavaScript integration
- `frontend/View/DetailWindow.xaml` and `.xaml.cs` — station details and measurement visualizations
- `frontend/View/AddStationWindow.xaml` and `.xaml.cs` — station form
- `frontend/View/LoadingWindow.xaml` and `.xaml.cs` — loading UI
- `frontend/View/MapMessage.cs` — message model for map events

## Important limitations

**This is a non-runnable portfolio excerpt, not a complete application or deployable release.** It intentionally excludes backend dependencies, third-party image/icon assets, original team documents, and local data. Some XAML references to omitted images remain, and the included source depends on types from the omitted backend. It is intended for code review and illustration only; it has not been built or tested as a standalone project.

The embedded map loads Leaflet and map tiles from third-party services. The original source includes direct interpolation of station names into HTML popups; production use would require proper escaping/sanitization, additional input validation, and review of external service attribution and usage terms.

The repository preserves portions of the original project code, including its comments and structure. It should not be taken as evidence that every included line was authored by me alone.

## Data and map services in original project

- [PEGELONLINE (WSV)](https://www.pegelonline.wsv.de/)
- [Deutscher Wetterdienst Open Data](https://opendata.dwd.de/)
- [Leaflet](https://leafletjs.com/)
- [OpenStreetMap](https://www.openstreetmap.org/)

## Publication

Published as a university project excerpt with team permission. No license is granted for reuse of the project's original source code beyond what applicable law permits. Third-party dependencies and map content retain their respective licenses and attribution requirements.
