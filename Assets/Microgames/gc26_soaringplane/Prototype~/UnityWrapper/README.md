# Soaring Plane: Unity wrapper (Android APK and Windows EXE)

This is the source for a small Unity 6000.5.6f1 project that packs `soaring-plane.html` into native builds. See the TDD for the details.

## Build steps
1. Copy this folder somewhere outside the GC26 project.
2. Put `../soaring-plane.html` into `Assets/StreamingAssets/`.
3. Open the project in Unity Hub.
4. Build from the menu with **Soaring Plane → Build Android APK** or **Soaring Plane → Build Windows EXE**.

You can also build from the command line:

    unity build . --target Android --execute-method GC26.SoaringPlane.Editor.SoaringBuild.Android
    unity build . --target StandaloneWindows64 --execute-method GC26.SoaringPlane.Editor.SoaringBuild.Windows

The builds go to `../Builds/`. They are not stored in git.
