# EMQX TLS certificates (Linux)

Generated automatically by `backend/scripts/setup-linux.sh`.

Files expected by EMQX and `setup-emqx-auth.mjs`:

| File | Purpose |
|------|---------|
| `cert.pem` | Server certificate |
| `key.pem` | Private key |
| `cacert.pem` | CA certificate (devices trust this) |

Copy `cacert.pem` to `Attachment/mqtt-ca-cacert.pem` for firmware handover.

**Do not commit private keys to git.**
