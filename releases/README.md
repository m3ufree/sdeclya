# Steklyannoye Winter map release

`Steklyannoye-Winter-Unity.zip` is a complete Unity project for the **Стеклянное зимой** map.

## Build the playable map ZIP

The playable Android/iOS map ZIP must be built with the official FozerGames Map Tools in **Unity 6000.0.84f1**. The sandbox does not have an activated Unity Editor license, so this archive contains the ready-to-open Unity project rather than a prebuilt game map bundle.

1. Extract the archive and open the extracted folder in Unity Hub.
2. Install Unity **6000.0.84f1** with Android and/or iOS Build Support.
3. Open `Assets/Steklyannoye - Winter Map/Steklyannoye - Scene.unity`.
4. If needed, choose **Steklyannoye → Setup Scene** to place the FBX under `static_parent`.
5. Open **Map Tools → Map Tools Window**, select **Steklyannoye Winter**, and click **Build for Android** or **Build for iOS**.
6. Copy the resulting ZIP from `MapsBuilds` to your device and install it in the game through **Maps → Additionally → Select zip**.

The project includes the CC0 winter village models, their license, the Blender source, materials, textures, preview image, spawn/respawn points, and map boundaries.
