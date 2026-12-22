# BORROWED BODY — Production Asset Sourcing & Replacement Plan

> **Purpose:** Document reputable, license-verified production asset candidates to eventually replace the Maintenance Wing's swappable `Visuals` hierarchies without rewriting any gameplay, physics, or puzzle code.  
> **Rule:** Never download or drop unvetted assets blindly into the prototype. Prioritize coherent environment kits and CC0 PBR texture families matching `BorrowedBodyPalette.cs`.

---

## 1. Prototype-to-Production Prefab Swap Strategy

Every prefab in `Assets/BorrowedBody/Prefabs/Environment/` and `Assets/BorrowedBody/Prefabs/Puzzles/` separates gameplay from visuals:

```text
Env_Workbench.prefab
├── Root (Layer, BoxCollider, SurfaceTag, Rigidbody/ResettableProp if dynamic)
└── Visuals  <-- Replace ONLY this child hierarchy with the production FBX/Prefab
```

| Prototype Prefab | Root Logic / Collider Kept | Target Production Replacement |
|---|---|---|
| `Env_Workbench.prefab` | `Walkable`, `BoxCollider (2.4 × 0.9 × 0.95)`, `SurfaceType.Wood` | Modular workbench + vise + hand tools kit |
| `Env_StorageRack.prefab` | `Walkable`, `BoxCollider (2.8 × 2.8 × 0.72)`, `SurfaceType.Metal` | Poly Haven Steel Frame Shelves + cartons |
| `Env_ToolCabinet.prefab` | `Walkable`, `BoxCollider (1.15 × 1.12 × 0.62)`, `SurfaceType.Metal` | Poly Haven Metal Tool Chest / Tool Cart |
| `Env_ElectricalPanel.prefab` | `Walkable`, `BoxCollider (1.35 × 1.85 × 0.42)`, `SurfaceType.Metal` | Industrial breaker enclosure pack mesh |
| `Env_BoilerUnit.prefab` | `Walkable`, `BoxCollider (1.6 × 3.0 × 1.6)`, `SurfaceType.Metal` | Modular basement boiler / tank prop |
| `Env_OverheadFluorescent.prefab` | `Default` (no collider) | Industrial suspended fluorescent fixture |
| `Env_OilDrum.prefab` | `Walkable`, `BoxCollider (0.66 × 0.96 × 0.66)`, `SurfaceType.Metal` | Industrial Props Vol. 1 Barrel |
| `Env_LockerBank.prefab` | `Walkable`, `BoxCollider (1.92 × 2.0 × 0.56)`, `SurfaceType.Metal` | Industrial Props Vol. 1 Locker |
| `Env_MopBucket.prefab` | `Default` (no collider) | Janitor/cleaning supply prop |
| `Env_Noticeboard.prefab` | `Default` (no collider) | Cork noticeboard + pinned notes |
| `Env_WallClock.prefab` | `Default` (no collider) | Vintage utility wall clock |
| `Env_ToolboxProp.prefab` | `DynamicProp`, `Rigidbody (4 kg)`, `ContinuousDynamic`, `ResettableProp` | Poly Haven Metal Toolbox |
| `Puz_MainFuseCartridge.prefab` | `DynamicProp`, `Rigidbody (1 kg)`, `ContinuousDynamic`, `ResettableProp ("main_fuse")` | Custom high-contrast ceramic/brass power fuse |
| `Env_LobbyReceptionDesk.prefab` | `Walkable`, `BoxCollider`, `SurfaceType.Wood` | Vintage municipal reception desk |
| `Env_LobbyMailCubbies.prefab` | `Walkable`, `BoxCollider`, `SurfaceType.Wood` | Brass apartment pigeonhole mailbox unit |
| `Env_LobbyBench.prefab` | `Walkable`, `BoxCollider`, `SurfaceType.Wood` | Turned-wood lobby waiting bench |
| `Env_LobbyElevatorFacade.prefab` | `Walkable`, `BoxCollider`, `SurfaceType.Metal` | Period cage/brass elevator portal frame |
| `Env_LobbyParlorPalm.prefab` | `Default` (no collider) | Potted dusty lobby parlor palm |
| `Env_LobbyMovingStack.prefab` | `Walkable`, `BoxCollider`, `SurfaceType.Wood` | Stacked moving crates / archive cartons |
| `Env_LobbyDoorStopper.prefab` | `DynamicProp`, `SimpleBreakableStopper` | Breakable wooden door wedge stopper (`Prefabs/Puzzles/`) |
| `Electromagnet.prefab` | `DynamicProp`, `PossessableObject`, `MagnetController`, `Rigidbody` | Industrial horseshoe/coil electromagnet body |
| `UtilityTrolley.prefab` | `DynamicProp`, `PossessableObject`, `TrolleyController`, `Rigidbody` | Wheeled brass/steel service utility trolley |

> **Milestone F Audit Note:** All prototype prefabs preserve strict `Root/Visuals` separation so future production FBX swaps require zero gameplay/physics rewrites. Zero unvetted external marketplace assets were imported into the repository.

---

## 2. Production Asset Inventory (7 Categories)

