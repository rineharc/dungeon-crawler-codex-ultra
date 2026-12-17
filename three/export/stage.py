"""Copy the source game into an isolated export project. Never patch the working game."""
from pathlib import Path
import shutil
import sys

if len(sys.argv) != 2:
    raise SystemExit("Usage: python3 three/export/stage.py <empty temporary directory>")
root = Path(__file__).resolve().parents[2]
project = Path(sys.argv[1]).resolve()
if project == root or project in root.parents or root in project.parents:
    raise SystemExit("Use a separate disposable Unity project outside the repo")
project.mkdir(exist_ok=True, parents=True)
if any(project.iterdir()):
    raise SystemExit("The export directory must be empty")
for name in ("Assets", "Packages", "ProjectSettings", "shared"):
    shutil.copytree(root/name, project/name, ignore=shutil.ignore_patterns(".git", "node_modules"))

stage = project/"Assets/Race"
for name in ("Ashlar.cs", "Stonework.cs", "Art/Carving.cs"):
    file = stage/name
    file.write_text(file.read_text().replace("UploadMeshData(true)", "UploadMeshData(false)")
        .replace("UploadMeshData(!drape)", "UploadMeshData(false)"))
for name in ("CourtExport.cs", "Comparison.cs", "GameExport.cs"):
    shutil.copy2(Path(__file__).with_name(name), stage/name)

# A freshly imported prefab's main asset can be a GameObject. Read its
# component explicitly while keeping the same design and tile validation.
workshop = project/"Assets/Editor/Workshop.cs"
workshop.write_text(workshop.read_text().replace(
    'AssetDatabase.LoadAssetAtPath<Chamber>(Folder+d.id+".prefab")',
    'AssetDatabase.LoadAssetAtPath<GameObject>(Folder+d.id+".prefab")?.GetComponent<Chamber>()'))

driver = stage/'PlayerChecks.cs'
source = driver.read_text()
hook = 'if (Array.IndexOf(args,"-mageMotion")>=0)'
if source.count(hook) != 1:
    raise SystemExit("The QA entry point changed. Check PlayerChecks.cs before exporting.")
driver.write_text(source.replace(hook,
    'if (Array.IndexOf(args,"-comparison")>=0) StartCoroutine(Comparison());\n            else ' + hook))
