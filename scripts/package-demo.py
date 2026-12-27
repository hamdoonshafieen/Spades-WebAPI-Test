"""Create a source-only review copy without exporting the development workspace."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "Builds/Spades-Demo.zip"
FILES = (
    ".gitignore", "README.md", "worker/report.js", "scripts/CoreTests.csproj", ".github/workflows/checks.yml",
    "scripts/build-android.sh", "scripts/package-demo.py",
    "Packages/manifest.json", "Packages/packages-lock.json",
    "worker/README.md", "worker/package.json", "worker/package-lock.json",
    "worker/schema.sql", "worker/wrangler.example.toml",
)
PATTERNS = (
    "docs/*.md", "docs/decks.png", "docs/media/*.jpg", "docs/media/preview.webp", "docs/media/spades-android.mp4",
    "Assets/*.meta", "Assets/DefaultVolumeProfile.asset",
    "Assets/UniversalRenderPipelineGlobalSettings.asset", "Assets/Spades/**/*", "Assets/Resources/**/*",
    "Assets/Plugins/Demigiant.meta", "Assets/Plugins/Demigiant/DOTween.meta",
    "Assets/Plugins/Demigiant/DOTween/**/*",
    "ProjectSettings/*.asset", "ProjectSettings/ProjectVersion.txt",
    "ProjectSettings/*.policy", "worker/integration/*.capnp", "worker/integration/*.js", "worker/src/**/*.js", "worker/test/**/*.js",
)
ASSET_TYPES = {".uxml", ".uss", ".tss", ".cs", ".asmdef", ".asset", ".prefab", ".unity", ".mat", ".shader",
               ".wav", ".png", ".jpg", ".dll", ".xml", ".txt", ".meta"}


def collect():
    paths = {ROOT / file for file in FILES}
    for pattern in PATTERNS:
        paths.update(p for p in ROOT.glob(pattern) if p.is_file() and not p.name.endswith((".mdb", ".mdb.meta")))
    for path in paths:
        if path.is_symlink() or not path.resolve().is_relative_to(ROOT):
            raise ValueError(f"Unexpected link: {path}")
        name = path.relative_to(ROOT)
        if name.parts[0] != "Assets":
            continue
        if path.suffix.lower() not in ASSET_TYPES:
            raise ValueError(f"Review unrecognized asset: {name}")
        if path.suffix == ".meta":
            target = path.with_suffix("")
            if target not in paths and not target.is_dir():
                raise ValueError(f"Orphan metadata: {name}")
        elif Path(str(path) + ".meta") not in paths:
            raise ValueError(f"Missing metadata: {name}")
    return sorted(paths)


def package():
    paths = collect()
    OUTPUT.parent.mkdir(exist_ok=True)
    temp = OUTPUT.with_suffix(".tmp")
    with ZipFile(temp, "w", ZIP_DEFLATED, compresslevel=9) as archive:
        for path in paths:
            name = path.relative_to(ROOT).as_posix()
            archive.write(path, "Spades-Demo/" + name)
    with ZipFile(temp) as archive:
        if archive.testzip() is not None:
            raise ValueError("Archive verification failed")
    temp.replace(OUTPUT)
    print(f"{OUTPUT} ({len(paths)} files)")


if __name__ == "__main__":
    package()
