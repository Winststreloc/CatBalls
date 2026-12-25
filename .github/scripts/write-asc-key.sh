#!/usr/bin/env bash
# Checks the ASC_KEY_P8 variable and writes it as a key file to the path in $1. Never prints the key.
# Accepts the .p8 text, the same text on one line or without its BEGIN/END lines, or the file in base64.
set -euo pipefail
umask 077
python3 - "$1" <<'PY'
import base64, os, re, sys

text = os.environ["ASC_KEY_P8"].replace("\\n", "\n")
for _ in range(2):
    body = re.sub(r"-----[^-]*-----|[^A-Za-z0-9+/=]", "", text)
    try:
        raw = base64.b64decode(body, validate=True)
    except ValueError:
        raw = b""
    if not raw.startswith(b"-----BEGIN"):
        break
    text = raw.decode("ascii", "ignore")
if raw[:1] != b"\x30":
    sys.exit("::error::ASC_KEY_P8 is not a key. Open the AuthKey .p8 file in a text editor and paste all of its text into the secret.")
lines = re.findall(".{1,64}", base64.b64encode(raw).decode())
with open(sys.argv[1], "w") as f:
    f.write("\n".join(["-----BEGIN PRIVATE KEY-----", *lines, "-----END PRIVATE KEY-----", ""]))
PY
openssl pkey -in "$1" -noout 2>/dev/null || {
  echo "::error::ASC_KEY_P8 is incomplete or damaged. Paste all of the AuthKey .p8 file's text into the secret again."
  exit 1
}
