"""Verify metadata and signing identity before promoting a Print to PDF release."""
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

PACKAGE = "io.github.jkusa87art.printtopdf"
VERSION = re.compile(r"(0|[1-9]\d*)\.(0|[1-9]\d?)\.(0|[1-9]\d?)")
CERT = re.compile(r"^\s*(Signer (?:#\d+|\(minSdkVersion=\d+,\s*maxSdkVersion=\d+\))|V[1-9]\d*\.\d+ Signer:)\s+certificate SHA-256 digest:\s*([0-9a-fA-F:]+)\s*$", re.MULTILINE)


def version_code(version):
    if not VERSION.fullmatch(version):
        raise ValueError("Invalid version")
    major, minor, patch = map(int, version.split("."))
    code = major * 10000 + minor * 100 + patch
    if not 0 < code <= 2100000000:
        raise ValueError("Invalid versionCode")
    return code


def check_projects(version, root=Path(".")):
    win = ET.parse(root / "PakerPDF/PakerPDF.csproj").getroot()
    android = ET.parse(root / "PakerPDFAndroid/PakerPDFAndroid.csproj").getroot()
    assert win.findtext(".//Version") == version
    assert android.findtext(".//ApplicationDisplayVersion") == version
    assert int(android.findtext(".//ApplicationVersion")) == version_code(version)
    assert android.findtext(".//ApplicationId") == PACKAGE


def metadata(badging):
    line = next((x for x in badging.splitlines() if x.startswith("package:")), "")
    fields = dict(re.findall(r"(\w+)='([^']*)'", line))
    if fields.get("name") != PACKAGE or not fields.get("versionCode", "").isdigit():
        raise ValueError("Invalid package metadata")
    return fields["versionName"], int(fields["versionCode"])


def certs(output):
    result = []
    for label, digest in CERT.findall(output):
        digest = digest.replace(":", "").lower()
        if len(digest) != 64:
            raise ValueError("Malformed SHA-256 digest")
        result.append((re.sub(r"\s+", "", label), digest))
    if not result or len({label for label, _ in result}) != len(result):
        raise ValueError("Missing or ambiguous verified signer certificates")
    return sorted(result)


def compare(version, previous, current, previous_certs, current_certs):
    old_name, old_code = metadata(previous)
    new_name, new_code = metadata(current)
    if new_name != version or new_code != version_code(version) or new_code <= old_code:
        raise ValueError("APK version does not advance")
    if version_code(old_name) >= version_code(version):
        raise ValueError("Release version does not advance")
    if certs(previous_certs) != certs(current_certs):
        raise ValueError("APK certificate mismatch")


def run():
    mode, version, *args = sys.argv[1:]
    if mode == "projects":
        check_projects(version)
    elif mode == "apk":
        aapt, apksigner, old_apk, new_apk = args
        def read(tool, options, apk):
            return subprocess.check_output([tool, *options, apk], text=True)
        compare(version, read(aapt, ["dump", "badging"], old_apk),
                read(aapt, ["dump", "badging"], new_apk),
                read(apksigner, ["verify", "--print-certs"], old_apk),
                read(apksigner, ["verify", "--print-certs"], new_apk))
        print("PASS: package ID, versionName, increasing versionCode, verified signing certificate")
    else:
        raise ValueError("Unknown verification mode")


if __name__ == "__main__":
    run()
