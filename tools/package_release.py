"""python -I tools/package_release.py
Builds the mod in Release, then makes the Thunderstore-format package release/Quiet_Logs-<version>.zip. It never posts anything."""
import glob, json, os, re, struct, subprocess, sys, zipfile

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
at = lambda *p: os.path.join(R, *p)
src = at("src", "QuietLogs")
version = re.search(r"<Version>([0-9.]+)</Version>", open(os.path.join(src, "QuietLogs.csproj"), encoding="utf-8").read()).group(1)
assert not version.startswith(("1.", "2.")), "versions stay below 1.0.0"
plugin = open(os.path.join(src, "Plugin.cs"), encoding="utf-8").read()
assert f'Version = "{version}"' in plugin, "Plugin.cs has another version"
assert re.search(rf"^## {re.escape(version)}$", open(at("release", "CHANGELOG.md"), encoding="utf-8").read(), re.M), "no changelog entry for " + version
# A mod has to do something when it's installed
assert 'Config.Bind("General", "MutePuma", true,' in plugin and 'Config.Bind("General", "MuteHoarderBug", true,' in plugin, "it's off by default"

manifest = {
    "name": "Quiet_Logs",
    "version_number": version,
    "website_url": "https://github.com/9-7-8/LC_QuietLogs",
    "description": "Mutes the game's own debug spam from the puma and the hoarding bug, so your log shows what matters. Never hides warnings, errors or other mods' lines. Client-side.",
    "dependencies": ["BepInEx-BepInExPack-5.4.2305"],
}
assert len(manifest["description"]) <= 250, len(manifest["description"])
with open(at("release", "icon.png"), "rb") as f:
    assert struct.unpack(">II", f.read(24)[16:24]) == (256, 256), "the icon must be 256x256"

dll = os.path.join(src, "bin", "Release", "netstandard2.1", "QuietLogs.dll")
subprocess.run(["dotnet", "build", "-c", "Release", src, "-v", "q", "-nologo"], check=True)
for s in glob.glob(os.path.join(src, "*.cs")) + [os.path.join(src, "QuietLogs.csproj")]:
    assert os.path.getmtime(dll) >= os.path.getmtime(s), "build again: " + os.path.basename(s) + " is newer than the DLL"

out = at("release", f"Quiet_Logs-{version}.zip")
if os.path.exists(out): sys.exit(f"{out} already exists (it may be uploaded): raise the version first")
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr("manifest.json", json.dumps(manifest, indent=2))
    for name in ("icon.png", "README.md", "CHANGELOG.md"): z.write(at("release", name), name)
    z.write(at("LICENSE"), "LICENSE")
    z.write(dll, "BepInEx/plugins/QuietLogs/QuietLogs.dll")
print("PACKAGE", out, os.path.getsize(out) // 1024, "KB; description", len(manifest["description"]), "characters")
expected = {"manifest.json", "icon.png", "README.md", "CHANGELOG.md", "LICENSE", "BepInEx/plugins/QuietLogs/QuietLogs.dll"}
with zipfile.ZipFile(out) as z:
    assert set(z.namelist()) == expected, z.namelist()   # nothing from the game or other mods
    for i in z.infolist():
        print("  ", i.filename, i.file_size)
        data = z.read(i).lower()
        for word in (b"is" + b"abe", b"ix" + b"ora", b"herr" + b"ick"):
            assert word not in data and word.decode().encode("utf-16-le") not in data, (i.filename, "contains a private name")
print("no private names in the package")
