# Beach, Please! Experience

Proiect VR despre festivalul Beach, Please!, noaptea.
- Unity 6 (6000.7.0f1), URP, OpenXR, XR Interaction Toolkit 3.6.1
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
- **Erori și avertismente cunoscute, fără legătură cu munca noastră:**
  - la intrarea în Play mode: „Could not find Gravity Provider component … Jump Provider”;
  - avertismente de tip Obsolete / UAL0013 din `FestivalBuilder`, `MainStageGenerator`, `StageRingWizard`.

## Git
- `.claude/skills/` e în `.gitignore`: skill-urile se reinstalează cu `unity skill install`.
- Videoclipurile `.mp4` merg prin Git LFS (git-lfs e instalat).
- Scrie mesajul de commit într-un fișier UTF-8 **fără BOM** și folosește `git commit -F`. Altfel ghilimelele se pierd în PowerShell sau mesajul primește un BOM la început (cum s-a întâmplat la `e8f9462`).
- Încheie mesajele de commit cu `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Branch-uri pe remote: `feature/environment`, `feature/atmosphere`, `feature/vr`.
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
- Pornește SteamVR înainte de Play, cu SteamVR ca runtime OpenXR. XR Device Simulator trebuie să fie dezactivat (`64bda90`).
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

## Muzică: setlist-uri pe scene
- Câte un artist pe scenă: Main (`_Stages/StageA`) = Lil Uzi Vert, Nibiru (`_Stages/Stage_Ring_StageC`) = NOUA UNSPE, Essence (`StageB`) = Don Toliver.
- `ArtistSetlist` (ScriptableObject, în `Assets/BPEnvironment/Setlists/`) ține lista de clipuri. Videoclipurile stau în `Assets/BPEnvironment/Videos/Artists/<artist>/` (LFS).
- `StageSetlist`: un singur VideoPlayer decodează, celelalte ecrane primesc imaginea prin `Graphics.Blit`. Pauză de 2 s între piese, cu ecranele negre.
- Rolloff-ul audio e Custom, cu un prag minim (`FarVolume = 0.003`). Fără el, Unity virtualizează sursele care nu se aud, `GetOutputData` dă zero și luminile nu mai reacționează de departe.

## Lumini de concert
- Meniul „Beach Please → Build Concert Lights” (`Assets/Editor/ConcertLightsBuilder.cs`) recreează `_ConcertLights`: Lights_Main (alb-verde), Lights_Nibiru (mov/roz, cu 3 lasere) și Lights_Essence (cald/auriu).
- `StageMusic` analizează sunetul scenei (nivel, bas, beat) și compensează atenuarea cu distanța. `ConcertLights` comandă după aceste valori moving heads, stroboscoape, blindere, lasere și lumina pe public.
- Nu sunt lumini reale: totul e desenat cu shaderele `BeachPlease/ConcertBeam` (con aditiv) și `BeachPlease/ConcertGlow`, din `Assets/BPEnvironment/ConcertLights/`. Pipeline-ul activ (Performance URP, Low) nu are lumini adiționale.

## Drumuri după harta de sol
- Harta: `Assets/Textures/Beach_Please_harta_sol_Unity.png`, pe planul HartaSol (X de la -81.93, lățime 166.3; Z până la 74.69, înălțime 155.5).
- 36 de drumuri `Harta_*` sub `_Roads` (41 în total), extrase din hartă și parțial trasate manual. Scripturile de extracție au fost temporare și nu sunt în proiect.
- Stâlpii de pe pavajul altui drum sau din obiecte au fost scoși prin `stalpiScosi`, inclusiv câțiva de pe Drum_1 și Drum_2.
- `FestivalRoadEditor` pune un CapsuleCollider pe fiecare stâlp la construire. Stâlpii FOH din `Stage_Ring` au BoxCollider.

## Istoric (commit-uri din sesiunea 2026-12-12)
- `c30d1cc`: drumurile, `FestivalRoadEditor` (redenumit din `FestivalRoadEditor_1.cs` prin AssetDatabase, cu același GUID), mesh-urile și materialele generate; `.claude/skills/` în `.gitignore`.
- `4060db8`: sincronizarea drumurilor după Undo și la redeschiderea scenei (fișierele `_Stare.txt`), numele mesh-urilor = numele fișierelor.
- `e8f9462`: comanda de curățare; șterse 58 de mesh-uri (42 MB) de la 10 drumuri care nu mai existau.
- `c6a6e28`: merge `feature/environment` (Essence/StageB), fără golirea lui `scena.unity`.
- `fc19963`: videoclipul pe toate cele 13 ecrane Essence și sunetul 3D.
- `2d0600d`: StageB pusă în BeachPlease_Main.
- `64bda90` (utilizatorul): drumuri, pavaj și ghirlande; XR Device Simulator dezactivat.
- `6f5b182`: setlist-uri pe cele trei scene.
- `6b48c52`: lumini de concert, 36 de drumuri după harta de sol, collidere pe stâlpi; șterse 244 de mesh-uri de drum nefolosite (56 MB).
