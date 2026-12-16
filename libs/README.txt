To build the mod, copy these files into this folder. They belong to others and are not in the repository.

From a game with the Fan-Made Patch, <game>\Build\WL2_Data\Managed:
  Assembly-CSharp.dll (the one the patch puts there, not the game's own)
  Assembly-CSharp-firstpass.dll
  UnityEngine.dll

From MelonLoader 0.5.7, <game>\Build\MelonLoader:
  MelonLoader.dll
  0Harmony.dll

Then, in the folder above this one: dotnet build Wasteland2AccessibilityMod.csproj -c Release
