from pathlib import Path

path = Path("Assets/Game/Scripts/Gameplay/LevelLibrary.cs")
lines = path.read_text(encoding="utf-8-sig").splitlines()
print("total", len(lines))
for index, line in enumerate(lines, 1):
    if "CreateSources" in line or "ReportSolvability" in line or "EnsureLoaded" in line:
        print(index, line.strip()[:140])
