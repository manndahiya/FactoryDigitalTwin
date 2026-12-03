# FactoryDigitalTwin

A Unity 6 LTS application for exploring a 3D factory, inspecting its interior and virtual CCTV viewpoints, and viewing current outdoor weather.

## Setup and run

1. Clone or download this repository. In Unity Hub, add the project folder containing `Assets`, `Packages`, and `ProjectSettings`.
2. Open the project with the Unity 6.3 LTS version listed in `ProjectSettings/ProjectVersion.txt`. Allow Unity to import the assets and restore the project's packages, including the Universal Render Pipeline (URP).
3. Open the **Factory** scene from the Project window and press **Play**.
4. The overview requests weather for the city configured on the **WeatherController** component. The default is **Vadodara, India**. The weather lookup requires an internet connection.

## Build and run in a browser

1. Install **Web Build Support** for the project's Unity editor version through Unity Hub.
2. In Unity, open **File → Build Profiles**, add or select the **Web** profile, and make it active. Confirm that the **Factory** scene is included in the effective scene list.
3. Select **Build And Run** and choose an output folder. Unity serves the build locally and opens it in your browser.
4. In the browser, choose **Interior**, then select a CCTV camera. The viewpoint changes and the page shows the selected camera ID in a status badge.

[Unity 6.3 Build Profiles documentation](https://docs.unity.com/en-us/engine/6000.3/manual/building-and-publishing/build-settings/create-build-profile)

## Implementation approach

- **Factory views.** The app starts with an exterior overview of the supplied model. The Home panel shows a facility tooltip, sample footfall and occupancy, and real-time weather data. The Interior view lifts the roof, reveals the floor, and shows the facility panel.
- **Roof and camera transitions.** `FactoryViewController` samples the same Timeline forward to open the roof and backward to close it. Camera motion has its own progress, so changing interior viewpoints keeps the roof open. Returning Home moves the camera back to the exterior shot.
- **Zone inspection.** Selecting **Assembly** focuses the Main Camera on a saved viewpoint and opens the zone panel. The current zone panel shows its title. Occupancy controls, peak hours, and trend charts are pending.
- **CCTV integration.** Each `ZoneCameraAngle` defines a position, pitch, yaw, and camera ID. In a Web build, `CameraFeed.jslib` dispatches `ON_CameraFeed_CLICK` on the player page with the ID in `event.detail.cameraId`. The page badge confirms receipt. The same ID can be mapped to a live stream once stream URLs are available.
- **Weather.** `WeatherController` uses `UnityWebRequest` to resolve the configured city through Open-Meteo geocoding. It then fetches outdoor temperature, humidity, and weather condition on startup and refreshes them every 15 minutes. If a refresh fails, the UI retains and labels the last available reading.

Weather data from [Open-Meteo](https://open-meteo.com/).
