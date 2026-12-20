import unittest
from scripts.verify_release import PACKAGE, compare, version_code, certs

def apk(version, code, package=PACKAGE):
    return f"package: name='{package}' versionCode='{code}' versionName='{version}'"

def signer(char, prefix=""):
    return f"{prefix}Signer #1 certificate SHA-256 digest: {char * 64}"

class ReleaseTests(unittest.TestCase):
    def test_strict_version_and_same_certificate(self):
        compare("0.10.5", apk("0.10.4", 1004), apk("0.10.5", 1005),
                signer("a"), signer("a", "V3.0 "))
    def test_reject_wrong_metadata(self):
        for candidate in (apk("0.10.5", 1004), apk("0.10.4", 1005),
                          apk("0.10.5", 1005, "invalid.package")):
            with self.subTest(candidate=candidate), self.assertRaises(ValueError):
                compare("0.10.5", apk("0.10.4", 1004), candidate, signer("a"), signer("a"))
    def test_reject_key_change_or_missing_certificate(self):
        for candidate in (signer("b"), ""):
            with self.subTest(candidate=candidate), self.assertRaises(ValueError):
                compare("0.10.5", apk("0.10.4", 1004), apk("0.10.5", 1005), signer("a"), candidate)
    def test_reject_equal_or_newer_previous(self):
        for old in (apk("0.10.5", 1005), apk("0.10.6", 1006)):
            with self.assertRaises(ValueError):
                compare("0.10.5", old, apk("0.10.5", 1005), signer("a"), signer("a"))
    def test_bad_version(self):
        for version in ("0.10.100", "0.010.5", "0.0.0", "v0.10.5"):
            with self.assertRaises(ValueError):
                version_code(version)
    def test_multiple_signers(self):
        self.assertEqual(certs(signer("a") + "\n" + signer("b").replace("#1", "#2")), {"a"*64, "b"*64})

if __name__ == "__main__":
    unittest.main()
