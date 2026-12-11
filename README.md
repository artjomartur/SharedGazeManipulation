
# Shared Gaze Manipulation – Planar Labyrinth (Mixed Reality)

Unity-Projekt (`6000.5.9f1`) für die Mixed-Reality-Studie **„Research Plan #9 – Manipulating Gaze Visualizations“** (*Hands-On HCI | Winter 2026/2027*).

Ein **echtes, physisches planares Labyrinth** liegt auf dem Tisch und wird durch eine VR-/MR-Brille im Passthrough-Modus betrachtet. Unity rendert keine verdeckenden Wände, sondern überlagert den echten Tisch mit den **optischen Blickpunkten (Shared Gaze)** – wahlweise **echt** oder **gezielt manipuliert** – und wertet die Zusammenarbeit automatisch aus.

---

## 1. Was das Projekt jetzt kann

- **Physische Tisch-Ebene ohne Verdeckung** ([PhysicalBoardTracker.cs](Assets/Scripts/Tracking/PhysicalBoardTracker.cs)):
  - Kalibrierbares Koordinatenfeld (`0.60 m × 0.60 m` Standard, anpassbar oder über zwei Brett-Ecken kalibrierbar).
  - Ein- und ausblendbares Kalibrierungs-Overlay (`C`), Start-/Zielzone und Schnittstelle für externes Objekt-/Ball-Tracking.
- **Optische Blick-Anzeige (echt oder manipuliert)** ([GazePointerController.cs](Assets/Scripts/Gaze/GazePointerController.cs)):
  - Trackt Blick A (XR Eye-Tracking, HMD Head-Gaze oder Maus-Fallback am PC) und Blick B (externes Partner-Tracking oder Test-Simulation).
  - Zeigt beide Blickpunkte als leuchtende Markierungen (**Cyan** = Blick A, **Magenta** = Blick B) direkt auf der Tischoberfläche an.
  - Unterstützt alle **4 Studienphasen** (`None`, `OnlyAManipulated`, `OnlyBManipulated`, `BothManipulated`) und misst automatisch **Glance Count** sowie **Dwell Time** auf dem Partner-Pointer.
- **Studien-Auswertung & Export** ([LabyrinthGameManager.cs](Assets/Scripts/Core/LabyrinthGameManager.cs), [StudyLogger.cs](Assets/Scripts/Study/StudyLogger.cs)):
  - Misst **Aufgabenzeit** und **Fehleranzahl**, zeigt ein ausblendbares World-Space-HUD (`H`), öffnet nach jeder Phase den **Fragebogen** (*Manipulation noticed?*, *Trust 1–7*, *Competence 1–7*) und exportiert alles als **CSV**.
- **Passthrough-fähige MR-Szene** ([PlanarLabyrinthSceneSetup.cs](Assets/Scripts/Editor/PlanarLabyrinthSceneSetup.cs)):
  - Automatischer Szenen-Generator unter `Tools → Planar Labyrinth → Setup MR Physical Board Scene`.

---

## 2. Was du dafür brauchst

### Software
- **Unity `6000.5.9f1`** mit den bereits konfigurierten Paketen (`com.unity.inputsystem`, `com.unity.ugui`, `com.unity.xr.management`, `com.unity.xr.openxr`).
- Aktiviertes **OpenXR** + **Passthrough**-Plugin für deine Brille (z. B. Meta Quest / OpenXR Passthrough, optional *Eye Gaze Interaction Profile* für Eye-Tracking).

### Physischer Tischaufbau
- **Planares Labyrinth-Brett** (ca. `50 × 50 cm` bis `60 × 60 cm`, möglichst matte Oberfläche ohne starke Spiegelungen).
- **Spielstein / Kugel** (kontrastreiche Farbe oder kleiner Tracking-Marker).
- **Fixierung am Tisch** (rutschfeste Matte oder Markierungen, damit das Brett während der Phasen nicht verrutscht).
- **Gleichmäßige Tischbeleuchtung** (für klares Passthrough und stabiles Tracking).

### Tracking & Hardware
- **1–2× MR-Headset mit Passthrough** (für echtes Blick-Tracking idealerweise mit integriertem Eye-Tracker, z. B. *Meta Quest Pro* / *Vive XR Elite* mit Eye-Tracker; ohne Eye-Tracker nutzt das System automatisch Head-Gaze bzw. am PC die Maus).
- **Ball-/Fehler-Tracking** (eine der drei Optionen):
  - *Automatisch:* Overhead-Webcam + OpenCV (z. B. mit ArUco-Markern an den Ecken) oder Motion-Capture (OptiTrack/Vicon), verbunden mit `PhysicalBoardTracker`.
  - *Manuell (sofort ohne Extra-Hardware):* Versuchsleiter erfasst Fehler per Taste **`E`** und Zielankunft per Taste **`G`**.

