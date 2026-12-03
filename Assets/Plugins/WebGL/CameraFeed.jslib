// Register the browser function called by FactoryViewController in a Unity Web build.
mergeInto(LibraryManager.library, {
    NotifyCameraFeedClick: function (cameraIdPointer) {
        // C# passes a pointer to a UTF-8 string in WebAssembly memory.
        // Decode it before using the camera ID in the browser.
        var cameraId = UTF8ToString(cameraIdPointer);
        var badge = document.getElementById("cctv-selection-status");

        // Create the status badge on the first selection. Reuse it on later
        // clicks so only one element and one event listener are created.
        if (!badge) {
            badge = document.createElement("div");
            badge.id = "cctv-selection-status";

            // Make status updates available to assistive technology.
            badge.setAttribute("role", "status");

            // Place the badge over the player without intercepting clicks.
            badge.style.cssText =
                "position:fixed;top:16px;left:16px;z-index:1000;" +
                "padding:8px 12px;border-radius:6px;background:#17222E;" +
                "color:#F2F6FA;font:14px system-ui,sans-serif;pointer-events:none;";

            document.body.appendChild(badge);

            // Update the visible badge from the same event the host page receives.
            // Register the listener before dispatching so it catches the first click.
            window.addEventListener("ON_CameraFeed_CLICK", function (event) {
                badge.textContent = "CCTV selected · " + event.detail.cameraId;
            });
        }

        // Publish the camera ID in detail.cameraId on every selection.
        // The host page can use this ID to look up the corresponding stream URL.
        window.dispatchEvent(new CustomEvent("ON_CameraFeed_CLICK", {
            detail: { cameraId: cameraId }
        }));
    }
});