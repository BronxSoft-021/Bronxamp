# Bronxamp server (daljinski pregled i komande)

Mali ASP.NET servis u Docker-u, po specifikaciji „UnderGRAND Radio • Daljinsko upravljanje emitovanjem“.
Računar za emitovanje i telefoni sami otvaraju vezu ka njemu (WSS); zvuk ne prolazi kroz server.

## Postavljanje na VPS
1. DNS: poddomen (npr. `radio.example.com`) na adresu VPS-a.
2. Ovaj folder na server, pa `cp .env.example .env`.
3. `docker compose up -d --build`
4. Postojeći reverse proxy (WordPress već drži 80 i 443) prosledi poddomen na `127.0.0.1:8787`, sa HTTPS-om i WebSocket Upgrade-om,
   bez keširanja i sa timeout-om dužim od 60 s. nginx:

       location / {
           proxy_pass http://127.0.0.1:8787;
           proxy_http_version 1.1;
           proxy_set_header Upgrade $http_upgrade;
           proxy_set_header Connection "upgrade";
           proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
           proxy_read_timeout 75s;
       }

   Ako proxy ne postoji (80 i 443 slobodni): `docker compose --profile caddy up -d --build`.
5. Provera: `curl --fail https://radio.example.com/api/v1/health`

## Token računara i nalozi
    docker compose exec bronxamp dotnet BronxampServer.dll host-token new studio
Token se vidi samo tada; upisuje se u Bronxamp (Podešavanja → Opšte). Po jedan za svaki računar.
    docker compose exec bronxamp dotnet BronxampServer.dll host-token list
    docker compose exec bronxamp dotnet BronxampServer.dll host-token revoke studio
Nalozi se prave iz programa (dugme „Telefoni…“). Sa servera:
    docker compose exec -it bronxamp dotnet BronxampServer.dll admin neko@primer.rs
    docker compose exec bronxamp dotnet BronxampServer.dll users
    docker compose exec bronxamp dotnet BronxampServer.dll remove-user neko@primer.rs

## Kopija, vraćanje, nova verzija
- Server sam pravi dnevnu kopiju u `/data/backup` (poslednjih 14). **Kopiju držati i van VPS-a:**
  `docker compose cp bronxamp:/data/backup ./kopije`
- Ručno: `docker compose exec bronxamp dotnet BronxampServer.dll backup /data/rucna.db`
- Vraćanje: `docker compose stop bronxamp`, zatim
  `docker compose cp ./kopije/bronxamp-GGGG-MM-DD.db bronxamp:/data/bronxamp.db`,
  obrisati `bronxamp.db-wal` i `bronxamp.db-shm` ako postoje, pa `docker compose start bronxamp`.
- Nova verzija: prvo kopija, zamena fajlova, `docker compose up -d --build`. Povratak: stari fajlovi i kopija od pre izmene.

## API (`/api/v1`)
| Metod | Putanja | Ko |
|---|---|---|
| GET | /health | svi |
| POST | /auth/login `{email,password,device}` | ograničeno na 5 promašaja u minutu |
| POST | /auth/refresh `{refreshToken}` | token se menja; stari važi još minut |
| POST | /auth/logout | prijavljen |
| GET | /me, /state, /commands/{id} | prijavljen (Bearer) |
| GET | /audit?cursor= | admin |
| GET, PUT, DELETE | /admin/users[/{email}] `{password,role}` | token računara |
| GET, DELETE | /admin/devices[/{id}] | token računara |
| WS | /ws | prva poruka `{"type":"auth","token":…}`; računar dodaje `"kind":"host","busy":…` |

Uloge: `admin`, `editor` (komande), `author`, `viewer` (samo gledanje).
Poruke: `state.snapshot`, `host.status`, `command.request` → `command.accepted` → `command.execute` → `command.result`.

## Razlike u odnosu na specifikaciju
- Komande: samo PLAY, PAUSE i STOP. SKIP, FADE_OUT i SET_VOLUME program ne nudi (odluka urednika).
- Komande su u programu isključene dok se ne uključe u prozoru „Telefoni“.
- Nalozima se upravlja i iz programa (token računara), ne samo iz komandne linije.
- Nema push servisa: obaveštenja daje aplikacija dok drži vezu.
- Nema posebnog OpenAPI/JSON Schema fajla; ugovor je ova tabela i kod.
- Slika je probana na Docker Desktop-u (25. 12. 2026.): healthy, komanda prolazi, podaci preživljavaju restart. Na VPS-u još nije.
