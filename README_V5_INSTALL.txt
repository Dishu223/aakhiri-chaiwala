Aakhiri Chai — v5 Reviewed Package
==================================
Includes:
1. Movement Freeze Fix:
   - Assets/_Game/Scripts/EngineTech/ChaiEngineTechBootstrap.cs
   - Assets/_Game/Scripts/Editor/EngineTech/ChaiTechStackSceneUpgrader.cs
2. Separate Isolated 3D Cart View Menu Panel ([F9] or Top-Right Button):
   - Assets/_Game/Scripts/UI/Thela3DPreviewStudio.cs
   - Assets/_Game/Scripts/UI/Cart3DViewPanel.cs
3. 20 Unique Stylized 3D Character Models (.obj + .mtl) & Unity Prefab Builder:
   - Assets/_Game/Art/Characters20/Char_01_CollegeStudent.obj .. Char_20_NightWatchman.obj (+ .mtl)
   - Assets/_Game/Scripts/AI/UniqueCustomerRosterBuilder.cs

Install Steps:
1. Extract Assets/ into your Unity project root (overwrite existing files when prompted).
2. In Unity Editor top menu:
   - Run `Chai Thela -> Fix Ground & Restore Player Movement` (strips any accidental static flags on Player/NPCs and disables any enclosing ground BoxCollider), then Save Scene (Ctrl+S).
   - Run `Chai Thela -> Build 20 Unique Character Prefabs` (builds all 20 URP-ready prefabs under Assets/_Game/Resources/Characters20/).
3. Hit Play:
   - Walk freely with WASD (no fall-through, no movement freeze).
   - Click "3D Cart View [F9]" in the top-right corner (or press F9) to open the dedicated, isolated 3D Cart Studio panel.
