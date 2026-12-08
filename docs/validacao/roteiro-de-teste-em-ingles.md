# Test script for outside testers (English)

Thank you for testing SunshineHelper. It is a **pre-release**: things may break. Please report what you see, good or bad.
Setup steps: [preview-como-usar.md](../preview-como-usar.md) (Portuguese; it also ships in the zip as `LEIA-ME.md`).

## Before you start

- Windows 11 PC with the official Sunshine, Playnite and RTSS (recommended), plus any official Moonlight client.
- Note your **device** (model), **client** (Moonlight app and version), **network** (Wi-Fi 5 GHz or cable) and the game.

## Steps (about 20 minutes)

1. Install the test version and open the app. Did the setup take under 15 minutes? Did you need to edit any file?
2. Connect from your device. Did the PC switch to the profile for that device (resolution, HDR, FPS cap)?
3. Open the overlay (L3 + R3). Try **Restore now**, then **Windows**.
4. Close the game with the controller. This combo is **off by default**: first turn it on in the app's **Controller** screen. Then hold Select + Y for 5 s (the game is asked to close); hold it again within 15 s to end the game. Did it close? Did the PC come back as before?
5. End the stream. Is the PC back to its previous state (resolution, HDR, monitor, audio)?
6. Did you have to walk to the PC to fix anything? What?

## What to send

Open an issue with the **Test report** template (device, client, network, result) and attach the diagnostic package if
something failed (the app can generate it; it hides keys, IPs and your Windows user name).
