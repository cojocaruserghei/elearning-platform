# Local-network access

Use this computer as the server and teacher/admin sign-in point, and let another computer on the same
network sign in as a student, with camera, microphone, chat and documents.

## Why HTTPS

Browsers allow the camera and microphone only on `https://` pages or `localhost`, and the refresh-token cookie
is `Secure`. A student on another computer therefore can't use `http://<this computer>:5173`. A Caddy container
(`compose.yaml`, profile `lan`) serves everything over HTTPS with certificates from its own local CA:

| Address | Goes to |
|---------|---------|
| `https://<LAN_IP>:8443` | The web app (Vite on the host). Vite forwards `/api` and `/hubs` to the API on `127.0.0.1:5253`. |
| `wss://<LAN_IP>:7443` | LiveKit signalling. |
| `https://<LAN_IP>:9443` | RustFS, for signed download and playback links. |
| `<LAN_IP>:7881/tcp`, `<LAN_IP>:7882/udp` | LiveKit media, directly. |

The page and the API share one origin, so the API needs no CORS entry for it, and the sign-in cookie works.
Postgres, Redis, Mailpit, ClamAV and the API itself stay on this computer only.

## One-time setup on the server computer

1. Find this computer's address on the network (`ipconfig`, the Wi-Fi or Ethernet adapter's IPv4 address) and
   set it in the root `.env`:

   ```text
   LAN_IP=192.168.0.193
   ```

   A DHCP reservation in the router keeps the address from changing.

2. Tell the API the public addresses, in its user secrets (per machine, never in `appsettings*.json`):

   ```powershell
   $ip = '192.168.0.193'
   dotnet user-secrets set LiveKit:PublicUrl "wss://${ip}:7443" --project src/EducationPlatform.Api
   dotnet user-secrets set Storage:S3:PublicServiceUrl "https://${ip}:9443" --project src/EducationPlatform.Api
   dotnet user-secrets set Storage:CorsOrigins:1 "https://${ip}:8443" --project src/EducationPlatform.Api
   dotnet user-secrets set Email:PublicBaseUrl "https://${ip}:8443" --project src/EducationPlatform.Api
   dotnet user-secrets set Notifications:ApiPublicBaseUrl "https://${ip}:8443" --project src/EducationPlatform.Api
   ```

   `LiveKit:PublicUrl` is the address browsers get for LiveKit; the API itself keeps using `LiveKit:Url`.

3. Start the services with the proxy, then the API and the web app as usual:

   ```powershell
   docker compose --profile lan up -d
   ```

4. Export Caddy's root certificate (it stays the same while the `caddy_data` volume exists):

   ```powershell
   docker cp education-platform-caddy:/data/caddy/pki/authorities/local/root.crt infra/caddy/caddy-local-root.crt
   ```

   The file is git-ignored. It is a public certificate, but anyone who has Caddy's private key (in the
   `caddy_data` volume) could issue certificates your computers trust, so keep that volume on this machine.

5. If the student computer can't connect, allow the ports in Windows Firewall (as administrator). Docker
   Desktop's own rule usually covers them on a Private network:

   ```powershell
   New-NetFirewallRule -DisplayName 'Education Platform LAN (TCP)' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 8443,7443,9443,7881 -Profile Private
   New-NetFirewallRule -DisplayName 'Education Platform LAN (UDP)' -Direction Inbound -Action Allow -Protocol UDP -LocalPort 7882 -Profile Private
   ```

## On every computer that connects (server included)

Trust Caddy's root certificate once. On Windows (current user, Windows asks to confirm):

```powershell
Import-Certificate -FilePath .\caddy-local-root.crt -CertStoreLocation Cert:\CurrentUser\Root
```

Chrome and Edge use the Windows store; restart the browser afterwards. Firefox has its own store
(Settings → Privacy & Security → Certificates → View Certificates → Authorities → Import). On macOS, open the
file in Keychain Access, add it to the login keychain and set it to "Always Trust".

Then open `https://<LAN_IP>:8443`. The teacher can keep using `http://localhost:5173` on the server computer.
LiveKit and file links still use the HTTPS addresses, so trust the certificate there too.

## When the address changes

Update `LAN_IP` in `.env` and the user secrets above, run `docker compose --profile lan up -d` (Caddy issues a
certificate for the new address from the same CA, and LiveKit advertises the new address), and restart the API.

## Notes

- Without `LAN_IP`, LiveKit chooses its own address and only this computer can join, as before.
- Recording (egress) still loads the layout page from `http://host.docker.internal:5173`. With `LAN_IP` set,
  egress reaches LiveKit's media through `LAN_IP`; check a recording after changing the address.
- The API reads the scheme and client address from `X-Forwarded-Proto` and `X-Forwarded-For`, trusting only
  proxies on this computer, so absolute links it builds (recording playlists) keep `https://` behind Caddy.
  Restart the API after pulling this change.
- Swagger and the jobs dashboard stay on `http://localhost:5253` on the server computer.
