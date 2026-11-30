# PriceHawk for Unity

PriceHawk is a student-focused price tracker, alert system, and Amazon spend analytics prototype built with responsive Unity UI. It implements 4 interactive screens—**Dashboard**, **Product View**, **Price Alerts**, and **Spend Lens**—with local persistence via `PlayerPrefs`.

## Open and run

1. Install Unity 2022.3 LTS or newer (tested on Unity 6000.4) with the modules for your target platform (including WebGL, Android, iOS, or Desktop).
2. In Unity Hub, choose **Add project from disk** and select this `pricehawk-unity` folder.
3. Wait for Unity Package Manager to resolve `com.unity.ugui`.
4. Unity automatically creates `Assets/Scenes/PriceHawk.unity` and adds it to the build scene list. Press **Play**. The app creates its canvas and `EventSystem` automatically at startup, so the scene does not need other objects.
5. To make a build, select WebGL, Android, iOS, or another target in **File → Build Settings**, then choose **Build**. The startup scene is registered automatically.

## Features

- **Dashboard**: Overview of total savings, active alerts, today's price drops, and monthly Amazon spend at a glance, plus search, category/drop filters, and market simulation.
- **Product View**: Selectable iPhone & tech models, price history chart (`1M` / `3M` / `6M` / `1Y`), all-time low & all-time high stats, and live store comparison across **Amazon**, **Flipkart**, **Croma**, and **Apple**.
- **Price Alerts**: Select a product model, set target price with quick presets (`-5%` to `-20%`), enter notification email, and receive instant in-app email alert notifications the moment a simulated price drop hits your target.
- **Spend Lens**: Track Amazon spending by category, monitor student budget progress (default ₹15,000 limit), review/log recent orders, and view the 6-month spend chart.
- Local persistence of prices, alerts, notifications, email, and spend orders in `PlayerPrefs`.

## Project files

- `Assets/Scripts/PriceHawkModels.cs` – data models (`Product`, `PriceAlert`, `AlertNotification`, `SpendOrder`, `SaveData`), theme palette, and default student data.
- `Assets/Scripts/PriceHawkApp.cs` – app bootstrap, navigation shell, price simulation, alert matching, and `PlayerPrefs` persistence.
- `Assets/Scripts/PriceHawkPages.cs` – UI rendering for **Dashboard**, **Product View**, **Price Alerts**, and **Spend Lens**, plus the price history chart.
- `Assets/Scripts/PriceHawkUI.cs` – reusable Unity UI primitives, rounded sprites, cards, inputs, badges, and progress bars.
- `Assets/Editor/PriceHawkProjectSetup.cs` – creates and registers the startup scene when opened in the Unity Editor.
- `Packages/manifest.json` – Unity UI package dependency.
- `ProjectSettings/ProjectVersion.txt` – Unity Editor version used for this project.
