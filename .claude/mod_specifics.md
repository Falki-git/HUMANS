# Mod specifics — Kerbalkind (port of H.U.M.A.N.S.)

The mod currently under development in this repo. Read this before doing feature work.
It is intentionally mod-specific; `CLAUDE.md` stays mod-agnostic.

---

## 1. What this mod is

**Kerbalkind** is a Redux port of the legacy KSP2 mod **H.U.M.A.N.S.** ("*Hue Utility for
Mimicking Authentic Natural Skin*", by **Falki**). It turns the game's randomly-generated
kerbal roster into a themed, customizable crew: real human names, nationalities and flags,
per-culture skin-tone distributions, hair colours/styles, and custom agency suit colours —
all persisted per campaign, with an in-game editor for tweaking each kerbal.

**The rename (H.U.M.A.N.S. → Kerbalkind) is deliberate.** Players react badly to a mod they
read as "human-colored skin for kerbals," but the mod does far more than skin colour, and
**human-colored skin is optional** (there is a built-in "Kerbalkind" culture that keeps the
stock green look while still giving names/nations/customization). Renaming to *Kerbalkind*
broadens the appeal and reflects what the mod actually is: a kerbal identity & appearance
overhaul. Interpret every legacy "Humans"/"human" identifier as a candidate for renaming to
Kerbalkind/kerbal-neutral wording during the port (see §7).

### Player-facing features
- **Culture selection at campaign start** — first time you enter the KSC in a new campaign, a
  window prompts you to pick a *culture* (e.g. American, European, Chinese, Russian, or the
  stock-preserving **Kerbalkind** culture). The choice seeds how the whole roster is generated.
- **Humanization of the roster** — each kerbal gets a nationality (weighted by culture), a
  real first/last name from that nation, a skin tone (weighted by culture), a hair colour, and
  a rewritten biography with the new name substituted in. Picking the **Kerbalkind** culture
  keeps kerbals green and their kerbal names, but still applies the identity/UI layer.
- **Nation flags & agency suit colours** — every nation has a flag; cultures define default
  suit base/accent colours applied to the kerbal's suit.
- **Per-kerbal editor GUI** — a main window (AppBar KSC button, or `Ctrl+H`) lets you page
  through kerbals and edit name, nation, skin colour, hair colour, hair style, and suit
  base/accent colours, with a live portrait preview and biography tab.
- **Persistence** — all customization is saved per campaign and re-applied on load; newly
  recruited kerbals are humanized automatically.
- **Debug overlay** — `Ctrl+Alt+H` toggles an IMGUI debug window (legacy dev tool).

---

## 2. Where it lives in this repo

The ThunderKit scaffold for the mod already exists (mostly stock template placeholders):

| Path | Notes |
|------|-------|
| `Assets/Kerbalkind/Code/KerbalkindPlugin.cs` | Entry point. **Ported** — extends `MonoBehaviourMod` (see §8), registers the KSC AppBar button, patches Harmony, inits `Manager`, pre-warms `Uxmls`, and handles the `Ctrl+H` hotkey. |
| `Assets/Kerbalkind/Code/**` | **Ported** — all 26 legacy source files under `Models/`, `Managers/`, `Presets/`, `UI/`, `Utilities/` (namespace `Kerbalkind`; see §10 for status). |
| `Assets/Kerbalkind/Code/Kerbalkind.asmdef` | asmdef `name`/`rootNamespace` = `Kerbalkind`; references the full game + Redux/SpaceWarp2/UitkForKsp2 assembly set. |
| `Assets/Kerbalkind/swinfo.asset` | **Ported** — `name: Kerbalkind`, `author: Falki`, `version 1.1.0`, deps on `SpaceWarp2 >= 2.0.0` and `UitkForKsp2` (dep id/min **to be verified**, see §10). |
| `Assets/Kerbalkind/Copied/data/*.json`, `Copied/images/**` | **Staged** — 12 JSON presets + icon/flags/culture pictures copied from the legacy build, loaded at runtime by file path (see §6, §8). |
| `Assets/Kerbalkind/UI/kerbalkind.uxml` / `.uss` / `culture_select.uxml` / `Images/*.png` | **Ported** — the real final UI source (recovered from a separate local Unity project, not the legacy repo; see §10). Element/class names match the controllers. Still needs editor import + addressable addresses assigned (see §10). |
| `Assets/Kerbalkind/Copied/localizations/`, `Copied/Patches/` | Ship-verbatim folders (empty). `Patches/` is for PatchManager Lua if any game-content patching is needed; the data-driven JSON presets (see §6) also need a shipping location decided here. |
| `Assets/Kerbalkind/Definitions/{Parts,Experiments,Missions}/` | Unused by this mod (it adds no parts/experiments/missions). |
| `Assets/Kerbalkind/Pipelines/` | Standard ThunderKit "Build for Editor / Player", "Deploy to Zip" pipelines. |

**Legacy source to port from:** `E:\GitHub\KSP2\HUMANS` — real source under `src/HUMANS/`
(namespace `Humans`, GUID `com.github.falki.humans`). Built artifacts and JSON/image assets
are under `dist/Release/BepInEx/plugins/Humans/` (`data/`, `assets/images/`, asset bundles).
The UITK sources are `src/MyUnityProject/Assets/HUMANS/HUMANS.uxml` + `HUMANS.uss`.

---

## 3. Legacy architecture (what you're porting)

Small, self-contained mod (~25 source files). The pieces:

- **`HumansPlugin`** (`BaseSpaceWarpPlugin`) — lifecycle entry. `OnInitialized` patches Harmony,
  registers the KSC AppBar button, and calls `Manager.Instance.Initialize()`. Its `Update()`
  handles the `Ctrl+H` / `Ctrl+Alt+H` hotkeys and drives `Manager.Update()`; `OnGUI()` draws
  the IMGUI debug window.
- **`Manager`** (singleton) — orchestrator. Owns `List<CampaignParameters> Campaigns`, tracks
  the loaded campaign, reacts to game messages, and runs the humanization flow
  (`OnCultureSelected` → build a `Human` per kerbal → `ApplyAllAtributes` → take portraits →
  save).
- **`MessageListener`** (singleton) — subscribes to `KSCLoadedMessage`,
  `GameStateChangedMessage`, `GameLoadFinishedMessage`, `KerbalAddedToRoster` (delayed 1 s after
  init) and forwards to `Manager`. Re-subscribes on returning to `MainMenu`.
- **Models** — `Human` (the central per-kerbal record; ~30 `[JsonProperty]` fields + the
  `Initialize*/ApplyAllAttributes/Rename/ChangeSuit*` logic), `CampaignParameters` (per-save
  container: session GUID, selected culture, `List<Human>`, init flag), `Culture` (weighted
  nationality & skin-type tables, suit colours, biographies), `Nation` (flag + name lists),
  `SkinColor`/`HairColor`/`Head`/`Enums`.
- **`HumanAttributes.cs`** — a `HumanAttribute<T>` wrapper plus ~28 subclasses (`NAME`,
  `SURNAME`, `SKINCOLOR`, `HAIRCOLOR`, `HEAD`, `EYES`, `TEAMCOLOR1/2`, `BODY`, `FACEDETAIL`,
  `ORIGINTYPE`, `RAW_CUSTOM_NAME`, `STUPIDITY`/`BRAVERY`/… etc.). Each maps a game **variety
  attribute key** to a `VarietyPreloadInfo` and writes it via `kerbal.Attributes.SetAttribute`.
  Attributes flagged `IsOptional` (`HAIRSTYLE`, `HELMET`, `FACIALHAIR`, `FACEDECORATION`,
  `FACEDETAIL` — the slots whose range rule carries a `probabilityOfEmpty`) accept
  `Human.None` and clear the slot by writing the game's `EmptyOnPurpose` sentinel; the rest
  treat an empty value as "not supplied" and leave the kerbal alone.
- **Presets** — `HumanPresets` (loads `skin_color`, `hair_color`, `hair_style`, `body`, `head`,
  … JSON preset lists; provides weighted random pickers and prev/next cyclers used by the GUI),
  `CultureNationPresets` (loads `culture_presets.json` + `nation_presets.json`, attaches
  flag/picture textures, injects the built-in **Kerbalkind** culture/nation).
- **Utilities** — `KerbalUtility` (typed getters over `KerbalInfo.Attributes` + portrait
  taking via `KerbalRosterManager._portraitRenderer`), `Utility` (roster/session/agency
  accessors, `Campaigns.json` load/save, preset (de)serialization, UITK window centering).
- **UI** — `KscSceneController` (builds/destroys the two UITK windows), `MainGuiController`
  (the per-kerbal editor, tabs, live portrait), `CultureSelectController` (culture picker),
  custom controls `ListPresetControl` / `ColorChangeControl` / `CultureControl`, `Uxmls`
  (loads the `.uxml` VisualTreeAssets), `UI_DEBUG` (IMGUI dev window).

### The critical game hook (`Patches.cs`)
Harmony prefix+postfix on
**`KSP.Modding.Variety.Kerbal3DModel.BuildCharacterFromLoadedAttributes(Dictionary<string,KerbalVarietyAttributeRule>, Dictionary<string,VarietyPreloadInfo>)`**.
This runs every time a kerbal's 3D model is built. The prefix looks up the matching `Human`,
(re)applies its attributes if not yet applied, refreshes the portrait, and — to recolour the
suit — **temporarily overwrites agency index-0 base/accent colours** with the human's team
colours so the stock `GetBestInitialStartingColors` picks them up; the postfix restores the
original agency colours. This temporary-swap trick is the mod's cleverest/most fragile part —
preserve its ordering exactly.

> **Superseded in the Redux port — see §12.** The port targets *the player's own agency* rather
> than index 0, reverses the base/accent assignment to match the stock method's crossover, restores
> from a `[HarmonyFinalizer]` instead of a postfix, and — critically — the class needs a
> **class-level `[HarmonyPatch]`** or `PatchAll(Assembly)` skips it in silence.

Portrait regeneration is a recurring concern: the mod clears
`_portraitRenderer._modelsInUse` / `_waitingForModel` and calls `TakeKerbalPortrait` to force
the photobooth to re-render after attribute changes.

---

## 4. Legacy → Redux migration map

This is a **SpaceWarp 1.x / BepInEx** mod. Porting to the Redux stack
(ReduxLib → SpaceWarp2, see `CLAUDE.md`) means mechanical-but-pervasive swaps:

| Legacy (SW1/BepInEx) | Redux (SW2) |
|----------------------|-------------|
| `BaseSpaceWarpPlugin` + `[BepInPlugin]`/`[BepInDependency]` | Extend **`Redux.ExtraModTypes.KerbalMod`** (MonoBehaviour: keeps `Update()`, hotkeys, `OnGUI` debug). *Do not use the scaffold's `GeneralMod`.* Lifecycle hooks: `OnPreInitialized`/`OnInitialized`/`OnPostInitialized`. |
| `MyPluginInfo.PLUGIN_GUID/NAME/VERSION` generated consts | `SWMetadata` (guid/version) from `swinfo`. |
| `BepInEx.Logging.ManualLogSource` (`Logger.CreateLogSource`) | `ReduxLib.ReduxLib.GetLogger($"kerbalkind|{nameof(Class)}")` (see `CLAUDE.md` logging section). |
| `Harmony.CreateAndPatchAll(...)` | `CreateHarmonyAndPatchAll()` (0Harmony via SW2). |
| `SpaceWarp.API.Assets.AssetManager.GetAsset<T>` | SpaceWarp2 asset API (verify exact call). Used for flags, culture pictures, and the two UXML VisualTreeAssets. |
| `SpaceWarp.API.UI.Appbar.RegisterKSCAppButton` | SpaceWarp2.UI / `SpaceWarp2.Game` AppBar equivalent (verify). |
| `SpaceWarp.API.UI.Skins.ConsoleSkin` (IMGUI) | SW2 equivalent, or drop the IMGUI debug window. |
| `swinfo.json` in `plugin_template/` | `swinfo.asset` (emitted as `swinfo.json`). |
| Data & assets loaded from `Assembly.GetExecutingAssembly().Location + "/data"`; `Campaigns.json` written there | Redux mod layout differs — decide a shipping location (likely `Copied/`) for the JSON presets/images and a writable location for `Campaigns.json`. **Path resolution must change.** |
| `UitkForKsp2.API` (`Window.CreateFromUxml`, `ReferenceResolution`) | Still available (UitkForKsp2 is referenced) — should largely carry over. |

**Reflection note:** the mod reaches many **private/internal** game members —
`kerbal._kerbalAttributes._fullName`, `KerbalRosterManager._portraitRenderer`,
`_portraitRenderer._modelsInUse`/`_waitingForModel`, `KerbalRosterManager._kerbals`,
`AgencyManager…FindAgencyEntryByIndex(0)._colorBase`/`_colorAccent`. Per `CLAUDE.md`, the
publicizer is broken and **must not** be run, so these accesses need to go through
**reflection** in the port. Before writing patch/attribute code, verify the current
`Assembly-CSharp.dll` signatures with `ilspycmd -t` (types: `KSP.Modding.Variety.Kerbal3DModel`,
`VarietyPreloadInfo`, `KerbalVarietyAttributeRule`, `KSP.Sim.impl.KerbalInfo`,
`KerbalRosterManager`, `KerbalPhotoBooth`, `AgencyManager`) — the variety/attribute API is the
part most likely to have shifted between game versions.

---

## 5. Message/lifecycle timing (carry over carefully)

- Subscribe to messages ~1 s **after** init (legacy uses `Task.Delay(1000)`), and **re-subscribe
  when returning to `MainMenu`** — subscriptions don't survive the round trip. In Redux consider
  `PersistentSubscribe` instead of the delay+resubscribe hack.
- Show the culture picker on `KSCLoadedMessage` / entering `KerbalSpaceCenter` **only when the
  loaded campaign isn't yet initialized**; hide it when leaving KSC.
- Re-take portraits on `GameLoadFinishedMessage`.
- On `KerbalAddedToRoster`, register the new kerbal but **defer attribute init** — attributes
  don't exist yet at that message; they're applied later in the `Kerbal3DModel` patch.

---

## 6. Data & content assets

Data-driven via JSON preset files (legacy `dist/.../Humans/data/`):
`culture_presets.json`, `nation_presets.json`, `skin_color_presets.json`,
`hair_color_presets.json`, `hair_style_presets.json`, `body_presets.json`, `head_presets.json`,
`face_detail_presets.json`, `facial_hair_presets.json`, `eyes_presets.json`, `helmet_presets.json`,
`face_decoration_presets.json` (+ `Campaigns.json` is runtime save state, not shipped).

Every list except the colour ones holds **addressable asset keys**, which is what makes them
work: `Kerbal3DModel` resolves a variety value as `value.ToLowerInvariant() + ".prefab"`
(GameObject) or `+ ".png"` (Texture2D), so any shipped asset is usable whether or not the game
lists it in a category. The game's own catalogues — `KerbalVarietyGameObjectCategories.json`,
`KerbalVarietyRangeRules.json`, `KerbalAttributes_EVA.json`, `*_weighted_options` — live in
`KSP2_x64_Data/StreamingAssets/aa/StandaloneWindows64/kerbal_variety_text_assets_all.bundle`,
and the per-asset prefab names are readable straight off the `kerbal_variety_assets_*.bundle`
filenames in that same folder. Check both before adding or renaming a preset: a key with no
matching asset fails silently (nothing loads, nothing is logged).

**A shipped asset is not automatically a wearable one.** There are three attribute sets, and they
disagree about `BODY`: `KERBALATTRIBUTES_EVA` (what every roster kerbal and every portrait is
built with) and `KerbalAttributes_PictureDay` bind it to `KERBAL_SPACESUIT_OPTIONS`, a category
holding only `BODY_SPACESUIT_01`, while `KerbalAttributes_Colonist` (the jumpsuited KSC crowd)
binds it to `KERBAL_JUMPSUIT_OPTIONS`. `KERBAL_BODY_OPTIONS`, the rule over all six bodies, is
referenced by **no** attribute set. Putting a non-spacesuit body on an EVA model applies cleanly
and then throws a `NullReferenceException` out of `Kerbal3DModel` on `_modelsRoot.SetActive(...)`
once the attribute loop finishes — the object tagged `KerbalEVAModelsRoot` ships inside the
spacesuit body. Hence `body_presets.json` holds one entry and `Human.SanitizeBody` enforces it.
Before exposing any new preset in the UI, check which range rule the EVA set actually binds the
attribute to, not just which assets exist.

**HELMET is defaulted, not read back.** Its EVA range rule carries a `probabilityOfEmpty` and the
category holds a hardhat, so a stock roster comes out a mix of `HELM_SPACESUIT_01` / `NONE` /
`HAT_HARDHAT_01` (measured on two test campaigns: 6 helmets, 14 bare, 1 hardhat out of 21).
`Human.InitializeUniversalAttributes` therefore ignores `KerbalUtility.Helmet` and writes
`Human.DefaultHelmet` instead, so every kerbal is humanized wearing the spacesuit helmet; the
player takes it off deliberately via the Helmet cycler's `NONE`. Only the *initial* value is
forced — a stored `NONE` is a real choice and is re-applied unchanged on every model build, so a
campaign humanized before this change keeps whatever the dice gave it.
Cultures hold weighted nationality/skin-type tables + suit colours + biographies; skin/hair
colours are `Color32` + type/name (+ weight). Images: `assets/images/nation_flags/*.png`,
`assets/images/culture_pictures/*.png`, `icon.png`. UI: `HUMANS.uxml` + `HUMANS.uss`
(→ rename to Kerbalkind). These all need a decided home under `Assets/Kerbalkind/` and a
load-path that matches the Redux packaging (contrast legacy's assembly-relative `data/` path).

No parts, experiments, missions, or (currently) PatchManager Lua patches — the mod operates
purely through Harmony + the kerbal variety-attribute system, so `Definitions/` stays empty and
`Copied/Patches/` is only needed if future work touches game content.

---

## 7. Renaming checklist (H.U.M.A.N.S. → Kerbalkind)

When porting, rename pervasively — but keep the **variety-attribute keys** (`NAME`, `SKINCOLOR`,
`TEAMCOLOR1`, …) exactly as-is; those are the game's, not the mod's.
- Namespace `Humans` → `Kerbalkind`; `HumansPlugin` → `KerbalkindPlugin`; GUID
  `com.github.falki.humans` → the new `Kerbalkind` id; logger tags `Humans.*` → `kerbalkind|*`.
- Asset/UXML/USS filenames `humans.*` → `kerbalkind.*`; asset load paths updated to match.
- swinfo name/description → Kerbalkind (keep author Falki; note the former H.U.M.A.N.S. name in
  the description for discoverability).
- User-facing strings: replace "human/humanize" wording with kerbal-neutral / Kerbalkind wording
  where it's a label; the domain concept of "convert kerbal → themed identity" can stay, but the
  *marketing* framing should not lead with "human skin." The built-in **Kerbalkind** culture (the
  keep-it-green option) already exists in legacy code (`CultureNationPresets.KERBALCULTURE =
  "Kerbalkind"`) — keep and highlight it.
- Consider renaming the `Human` model class itself (e.g. `Kerbal`/`KerbalIdentity`) for
  consistency, though it's an internal name.

---

## 8. Verified API mapping (current assemblies, port in progress)

Confirmed by decompiling the shipped assemblies for the port:

- **Mod base:** there is **no `KerbalMod`** in the assemblies. Use
  `SpaceWarp2.API.Mods.MonoBehaviourMod` (MonoBehaviour → `Update`/`OnGUI`/hotkeys) or
  `GeneralMod` (plain). Both expose `SWLogger`/`SWConfiguration`/`SWMetadata` +
  `CreateHarmonyAndPatchAll()`. *(CLAUDE.md's `Redux.ExtraModTypes.KerbalMod` is inaccurate.)*
- **AppBar:** `SpaceWarp2.UI.API.Appbar.Appbar.RegisterKSCAppButton(string text, string id, Texture2D icon, Action func)` — same shape as legacy.
- **Logging:** `ReduxLib.ReduxLib.GetLogger(name)` → `ReduxLib.Logging.ILogger` (`LogInfo/LogError/LogWarning/LogDebug/...`).
- **Game types moved to `KSP.Game`:** `KerbalInfo` (was `KSP.Sim.impl`), `KerbalAttributes`,
  `VarietyPreloadInfo`, `Kerbal3DModel`, `KerbalPhotoBooth`, `KerbalRosterManager`,
  `KerbalVarietySystem`, `AgencyManager`, `AgencyEntry`. **Unchanged:** `KSP.Sim.KerbalType`,
  `KSP.Sim.impl.IGGuid`, all `KSP.Messages.*` (`KSCLoadedMessage`, `GameStateChangedMessage`,
  `GameLoadFinishedMessage`, `KerbalAddedToRoster`).
- **Harmony target unchanged:** `KSP.Game.Kerbal3DModel.BuildCharacterFromLoadedAttributes(Dictionary<string,KerbalVarietyAttributeRule>, Dictionary<string,VarietyPreloadInfo>)` (private) with public `ThisKerbalInfo`.
- **`VarietyPreloadInfo(object value, Type type, string attachToName)`** — unchanged ctor.
- **`KerbalAttributes` is a mutable `struct`** with `public Dictionary<string,VarietyPreloadInfo> Attributes`, `GetAttribute(key)→object`, both `SetAttribute<T>(key, object, attachNode)` **and** legacy `SetAttribute(key, VarietyPreloadInfo)`, `GetFullName()`, `FirstName`/`Surname`. `_fullName` and `KerbalInfo._kerbalAttributes` are **private** → reflection to write `_fullName`; and because it's a struct returned by property, prefer mutating the shared `Attributes` dict rather than reassigning the struct.
- **Suit colours:** `AgencyManager.FindAgencyEntryByIndex(int)→AgencyEntry`; `AgencyEntry` exposes **public `SetColorBase(Color)`/`SetColorAccent(Color)`** and `ColorBase`/`ColorAccent` getters (`_colorBase`/`_colorAccent` private). Prefer the public setters over the legacy private-field writes for the temporary-swap trick.
- **Reflection needed (private):** `KerbalRosterManager._kerbals` (`DictionaryValueList<IGGuid,KerbalInfo>`), `._portraitRenderer` (`KerbalPhotoBooth`); `KerbalPhotoBooth._modelsInUse`/`._waitingForModel`. Public: `KerbalRosterManager.GetAllKerbals()`, `VarietySystem`, `KerbalPhotoBooth.TakeKerbalPortrait(KerbalInfo)`.

**Port note:** internal class names (`Human`, `HumanPresets`, …) are kept as-is in the first
pass to limit churn; only the namespace becomes `Kerbalkind` and loggers become `kerbalkind|*`.
Player-facing strings/asset names get the Kerbalkind treatment. Class renames can follow later.

## 10. Port status (as of the initial port pass)

**All 26 legacy C# files are ported** to `Assets/Kerbalkind/Code/` (namespace `Kerbalkind`,
ReduxLib loggers, verified game APIs, reflection for private members). Metadata and shipped
data/images are in place. What remains is **editor-side work Claude can't do** (driving Unity)
plus a first in-game test:

- **UXML/USS reconstruction — RESOLVED.** The `HUMANS.uxml`/`HUMANS.uss` under
  `src/MyUnityProject/Assets/HUMANS/` (the legacy repo I originally ported from) turned out to
  be an **outdated prototype** — never matched the controllers, and `culture_select.uxml` never
  existed there at all (confirmed against 160 commits of git history on the legacy GitHub repo,
  fetched fresh). The **real, final UI source** was found in a separate local Unity project,
  `E:\GitHub\KSP2\My2022.3.5f1UnityProject\Assets\HUMANS\` — a UI-design-only project (just the
  three `Controls/*.cs` + `HUMANS.uxml`/`.uss` + `culture_select.uxml`, no plugin logic). Its
  element/class names match `MainGuiController`/`CultureSelectController`/the three custom
  controls exactly (`tab-1__button`, `tab-1__contents`, `biography`, `cust__firstname`, `nation`,
  `flag`, `body`, `close-button`, `list-preset__*`, `color-change__*`, `culture-control__*`).
  Background images it references (`background_blue_pixelated(.inverted).png`, `k2d2_cross.png`,
  `no_culture_image.png`) were copied to `Assets/Kerbalkind/UI/Images/`.
  **Ported into `Assets/Kerbalkind/UI/`:** `kerbalkind.uxml` (was `HUMANS.uxml`, rewritten to full
  layout), `kerbalkind.uss` (was `HUMANS.uss`, image `url()`s repointed to
  `/Assets/Kerbalkind/UI/Images/...`, mock `.portrait`/`.flag` background images dropped since
  those are runtime-set by `MainGuiController`), and a new `culture_select.uxml` (title rebranded
  to "WELCOME TO KERBALKIND !"). The three Controls `.cs` files were diffed against this source
  too: trivial-only differences (a BOM, parameter renames) except `CultureControl.cs`, where the
  **already-ported version (from the legacy repo) is newer** — it has a null-picture →
  `culture-control--empty` class fallback that this UI-only project's copy lacks — so no change
  was needed there. The `.culture-select__title`/`.culture-control__name` font still points at
  the `uitkforksp2.controls` package's `LEDCounter7 SDF` font asset by package-relative GUID,
  which should resolve identically since Kerbalkind references the same package.
- **Addressables for UXML — DONE.** Both UXMLs are entries in the
  `addressables_Kerbalkind_all` group at exactly the addresses `Uxmls` asks for
  (`Assets/Kerbalkind/UI/kerbalkind.uxml`, `Assets/Kerbalkind/UI/culture_select.uxml`).
  `Uxmls` loads them async via `GameManager.Instance.Assets.Load<VisualTreeAsset>`.
- **Verify `Copied/` shipping.** Confirm ThunderKit ships `Copied/data/*.json` and
  `Copied/images/**` verbatim next to the DLL so the file-path loaders (`Utility`, `HumanPresets`,
  `CultureNationPresets`, `ModAssets`) resolve. `Campaigns.json` is written to `<mod>/data/`.
- **Verify the `UitkForKsp2` swinfo dependency** id/min in `swinfo.asset` against the installed
  UitkForKsp2 (added with `min: '*'` to avoid a bad version gate).
- **Intentionally dropped:** the IMGUI debug window (`UI_DEBUG`, `Ctrl+Alt+H`) and the SW1
  `Skins.ConsoleSkin` dependency. Only the `Ctrl+H` main-window hotkey is kept. `UI_DEBUG` can
  be re-added later with a stock IMGUI skin if wanted.
- **Compiling for a quick check.** ThunderKit still builds in the Unity editor, but Unity's
  generated `Kerbalkind.csproj` compiles standalone and is the fast feedback loop for C# errors:
  `dotnet build Kerbalkind.csproj -v q -nologo 2>&1 | grep -E "error |warning CS|Build (succeeded|FAILED)"`.
  It does **not** cover the asmdef, addressables, or `Copied/` staging — only the editor pipeline
  does. Ask the user to run "Build for Editor" for a real, loadable build.

## 11. Unity 6.5 / KSP2 0.2.9.0 update (2026-08-08)

Redux moved to Unity `6000.5.0f1`, the `26w32b` SDK/UitkForKsp2, and KSP2 0.2.9.0. The template
scaffolding in this repo was already updated; what follows is the mod-source side of that update.
Reference mods for the same migration: `OrbitalSurveyRedux`, `SASExtendedRedux`.

- **asmdef.** The 0.2.9.0 package no longer ships `glTFast.dll` (+ its four companions),
  `System.Memory.dll` or `VInspector.dll`. Removed from `precompiledReferences` — Unity refuses to
  compile an asmdef with an unresolvable precompiled reference and fails *silently* (no
  `Kerbalkind.dll` in `Library/ScriptAssemblies`, no error). Kerbalkind does **not** need the
  `Unity.Entities`/`Unity.Collections` references SASExtended had to add: it holds no reference to
  an ECS-backed game type such as `KSP.Sim.impl.UniverseModel`.
- **UIDocument → PanelRenderer.** `Window.Create` now returns a `PanelRenderer`; no `UIDocument` is
  ever added to the window GameObject. `KscSceneController` was the only *compile* error
  (`Window.Create` → `UIDocument`, and `PanelRenderer.rootVisualElement` being internal); the two
  controllers' `GetComponent<UIDocument>()` compiled fine and would just have returned null at
  runtime. Root lookups now go through UitkForKsp2's `GetPanelRoot()` / `GetWindowRoot()`.
- **Panel-rebuild safety.** UI Toolkit can rebuild a panel's tree, releasing every cached element;
  touching a released element's style throws from inside `UnmanagedDataStore` rather than as a
  clean NRE. Both controllers now re-wire from `RegisterUIReloadCallback` (unregistered in
  `OnDisable`), and `MainGuiController.Update` is gated behind an `_isWired` flag.
- **Doubled controls (fixed after first in-game test).** The re-wire above initially built every
  window twice: `PanelRenderer.RegisterUIReloadCallback` invokes the callback *synchronously inside
  the registration call* when `rootVisualElement.panel != null`, which it already is once
  `Window.Create` has returned — so `OnEnable`'s subsequent `BuildWindow()` was a second pass.
  Tab 2 got two sets of the six preset/colour controls and the culture select got two rows of
  buttons; the authored UXML elements looked fine because `EventCallbackRegistry.RegisterCallback`
  dedupes by delegate. Fixed on two levels: `OnEnable` now only calls `BuildWindow()` when the
  registration didn't already trigger one (`_windowBuilt`), **and** the population is idempotent —
  `InitializeTab2` removes any existing `ListPresetControl`/`ColorChangeControl` by query (a plain
  `Clear()` would take the authored `cust__fullname` text fields with it), while
  `InitializeTab3` and `BuildCultureSelectButtons` `Clear()` their containers, which the UXML
  authors empty. The second level matters independently: a genuine reload re-runs the build, and
  `InitRootVisualElement` sets the pending flag when it clones the tree while
  `AddRootVisualElementToTree` fires it later, so a build can legitimately re-run over a tree a
  previous pass already populated.
- **Window centering.** The hand-rolled `Utility.CenterWindow` is gone, replaced by UitkForKsp2's
  `VisualElement.CenterByDefault()`. The old version used the now-obsolete
  `VisualElement.transform.position` and passed a *fresh lambda* to `UnregisterCallback`, so it
  never actually unregistered and re-centred on every geometry change.
- **Custom controls → `[UxmlElement]`.** `ListPresetControl`, `ColorChangeControl` and
  `CultureControl` dropped their deprecated `UxmlFactory`/`UxmlTraits` pairs.
  **This is only safe because none of them is instantiated from UXML** — both `.uxml` files
  contain nothing but `ui:`-prefixed tags, and the controls are `new`-ed in C# and added to the
  tree at runtime. A control that a bundled UXML instantiates *by tag* must keep the legacy form:
  Unity 6 serializes `[UxmlElement]` controls into the `VisualTreeAsset` as `UxmlSerializedData`,
  which the runtime cannot resolve for a late-loaded mod assembly (see
  `SASExtendedRedux/.claude/custom_uxml_controls.md` — that mod hit exactly this and had to build a
  dual-mode authoring switch around it). `ColorChangeControl.ColorValue` stays un-attributed:
  Unity 6 UXML has no converter for `Color32`.
- **swinfo.** `minKsp2Version` 0.2.8.3 → 0.2.9.0, matching the sibling mods.
- **Verified unchanged** against the 0.2.9.0 assemblies: `MonoBehaviourMod`,
  `Appbar.RegisterKSCAppButton`, `AssetProvider.Load`/`LoadByLabel`, `KerbalRosterManager`
  (`_kerbals`, `_portraitRenderer`, `GetAllKerbals`, `VarietySystem`), `KerbalPhotoBooth`
  (`_modelsInUse`, `_waitingForModel`, `TakeKerbalPortrait`), `KerbalAttributes` (still a struct;
  `_fullName` still private), `KerbalInfo.Portrait`, `Kerbal3DModel.BuildCharacterFromLoadedAttributes`
  + `ThisKerbalInfo`, `AgencyManager.TryGetMyAgencyEntry`, `AgencyEntry.SetColorBase/SetColorAccent`,
  and every `KSP.Messages` type the mod subscribes to. No reflection target moved.
- **Not applicable from the sibling mods' migrations:** ECS `TypeManager` part-module registration
  (no part modules), the PatchManager Lua Config-builder port (no Lua patches), the ECS
  resource-flow API (no resource flow), asset-bundle rebuilds (no bundles — images are raw PNGs
  from `Copied/`, UI is addressable), and the `swconsoleui` skin guard (the IMGUI debug window was
  dropped during the port).

### Still open after this pass
- ~~**Cosmetic:** `MainGuiController.InitializeTab2` names the hair-colour control
  `"skin-color__control"` (copy-paste from the line above).~~ **Fixed 2026-08-09** — now
  `"hair-color__control"`. It was inherited, not introduced by the port: the same pair of lines is
  in the legacy tree at `ed5b5acc:src/HUMANS/UI/MainGuiController.cs:116,120`. Inert while it
  lasted — those four control names appear only at their construction sites, with no `Q<>` lookup
  and no USS `#id` rule anywhere in the mod.
- **Log noise, not fixed:** `swinfo.asset` leaves `versionCheck` empty, which emits
  `"version_check": ""` and makes SpaceWarp2.VersionChecking log `Unable to check version for
  Kerbalkind due to error Malformed URL`. Harmless. Likewise `Copied/localizations/` is empty, so
  SpaceWarp logs `No localizations found`.

## 12. Harmony patches never applied — root cause of the "attributes don't stick" bugs (2026-08-08)

First in-game session after the Unity 6.5 port surfaced two symptoms the user reported as separate
bugs. Both were the **same** root cause: **`Patches` was never patched at all.** The whole class was
silently skipped — zero `[kerbalkind|Patches]` lines in a 73k-line `Player.log`, even though the
prefix opens with an unconditional `LogInfo`.

**Why.** `Patches` carried method-level `[HarmonyPatch]`/`[HarmonyPrefix]` attributes but **no
class-level `[HarmonyPatch]`**. SpaceWarp2's `GeneralMod.CreateHarmonyAndPatchAll()` is just
`new Harmony(guid).PatchAll(GetType().Assembly)`, and `Harmony.PatchAll(Assembly)` runs
`CreateClassProcessor(type).Patch()` over every type. The `PatchClassProcessor` **constructor**
does `HarmonyMethodExtensions.GetFromType(type)` and *returns early if the type itself has no
Harmony attribute*, leaving `containerAttributes` null; `Patch()` then returns `null` immediately.
Method-level attributes are never even enumerated. **Nothing is logged.**

The legacy plugin never hit this because it called `Harmony.CreateAndPatchAll(typeof(Patches))` —
an overload that doesn't exist in the Harmony the game now ships (`KSP2_x64_Data/Managed/0Harmony.dll`
has only `PatchAll()`, `PatchAll(Assembly)`, `PatchAllUncategorized(...)`). The port swapped in
`CreateHarmonyAndPatchAll()` without adding the class attribute, and the change is invisible at
compile time.

**Fix:** `[HarmonyPatch]` on the class. A bare, argument-less one is safe — the bulk-patch path in
`GetBulkMethods()` only triggers on `[HarmonyPatchAll]` or `[HarmonyTargetMethods]`.

### Why that single omission produced every reported symptom
- **"Changes don't persist through sessions."** `KSP.Game.SerializedKerbalAttributes` — the only
  thing the game writes to the save for a kerbal — holds just `CustomNameKey`, `FirstName`,
  `Surname`. Every appearance attribute (skin, hair, eyes, body, team colors, biography) is
  **not persisted by the game at all**; it exists only in the mod's `Campaigns.json` and has to be
  re-applied to each `KerbalInfo` on every model build. That re-application is the dead prefix's
  job, so after a reload kerbals reverted to stock. (`Campaigns.json` itself was fine throughout —
  verified 15 humans with correct names and colors on disk.)
- **"Different colored suits don't apply at all."** The agency color-swap trick lives entirely
  inside the same dead prefix.
- **The long-standing flight-scene bug — "kerbals don't carry their attributes into flight"**, the
  one this whole port was originally scoped *around* rather than at. Same cause, and in hindsight
  obviously so: the flight scene builds its IVA/EVA kerbals through the very same
  `Kerbal3DModel.BuildCharacterFromLoadedAttributes`, so with the prefix dead the game rebuilt them
  from stock attributes. **Confirmed fixed in-game 2026-08-09.** Worth remembering as a lesson: it
  had been treated as a separate behavioural mystery to chase later, when it was one missing
  attribute away from the two bugs being actively worked on.

### Suit colors were also crossed over (found while verifying the above)
`Kerbal3DModel.BuildCharacterFromLoadedAttributes` overwrites the preloaded attributes **after**
our prefix returns, and it does so with a deliberate crossover:

```csharp
AgencyUtils.GetBestInitialStartingColors(out var startingColorBaseOut, out var startingColorAccentOut);
preloadedAttributes["TEAMCOLOR1"].value = startingColorAccentOut;   // TEAMCOLOR1 <- ACCENT
preloadedAttributes["TEAMCOLOR2"].value = startingColorBaseOut;     // TEAMCOLOR2 <- BASE
```

The prefix was setting `SetColorBase(human.TeamColor1)` / `SetColorAccent(human.TeamColor2)`, which
lands the two suit colors **swapped** relative to what the UI shows and what `Human.TeamColor1/2`
store. The assignments are now reversed to compensate. Note this also means the mod's own
`ApplyAllAttributes` writes of `TEAMCOLOR1`/`TEAMCOLOR2` onto the `KerbalInfo` are irrelevant for
the *model* — the agency is the only channel that reaches it.

### Restore is now a `[HarmonyFinalizer]`, not a postfix
The agency entry is persistent campaign state that gets serialized into the save. A postfix doesn't
run when the original throws, which would leave the player's agency permanently wearing one kerbal's
suit colors. The finalizer returns `void`, so Harmony rethrows any in-flight exception unchanged.

### Also fixed in the same pass
- **`MainGuiController.LoadHuman()` NRE** (8 occurrences in the log, thrown out of the Next button's
  `PointerUpEvent` handler). `Humans.Find(...)` returns null for a roster kerbal with no `Human`
  record — a kerbal recruited this session (`OnKerbalAddedToRoster` deliberately stores an
  id-only `Human`, leaving `SkinColor`/`HairColor` null until the next model build initializes them),
  or a campaign saved against a different roster. Now renders the stock name and returns; the two
  color controls null-check independently for the partially-initialized case.
- **Latent `LoadedCampaign` NREs** in `Manager.OnGameStateChangedMessage` /
  `OnKerbalAddedToRoster` — null until `Update()` has matched the session guid to a campaign, which
  isn't guaranteed by the time either message arrives.

### Second test pass — preset cycling compared presets by reference (2026-08-09)

With the patches alive the log came back clean of NREs (132 × `Found human!` / `Kerbal humanized.`,
no `Did NOT find human!`, no `Could not find the local player's agency entry`). One mod error was
left, from the skin/hair cycling buttons:

```
[kerbalkind|HumanPresets] Error retrieving SkinColor property NormalAndTan : Unbleached Silk for kerbal ID 66722c74-…
[kerbalkind|HumanPresets] Error retrieving HairColor property Kerbal : Dark Blue for kerbal ID 66722c74-…
```

`HumanPresets` located the current preset with `FindIndex(c => c == human.SkinColor)` — **reference
equality**. A `Human` restored from `Campaigns.json` carries its own deserialized `SkinColor` /
`HairColor` instance, never the one sitting in the preset list, so the lookup missed on every
kerbal after a reload. It only worked at all in the session that created the human, where
`GetRandomSkinColor` had handed back a list instance. `HairStyle` was unaffected (a `string`, so
`==` compares by value), and `CultureNationPresets` was already matching nations by `Name`.

Fixes:
- Value equality (`Equals`/`GetHashCode`, keyed on `Type` + `Name`) on `SkinColor` and `HairColor`,
  plus a `ToString()` so log lines read `NormalAndTan : Unbleached Silk`. **`Color` is deliberately
  excluded from the key** so a human still resolves to its preset after a colour is retuned in the
  preset JSON.
- The six `Previous*`/`Next*` methods collapse into `StepSkinColor`/`StepHairColor`/`StepHairStyle`
  over a shared `TryStep`, which uses `List<T>.IndexOf` (goes through `EqualityComparer<T>.Default`,
  so it picks up the new equality).
- The `index == -1` path is now consistent. It used to `return` in the three `Previous*` methods but
  **fall through** in the three `Next*` ones, where `if (index < Count - 1)` was true and
  `presets[++index]` silently snapped to element 0. Now both directions recover deliberately — to the
  last preset going back, the first going forward — so a human holding a renamed or dropped preset
  isn't left with a permanently dead button. Demoted from `LogError` to `LogWarning`: it's a
  recoverable data mismatch, not a failure.

### Slider drags: coalescing portrait retakes and saves (`DeferredKerbalUpdate`)

The suit-colour RGB sliders notify on every tick, and each tick ran a portrait retake **and** a full
`Campaigns.json` write. One drag produced ~100 of each (151 × `Campaigns saved.` in a single test
session). Both are much heavier than they look:

- `KerbalPhotoBooth.TakeKerbalPortrait` makes the booth rebuild the kerbal's `Kerbal3DModel`, which
  runs the mod's own prefix (~26 attribute writes + the agency colour swap) and then renders.
- `Utility.SaveCampaigns` serializes every campaign and does a synchronous ~30 KB `File.WriteAllText`.

`Utilities/DeferredKerbalUpdate.cs` sits in front of both, ticked from `KerbalkindPlugin.Update()`:

- **Portrait is throttled** (max one per 0.25 s), not debounced — a slow continuous drag should still
  show the suit recolouring rather than freezing until the player lets go. The zero-initialised
  `_lastPortraitTime` gives a free leading-edge retake on the first change.
- **Save is debounced** — written once, 0.35 s after changes stop. Only the value the player settles
  on is worth persisting.
- `Request(kerbal)` flushes first if a *different* kerbal was pending, so paging away mid-drag can't
  strand a stale portrait. `RequestSave()` (= `Request(null)`) is the save-only path.
- `FlushNow()` from `MainGuiController.OnDisable` — closing the window must not depend on a settle
  timer that might not get another frame.
- `Commit` skips the portrait when `Utility.Roster` is null (session torn down) but still saves.

Two other per-tick costs went with it:

- **`Human.Rename` deferred its save too.** The name `TextField`s notify per keystroke, so typing a
  name was a ~30 KB write per character. (Rename doesn't retake the portrait — unchanged.)
- **The slider handlers no longer call `LoadHuman()`.** It re-reads the roster and pushes stored
  values back into *every* control — including `SetValueWithoutNotify` on the slider currently being
  dragged. Only the swatch needs to track the drag, so they set `ColorChangeControl.ColorValue`
  directly.

The `Previous*`/`Next*` preset buttons still commit inline: one click, and the change should show
immediately.

### Key behavioural port decisions
- Base class `MonoBehaviourMod` (not the non-existent `KerbalMod`).
- Suit-color swap uses public `AgencyEntry.SetColorBase/SetColorAccent` instead of the legacy
  private `_colorBase` field writes.
- Private roster/photobooth internals and `KerbalAttributes._fullName` reached via
  `ReflectionUtil` (`Utilities/ReflectionUtil.cs`).
- Images load from raw PNG bytes (`ModAssets`); JSON from file path; UXML via addressables.
- Internal class names kept (`Human`, `HumanPresets`, …); only namespace + player-facing
  strings/asset names changed to Kerbalkind.
- **Suit-color swap targets "my agency", not agency index 0** (`Patches.cs`). Bug found and fixed
  post-port: `AgencyUtils.GetBestInitialStartingColors` reads agency index 0 first but then
  unconditionally overrides that with the **local player's own agency**, looked up by `AgencyId`
  via `AgencyManager.FindAgencyEntryByAgencyId` — not by index. The legacy mod (and the first pass
  of this port) swapped colors on `FindAgencyEntryByIndex(0)`; whenever the player's own agency
  isn't index 0 in the sorted agency list (any campaign with more than one agency registered),
  the stock method's second lookup silently discards the swap and every kerbal gets the same
  (unswapped) suit color — symptom: "custom colored suits aren't applying to kerbals." Fixed by
  swapping/restoring via `AgencyManager.TryGetMyAgencyEntry(...)` in both the prefix and postfix,
  matching exactly what the stock method's final override uses, with a `_colorSwapApplied` guard
  so the postfix never restores from a stale previous invocation. Also fixed an inherited-from-
  legacy typo in `Human.ChangeSuitAccentColor` (was applying `TeamColor1Attribute` instead of
  `TeamColor2Attribute` — harmless in practice since that attribute is unconditionally overwritten
  by the same stock method, but wrong regardless).

## 9. Build / deploy

Standard template flow (see `CLAUDE.md`): build via **ThunderKit pipelines in the Unity Editor**
(`Assets/Kerbalkind/Pipelines/` → "Build for Editor", "Build for Player", "Deploy to Zip File"),
**not** `dotnet build`. Claude can't drive the editor — ask the user to run pipelines. Editor
build output stages under `Assets/Mods/__Testing/`.
