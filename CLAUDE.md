# Beach, Please! Experience

Proiect VR despre festivalul Beach, Please!, noaptea.
- Unity 6 (6000.7.0f1), URP, OpenXR, XR Interaction Toolkit 3.7.0, glTFast
- Cască: HTC Vive Pro, prin SteamVR
- Repo: `origin` = github.com/alexy1337/The-Beach-Please-Experience, branch principal `main`
- Utilizatorul vorbește română; răspunde în română.

## Reguli de lucru (stabilite de utilizator)
- Lucrezi **doar în scena `Assets/BeachPlease_Main.unity`**.
- **Nu atinge `Assets/scena.unity`** (scena unui coleg) și nici **`Assets/Prefabs/Stages/StageA`**.
- Scripturile de editor se pun în `Assets/Editor`, cele de joc în `Assets/Scripts`.
- Drumurile se fac cu componenta `FestivalRoad`.
- **Înainte de modificări mari, fă un commit**, ca utilizatorul să poată reveni.
- **După fiecare modificare, verifică să nu fie erori în Console.**
- Nu face commit sau push fără confirmarea utilizatorului. Când confirmă, de obicei vrea și push.
- Când apare o problemă, spune-i întâi ce ai găsit și abia apoi repar-o.

## Controlul Editorului (Unity CLI + pachetul Pipeline)
- Pachetul `com.unity.pipeline` 1.1.0 e instalat. Editorul răspunde pe portul 7800.
- Dă mereu `--project-path "c:\Users\ytbal\The Beach, Please! Experience!"`.
- **Pune codul C# într-un fișier și rulează-l cu `unity command script eval --file <fișier>`**. Ghilimelele din codul dat inline se pierd în PowerShell. Fișierele temporare merg în scratchpad, nu în `Assets`.
- Membrii `internal` din `Assembly-CSharp-Editor` nu se văd din `script eval`: apelează-i prin reflection.
- **`autoTick` e oprit implicit.** Cât timp Editorul nu are focus, `EditorApplication.delayCall` și `Undo.undoRedoPerformed` nu rulează. Pentru teste, pornește `unity command editor set_auto_tick --enabled true` și oprește-l la final.
- `Event.current` nu poate fi simulat din `script eval`, iar `SceneView.SendEvent` nu ajunge la `OnSceneGUI`. Testează logica unui handler apelând direct pașii lui.
- Ca să verifici Console: `unity command console status`, apoi `console get --since <cursor> --level error`. Nu rula `console clear`.
- **Avertismente cunoscute, fără legătură cu munca noastră:**
  - Obsolete / UAL0010 / UAL0013 din `FestivalBuilder`, `MainStageGenerator`, `StageRingWizard`, `FestivalRoadEditor`, `Map3D_VRBuilder`, `SupermarketPlayableSceneBuilder`;
  - „Failed to get haptic capabilities of XRSimulatedController” în simulare.
  - Eroarea „Could not find Gravity Provider” a dispărut după ce GravityProvider a fost activat pe rig.
- **Teste în Play mode:**
  - Enter Play Mode Options sunt pornite (fără domain reload și fără scene reload).
  - Pornește auto tick, apoi `editor.playmode start`. Rulează scripturi cu `await Task.Delay` și `cc.Move(...)` pe CharacterController-ul rig-ului. La final oprește Play mode și auto tick.
  - În timpul Play mode nu se pot modifica scene. Ce schimbi la runtime nu rămâne în scenă.
  - Un `script eval` lung poate depăși timeout-ul, chiar dacă rulează în continuare. Dă `--timeout` mare (60–120 s).
- **Nu folosi `??` sau `?.` pe obiecte Unity** (de exemplu `GetComponent<X>() ?? Add...`). Nu țin cont de obiectele distruse și au dat o MissingComponentException. Folosește `== null`.
- În Bash, `cat > fișier` fără heredoc așteaptă la stdin și blochează comanda.
- În scenă sunt mai multe obiecte numite „wheel”. Găsește roata cu `FindAnyObjectByType<FerrisWheel>()`.