---

## 3. Wie das Spiel funktioniert (Spielregeln)

1. **Vorbereitung & Kalibrierung:**
   - Das physische Labyrinth liegt fest auf dem Tisch. Das virtuelle Kalibrierungsfeld wird einmal auf Start, Ziel und Außenkanten des echten Bretts ausgerichtet und bei Bedarf mit **`C`** ausgeblendet.
2. **Spielziel:**
   - Der Spielstein/die Kugel muss möglichst **schnell und fehlerfrei** vom **Startfeld** durch das Labyrinth bis in die **Zielzone** bewegt werden.
3. **Kollaboration über Shared Gaze:**
   - Beide Personen sehen über ihre Brille das echte Brett und zusätzlich die **optischen Gaze-Pointer** auf der Oberfläche, um gemeinsam den richtigen Weg zu finden und vor Sackgassen/Fehlern zu warnen.
   - Je nach aktiver Phase zeigt mindestens ein Pointer den **echten** Blick oder einen **manipulierten** (leicht versetzten/irreführenden) Blickpunkt.
4. **Fehlerregel:**
   - Jede Wandberührung, das Abkommen in eine markierte Fehlerzone bzw. ein Regelverstoß zählt als **+1 Fehler** (per externem Tracker oder Taste **`E`**).
5. **Phasenende & Bewertung:**
   - Sobald der Spielstein die **Zielzone** erreicht (oder **`G`** gedrückt wird), stoppt die Zeit.
   - Direkt im Anschluss bewertet die Testperson im World-Space-Fragebogen:
     1. *Wurde eine Manipulation bemerkt?* (Ja / Nein)
     2. *Vertrauenswürdigkeit des Partners* (1–7)
     3. *Kompetenz des Partners* (1–7)
   - Danach werden die Daten gespeichert und die nächste der **4 Phasen** startet.

---

## Einrichtung in Unity

1. Projekt in Unity Hub (`6000.5.9f1`) über **Add → Add project from disk** öffnen.
2. Im Unity-Menü **`Tools → Planar Labyrinth → Setup MR Physical Board Scene`** ausführen.
3. Unter **`Edit → Project Settings → XR Plug-in Management`** **`OpenXR`** (und ggf. Passthrough + Eye-Tracking) aktivieren.
4. Szene `Assets/Scenes/PlanarLabyrinth.unity` starten (**Play**).

---

## Steuerung & Hotkeys

| Taste / Eingabe | Aktion |
| :--- | :--- |
| `WASD` / Pfeiltasten | Test-Token auf dem Brett bewegen (nur wenn `Allow Keyboard Test Token` aktiv ist) |
| Maus / HMD / Eye-Tracking | Lokalen Gaze-Pointer A steuern |
| `C` | Kalibrierungs-Overlay ein-/ausblenden |
| `H` | World-Space-HUD ein-/ausblenden |
| `E` | Fehler (+1) manuell erfassen |
| `G` | Ziel erreicht / Phase beenden |
| `M` | Gaze-Manipulations-Modus manuell durchschalten |
| `R` | Aktuelle Phase zurücksetzen |
| `N` | Zur nächsten Phase springen |

---

## API-Anbindung für externes Tracking

```csharp
// Position des physischen Balls/Tokens auf dem Brett übergeben:
boardTracker.SetTrackedTokenWorldPos(worldPos);
// oder normalisiert (0..1, 0..1):
boardTracker.SetTrackedTokenNormalized(new Vector2(xNorm, yNorm));

// Fehler melden:
boardTracker.ReportExternalError();

// Echten Blick von Partner B übergeben:
gazeController.SetExternalPartnerGazeWorldPos(partnerWorldPos);
// oder normalisiert (0..1, 0..1):
gazeController.SetExternalPartnerGazeNormalized(new Vector2(pxNorm, pyNorm));
```

---

## CSV-Datenexport

Nach jeder Phase wird automatisch eine Zeile in `Application.persistentDataPath/StudyLogs/labyrinth_study_<timestamp>.csv` gespeichert:
- `TimestampUtc`, `PhaseIndex`, `Condition`, `PartnerPointerManipulated`, `MazeSeed`
- `TaskCompletionTimeSeconds`, `ErrorCount`, `GlanceCount`, `DwellTimeSeconds`
- `ManipulationNoticed`, `TrustRating`, `CompetenceRating`