| Category | Asset Name | Source URL | License | Commercial Use | Attribution | Target Poly / LOD | Tex Res | URP Ready | Conversion / Cleanup Notes | Priority |
|---|---|---|---|---|---|---|---|---|---|---|
| **Environment architecture** | Underground - Modular Abandoned Basement & Bunker Environment URP (Ilumisoft) | https://assetstore.unity.com/ (search: *Underground Modular Abandoned Basement Bunker Ilumisoft*) | Standard Unity Asset Store EULA | Yes | No | Modular walls/doors/arches w/ LODs | 1K–2K | Yes (Native URP) | Check scale against 0.4–0.6 m wall thickness & `ThinBarrier` cage slits | **High** |
| **Environment architecture** | The Sewerage - Underground Sewer Tunnels & Corridors URP (Ilumisoft) | https://assetstore.unity.com/ (search: *The Sewerage Underground Sewer Tunnels Ilumisoft*) | Standard Unity Asset Store EULA | Yes | No | Modular corridor & pipe trim | 1K–2K | Yes (Native URP) | Reuse pipe/vent trim modules to unify Utility Corridor with Workshop | **High** |
| **Environment architecture** | AmbientCG Concrete, Plaster, Metal & Tiles PBR Library | https://ambientcg.com/ (categories: Concrete, Metal, Painted Plaster, Wood, Tiles) | CC0 1.0 Public Domain | Yes | No | Texture sets (N/A) | 2K (downscale from 4K for M1) | Convert MaskMap | Pack AO/Metallic/Smoothness into URP Lit MaskMap; invert Roughness → Smoothness | **High** |
| **Furniture** | Poly Haven *Steel Frame Shelves* | https://polyhaven.com/models (category: Furniture / Storage) | CC0 1.0 Public Domain | Yes | No | Verify LOD1/LOD2 before import | 2K | Material setup | Import glTF/FBX, assign URP Lit, tint albedo lightly toward `BorrowedBodyPalette` | **High** |
| **Furniture** | Poly Haven *Metal Tool Chest* & *Tool Cart* | https://polyhaven.com/models (category: Tools & Equipment) | CC0 1.0 Public Domain | Yes | No | Verify drawer mesh separation | 2K | Material setup | Keep single root `BoxCollider`; strip heavy sub-mesh colliders | **High** |
| **Functional props** | Poly Haven *Metal Toolbox* | https://polyhaven.com/models (category: Tools & Equipment) | CC0 1.0 Public Domain | Yes | No | Decimate to ≤3k tris for dynamic physics | 1K–2K | Material setup | Replace `Visuals` on `Env_ToolboxProp.prefab`; preserve `4 kg` mass & `ContinuousDynamic` | **High** |
| **Functional props** | Industrial Props Pack Vol. 1 - Barrels, Locker, Shelf, Box & Pallet (Ilumisoft) | https://assetstore.unity.com/ (search: *Industrial Props Pack Vol. 1 Ilumisoft*) | Standard Unity Asset Store EULA | Yes | No | Game-ready modular set | 1K–2K | Check URP upgrade | Same publisher as Underground Basement kit ensures cohesive art direction | **High** |
| **Functional props** | Industrial Underground Props Pack (Abandoned World) | https://assetstore.unity.com/ (search: *Industrial Underground Props Pack Abandoned World*) | Standard Unity Asset Store EULA | Yes | No | Game-ready industrial props | 2K | Verify URP shaders | Confirm no HDRP-only shaders; verify licensing per pack page before purchase | **Medium** |
| **Small filler props** | Industrial Props Pack URP (hongfour4) & Poly Haven Tools (wrenches, drill press) | https://polyhaven.com/models | CC0 / Asset Store EULA | Yes | No (verify per pack) | ≤1k–2k tris per prop | 1K | Yes / Material setup | Merge static desktop clutter meshes or GPU-instance to protect M1 draw calls | **Medium** |
| **Lighting** | Practical fixtures (suspended fluorescent, cage sconces, emergency bulkheads) | Included in Ilumisoft Basement kit / Poly Haven Lighting | EULA / CC0 | Yes | No | ≤1.5k tris | 1K | Material setup | Keep `LightShadows.None` on secondary practical point lights; use emissive bulbs + baked GI | **High** |
| **Environmental details** | Exposed pipes, HVAC ducts, conduits, breaker labels, hazard stencils | Modular pipe/duct kit + URP Decal Projectors | EULA / CC0 | Yes | No | Modular trim | 1K–2K | Yes | Never block `ThinBarrier` slits or `UVReveal_ArchivePlaque` line-of-sight rays | **Medium** |
| **Decorative details** | Wall posters, blueprint decals, potted dusty foliage, newspapers | AmbientCG decals / Poly Haven props | CC0 | Yes | No | Low poly / quads | 1K | Material setup | Keep purely non-colliding (`Collider` stripped); preserve palette discipline | **Low** |

---

## 3. Apple M1 (16 GB) Asset Import Guardrails
- **Max texture resolution:** `2K` for hero architecture/surfaces, `1K` for small filler props (`ASTC` / compressed on macOS builds).
- **Dynamic physics meshes:** Never use non-convex `MeshCollider` on dynamic `Rigidbody` objects; keep primitive `BoxCollider`s on prefab roots.
- **Shader consistency:** Convert all imported PBR textures to **URP Lit** (or shared project master material) so no Built-in `Standard` or HDRP shaders enter the build.
- **AI-generated assets:** Do not import raw AI meshes with distorted topology, inconsistent texel density, or broken UVs.