## Git
- `.claude/skills/` e în `.gitignore`: skill-urile se reinstalează cu `unity skill install`.
- Videoclipurile `.mp4` merg prin Git LFS (git-lfs e instalat).
- Scrie mesajul de commit într-un fișier UTF-8 **fără BOM** și folosește `git commit -F`. Altfel ghilimelele se pierd în PowerShell sau mesajul primește un BOM la început (cum s-a întâmplat la `e8f9462`).
- Încheie mesajele de commit cu `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Branch-uri pe remote: `feature/environment`, `feature/atmosphere`, `feature/vr`.
- **LFS** pentru fbx, png, jpg, obj, 3ds, dae, `.glb` și `.gltf` (vezi `.gitattributes`).
- Materialele `Assets/Samples/XR Hands/.../HighFidelity.mat` și `TransparentRed.mat` sunt modificate de Unity singur. Nu le pune niciodată în commit.
- **Merge de la colegi (vlad, `feature/atmosphere`):**
  - Fișierele `.blend` și `.fbx` vin ca pointeri LFS. La conflict LFS contra fișier brut, ia versiunea lor și adaug-o din nou prin LFS (`git lfs smudge` pentru `.blend`).
  - Fișierele `.blend` nu stau în `Assets`: fără Blender instalat, Unity dă eroarea „Blender could not be found”. Le mutăm în `SourceFiles/<nume>/`, de exemplu `SourceFiles/Supermarket/Supermarket.blend`.
  - La conflicte pe `.meta`-uri de foldere sau pe EditorBuildSettings, păstrează versiunea de pe `main`.
  - Verifică după merge că nu s-au stricat scenele sau setările.
- **Atenție:** commit-ul `2ac33fc` de pe `feature/environment` golește `Assets/scena.unity` (de la 1.406 obiecte la 5). Pe `main` a fost adus fără acea golire. Nu face merge simplu din branch-ul ăsta: păstrează `scena.unity` de pe `main`.

## Sistemul de drumuri
Fișiere: `Assets/Scripts/FestivalRoad.cs` și `Assets/Editor/FestivalRoadEditor.cs`.

**Construcție:**
- Un drum are punctele P0, P1… ca obiecte copil.
- „Construiește drumul” generează în `_Generated`: Pavaj (cu TeleportationArea), Stalpi, Becuri_Roz, Becuri_Albe, Ghirlande_Fir și Ghirlande_Becuri.
- Mesh-urile se salvează în `Assets/Generated/Roads/Road_<id>_<parte>.asset`.

**În Scene view:**
- Shift + click adaugă un punct.
- Ctrl + click scoate sau readuce stâlpul cel mai apropiat (lista `stalpiScosi`, cu chei de forma `index_parte`).

**Sincronizarea cu scena:**
- Fiecare construire scrie `Road_<id>_Stare.txt`, cu o amprentă a setărilor drumului.
- Clasa `FestivalRoadSync` (`[InitializeOnLoad]`) compară amprenta după Undo/Redo, la deschiderea scenei și după recompilare.
- Dacă diferă, regenerează doar mesh-urile, prin `Generate(road, onlyMeshes: true)`, fără Undo.
- Fișierele `_Stare.txt` trebuie urcate în git împreună cu mesh-urile.

**Curățare:**
- Meniul „Beach Please → Curata asset-uri drumuri nefolosite” caută mesh-urile folosite de scene, prefab-uri și scenele deschise.
- Restul îl mută în Recycle Bin, după confirmare.
- Ștergerea unui drum nu șterge automat asset-urile lui. E intenționat: un Ctrl + Z ar aduce înapoi drumul, dar fără mesh-uri.

**Alte detalii:**
- `SaveMesh` rescrie mesh-ul existent cu `existing.Clear()` și îl numește ca fișierul. Așa GUID-urile rămân aceleași și nu apare avertismentul „Main Object Name”.
- Drumurile din scenă: Drum_1 (`ad99e90b`, 4 stâlpi) și Drum_2 (`6693463b`, 18 stâlpi).

## Scena Essence (StageB)
**Fișiere:**
- `Assets/Scenes/StageB.unity`;
- `Assets/Prefabs/Stages/StageB.prefab`, pus în BeachPlease_Main la (75, 0, 26);
- `Assets/EssenceEnvironment/`;
- `Assets/Editor/Essence*.cs`.

**Video:**
- 13 VideoPlayer, care redau în RenderTexture-uri: CentralScreen, CircularVideoFace, 10 × LEDDisplay și ArchLED.
- Toate rulează în buclă „Don Toliver - ATM” (GUID `2e3fdf1dc48684797a91ee85fccfbe4c`). Fișierul e acum în `Assets/BPEnvironment/Videos/Artists/Don Toliver/`.

**Sunet:**
- Doar `CentralScreen` scoate sunet, printr-un AudioSource 3D.
- Setări: Linear rolloff, volum maxim până la 15 m, liniște de la 60 m, spread 120, doppler 0.
- Celelalte 12 ecrane au audio None.
- Distanțe până la celelalte scene: StageC (Stage_Ring) e la 107 m, StageA la 143 m. Spawn-ul e la 84 m de Essence.

## VR: testare și comenzi
- Pornește SteamVR înainte de Play, cu SteamVR ca runtime OpenXR.
- **Simularea fără cască (XR Interaction Simulator):**
  - Fără cască, SteamVR raportează capul rotit 180° și totul apare cu susul în jos.
  - `Assets/Scripts/XRSimulationFallback.cs` se pornește singur, așteaptă 4 s și, dacă nu există cască urmărită dar există simulatorul, oprește subsistemele XR. Atunci simulatorul preia controlul și imaginea e dreaptă.
  - În simulator, Shift e legat de „Left Device Actions”. Deplasarea cu WASD folosește `XRInteractionSimulator.bodyTranslateMultiplier` (5 ≈ 1,1 m/s), nu ContinuousMoveProvider.
- **Sprint (`Assets/Scripts/SprintMove.cs`, pe `XR Origin Hands (XR Rig)/Locomotion/Move`):**
  - În VR: apeși trackpad-ul stâng. `sprintMultiplier` 2, deci viteza trece de la 2,5 la 5 m/s.
  - La tastatură: LeftCtrl. `simulatorSprintMultiplier` 2,7 aduce multiplicatorul simulatorului de la 5 la 13,5 (≈3 m/s), cum a cerut utilizatorul.
  - Shift nu e folosit, pentru că e ocupat de simulator.
- **Rig-ul:** CharacterController cu stepOffset 0,5, slopeLimit 45, înălțime 1,36 și rază 0,1. GravityProvider (XRI) era inactiv în prefab și a fost activat în scenă.
- **Controller-ul drept:**
  - degetul pe partea de sus a trackpad-ului afișează arcul de teleport;
  - când ridici degetul, te teleportezi;
  - grip-ul anulează teleportul;
  - stânga/dreapta pe trackpad rotește în trepte (snap turn).
- **Controller-ul stâng:** trackpad-ul te deplasează continuu.
- **Suprafețe de teleport:** Pavaj (drumurile), HartaSol, Piateta, plus Teleport Area și Teleport Anchor din șablon.
- **Ce mai e de verificat în cască:**
  - cât de tare se aude Essence;
  - dacă cele 13 decodări video simultane țin 90 fps (dacă nu, un singur player cu imaginea copiată pe celelalte ecrane);
  - teleportul pe podeaua Essence;
  - luminozitatea becurilor de pe drumuri.

## Probleme deschise
1. **Ghirlandele trec peste golul lăsat de un stâlp scos.** Rămâne o singură deschidere de 16 m în loc de două de 8 m. Utilizatorul n-a decis încă dacă vrea gol sau alt comportament.
2. **Avertismentul „tracking origin Floor not supported, using Device”.** De verificat în cască dacă înălțimea e corectă.
3. **Coliziuni incomplete.** Stâlpii drumurilor și stâlpii FOH au collidere, dar standurile care există doar pe textura hărții nu au obiecte 3D, deci nici coliziuni.
4. **Luminile de concert nu au fost testate în cască** (90 fps, cât de puternice par fasciculele).
5. **Roata mare, testată doar în simulare.** În cască trebuie verificat:
   - dacă ușile de ~1 m sunt destul de largi;
   - dacă 10 s de oprire jos ajung ca să urci;
   - cum se simte mișcarea cabinei (rău de mișcare).

## Muzică: setlist-uri pe scene
- Câte un artist pe scenă: Main (`_Stages/StageA`) = Lil Uzi Vert, Nibiru (`_Stages/Stage_Ring_StageC`) = NOUA UNSPE, Essence (`StageB`) = Don Toliver.
- `ArtistSetlist` (ScriptableObject, în `Assets/BPEnvironment/Setlists/`) ține lista de clipuri. Videoclipurile stau în `Assets/BPEnvironment/Videos/Artists/<artist>/` (LFS).
- `StageSetlist`: un singur VideoPlayer decodează, celelalte ecrane primesc imaginea prin `Graphics.Blit`. Pauză de 2 s între piese, cu ecranele negre.
- Rolloff-ul audio e Custom, cu un prag minim (`FarVolume = 0.003`). Fără el, Unity virtualizează sursele care nu se aud, `GetOutputData` dă zero și luminile nu mai reacționează de departe.

## Lumini de concert
- Meniul „Beach Please → Build Concert Lights” (`Assets/Editor/ConcertLightsBuilder.cs`) recreează `_ConcertLights`: Lights_Main (alb-verde), Lights_Nibiru (mov/roz, cu 3 lasere) și Lights_Essence (cald/auriu).
- `StageMusic` analizează sunetul scenei (nivel, bas, beat) și compensează atenuarea cu distanța. `ConcertLights` comandă după aceste valori moving heads, stroboscoape, blindere, lasere și lumina pe public.
- Nu sunt lumini reale: totul e desenat cu shaderele `BeachPlease/ConcertBeam` (con aditiv) și `BeachPlease/ConcertGlow`, din `Assets/BPEnvironment/ConcertLights/`. Pipeline-ul activ (Performance URP, Low) nu are lumini adiționale.

## Ecrane LED
- **Imaginea întoarsă cu susul în jos:** apare pe fața din spate a unui Cube Unity, care arată textura rotită 180°.
  - Reparația se face în material: `_BaseMap` cu tiling (-1,-1) și offset (1,1).
  - Așa au fost reparate `BP_LED_1..7` (Main), `CentralVideo` și `LEDDisplay_2..11` (Essence). Prefab-ul StageA nu a fost atins.
  - Verificarea s-a făcut cu un pattern de test: roșu sus, alb în stânga.
  - Nu analiza orientarea în Play mode: mesh-urile static batched sunt combinate și induc în eroare.
- **Nibiru:**
  - Shaderul `BeachPlease/LEDScreen` (`Assets/BPEnvironment/ConcertLights/LEDScreen.shader`) desenează o grilă de puncte LED, compatibilă cu URP Unlit (`_BaseMap`, `_BaseColor`, `_Grid`, `_DotSize`, `_Brightness`, `_BlackLevel`).
  - Îl folosesc cele 9 materiale `Assets/Generated/M_LED_*`, cu pitch 0,06 m.
  - `StageRingWizard.WingPanelUV` pune clipul 16:9 întreg pe fiecare panou: repetat sau decupat la centru. `RT_WingsVideo` are 1920x1080 și wrap Repeat.

## Modele 3D (`Assets/3dModelAsset/`)
- 9 modele, cu materialele URP în `<model>/materials/`. Pachetul `com.unity.cloud.gltfast` 6.22.0 importă `.glb`.
- Scale-uri de import:
  - ferris-wheel: 33/0,41, adică o roată de 33 m;
  - maple-tree: 0,0254;
  - grass: 0,01; texturile `*_RGBA.png` combină diffuse și alpha;
  - scaunul Vitra: 0,01.
- Scaunul Vitra a fost convertit din .3DS în `VitraChair.obj`. Originalul e în `SourceFiles/VitraChair/`.
- `Prefabs/PioneerDJConsole.prefab` încarcă `.glb`-ul la scale 0,01. DJ Room rămâne la scale 1, pentru că e o arenă de 78 m.
- Supermarketul lui vlad e pus de utilizator în scenă la (89; 4,5; -106), scale 0,4.

## Roata mare (Ferris wheel)
- **Instanța din scenă:**
  - se numește „wheel”, are scale 0,71 (ales de utilizator, ca să nu dea cu capul) și stă la y 6,03;
  - am ridicat-o cu 0,62 m, pentru că după schimbarea scale-ului baza intrase în pământ;
  - are 10 cabine (copiii lui `cabin`), iar spițele sunt copilul `wheel`.
- **`Assets/Scripts/FerrisWheel.cs`:**
  - Rotește roata cu 2°/s în jurul axei Z locale. Cabinele rămân drepte.
  - Roata stă 10 s (`dwellSeconds`) când o cabină ajunge jos, inclusiv la pornire.
  - Jucătorul e prins ca pasager când camera ajunge deasupra podelei cabinei. Cabina îl poartă prin `origin.position += delta`, urmat de `Physics.SyncTransforms`.
  - Cât timp cabina e sus, `PullInside` îl ține înăuntru. Iese mergând doar când cabina e jos (`exitHeight`) sau dacă se teleportează la peste 3 m.
- **`Assets/Editor/FerrisWheelSetup.cs`** (meniul „Beach Please → Setup Ferris Wheel”):
  - Se poate rula din nou și reface tot ce a pus. Rulează-l iar după orice schimbare de scale.
  - Coordonatele sunt locale față de rădăcina roții, deci merg la orice scale.
  - Ce face:
    - **suportul (`mount`):** MeshCollider pe o copie cu fețe pe ambele părți, salvată în `Assets/3dModelAsset/ferris-wheel/collision/`. Modelul are fețe lipsă sau întoarse, iar fizica lovește doar fața din față.
    - **platforma (`_BaseColliders`):** cutii pentru podea, treapta din față, treapta din spate, perete și coșul de gunoi. Mesh-ul `stairs` nu are fața de sus.
    - **gardul (`_FenceColliders`):** cutii pe balustrade, cu golul -1,55..1,55 în fața cabinei de jos. Modelul nu are poartă.
    - **fiecare cabină (`_Ride`):**
      - `Floor`: BoxCollider la 12% din înălțimea cabinei, cu TeleportationAnchor;
      - `Seat`: între stâlpul central și ușa din față;
      - `Walls`: 20 de segmente pe elipsă, de la podea până la ferestre, cu uși pe ambele capete, plus stâlpul central.
    - **restul:** scoate flag-urile static, pune componenta FerrisWheel și activează GravityProvider.
- **Lecții din feedback-ul utilizatorului:**
  - Scările nu se urcă în VR dacă nu au coliziune corectă: treptele trebuie să fie sub stepOffset (0,5).
  - Balustradele invizibile din cabină blocau intrarea, iar jucătorul ajungea să stea deasupra lor. Pereții se pun pe marginea cabinei și trebuie să lase uși.
  - Podeaua cabinei trebuie pusă jos, ca să nu te apleci.
  - O cabină care pleacă de lângă platformă înainte să ajungi la ea face urcarea imposibilă. De aceea există oprirea jos.

## Drumuri după harta de sol
- Harta: `Assets/Textures/Beach_Please_harta_sol_Unity.png`, pe planul HartaSol (X de la -81.93, lățime 166.3; Z până la 74.69, înălțime 155.5).
- 36 de drumuri `Harta_*` sub `_Roads` (41 în total), extrase din hartă și parțial trasate manual. Scripturile de extracție au fost temporare și nu sunt în proiect.
- Stâlpii de pe pavajul altui drum sau din obiecte au fost scoși prin `stalpiScosi`, inclusiv câțiva de pe Drum_1 și Drum_2.
- `FestivalRoadEditor` pune un CapsuleCollider pe fiecare stâlp la construire. Stâlpii FOH din `Stage_Ring` au BoxCollider.

## Istoric (commit-uri din sesiunile 2026-12-12 și 2026-12-13)
- `c30d1cc`: drumurile, `FestivalRoadEditor` (redenumit din `FestivalRoadEditor_1.cs` prin AssetDatabase, cu același GUID), mesh-urile și materialele generate; `.claude/skills/` în `.gitignore`.
- `4060db8`: sincronizarea drumurilor după Undo și la redeschiderea scenei (fișierele `_Stare.txt`), numele mesh-urilor = numele fișierelor.
- `e8f9462`: comanda de curățare; șterse 58 de mesh-uri (42 MB) de la 10 drumuri care nu mai existau.
- `c6a6e28`: merge `feature/environment` (Essence/StageB), fără golirea lui `scena.unity`.
- `fc19963`: videoclipul pe toate cele 13 ecrane Essence și sunetul 3D.
- `2d0600d`: StageB pusă în BeachPlease_Main.
- `64bda90` (utilizatorul): drumuri, pavaj și ghirlande; XR Device Simulator dezactivat.
- `6f5b182`: setlist-uri pe cele trei scene.
- `6b48c52`: lumini de concert, 36 de drumuri după harta de sol, collidere pe stâlpi; șterse 244 de mesh-uri de drum nefolosite (56 MB).
- `8558945`, `5cea3a4`: CLAUDE.md.
- `ef41a98`, `62d625a`: merge `feature/environment` și `feature/atmosphere` (supermarket, hartă 3D, brățara la spawn).
- `5501db7`: `Supermarket.blend` mutat în `SourceFiles/Supermarket/`.
- `4c156d0`, `b304900`: merge-uri cu supermarketul refăcut de vlad (versiunea finală).
- `fdfd0c9`: LED la Nibiru, `XRSimulationFallback`, modelele 3D din `3dModelAsset`, glTFast, `.glb`/`.gltf` în LFS.
- `dc1692f`: roata mare în VR, `SprintMove`, `ConcertLights` (MaterialPropertyBlock creat în Awake, rezolvă 42 de ArgumentNullException), 18 materiale LED întoarse reparate.
