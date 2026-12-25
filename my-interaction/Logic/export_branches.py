"""Export two paste-ready source folders from the combined release."""
from pathlib import Path
from shutil import copytree,copy2
base=Path(__file__).resolve().parent
out=base/'branch-export'
out.mkdir(exist_ok=False)
files={
 'logic':'.gitignore AuroraStepRelay.cs Preview.bat Setup.bat Start.bat check.cjs control.js display.py export_branches.py input.js launcher.py serve.py simulate.py test_venue.py',
 'ui-graphics':'Blender admin.css admin.html demo.html effects.js fit.js floor.html scene.css village.jpg wall.html wave.js wave README.md'
}
for role,names in files.items():
    folder=out/role
    folder.mkdir()
    for name in names.split():
        src=base/name
        (copytree if src.is_dir() else copy2)(src,folder/name)
print('Created',out)
