# SnakeGame (Blazor WebAssembly)

Et enkelt Snake-spill bygget i C# / Blazor WebAssembly på ~60 minutter.

## Kjøre lokalt
```bash
cd SnakeGame
dotnet run
```
Åpne deretter URL-en som skrives ut (typisk `https://localhost:7293` eller tilsvarende).

## Spillet
- Piltaster styrer slangen.
- Spis rød mat for +10 poeng.
- Hastigheten øker hver 50 poeng (ned til minimum 60 ms per tick).
- Kollisjon med vegg eller egen kropp gir Game Over.
- Restart-knapp blir aktiv når spillet er dødt.

## Multiplayer (SignalR)
Multiplayer er lagt til via separat serverprosjekt `SnakeServer` + delt modellbibliotek `SnakeShared`.

### Starte lokalt
Åpne to terminaler:
```bash
# Terminal 1: Start server
dotnet run --project SnakeServer/SnakeServer.csproj --urls http://localhost:5079

# Terminal 2: Start klient
dotnet run --project SnakeGame/SnakeGame.csproj
```
Gå til `http://localhost:5025/multi` (port kan variere). Bruk Game ID (f.eks. `demo`) og navn. Del Game ID med andre for å bli med.

Server broadcaster state hvert 150 ms. Klient sender kun retning -> lav båndbredde.

### Azure Deploy (billig)
1. Deploy klient til Azure Static Web Apps (workflow eksempel tidligere).
2. Deploy server til Azure App Service (Free) eller Container Apps:
	- Bygg image (valgfritt) eller direkte publish: `dotnet publish SnakeServer/SnakeServer.csproj -c Release`.
	- Sett `WEBSITE_PORT=80` hvis nødvendig.
3. Klient: åpne `/multi?server=https://<din-server-host>` for å peke til produksjonsserver.

### Skalering og grenser
- Anbefalt 4–8 spillere per 30x30 grid.
- Øk `Width/Height` i `GameModels.cs` for større brett.
- For flere rom: ingen ekstra endring – nye Game IDs opprettes automatisk.

### Videre forbedringer
- Highscore per rom.
- Powerups (ghost, slow others).
- Race mode (først til 100 poeng).
- PWA (offline singleplayer + online multiplayer).

## Struktur
```
Game/SnakeEngine.cs  -> Spilllogikk (posisjoner, score, fart)
Pages/Home.razor     -> UI + timer + JS interop
Pages/Multi.razor    -> Multiplayer klient (SignalR)
wwwroot/js/game.js   -> Tegning og input
wwwroot/js/multi.js  -> Multiplayer tegning/input
wwwroot/index.html   -> Laster game.js
SnakeServer/         -> Server (SignalR Hub + game loop)
SnakeShared/         -> Delte modeller
```

## Azure deploy (samme resource group)
Eksempel på oppsett (erstatt navn om nødvendig):
```bash
az login
az group create -n snake-rg -l westeurope

# App Service plan (Free F1) for server
az appservice plan create -n snake-plan -g snake-rg --sku F1 --is-linux

# WebApp for server
az webapp create -n snake-server-xyz -g snake-rg -p snake-plan --runtime "DOTNET|8.0" --https-only true

# (Valgfritt) SignalR Service hvis senere skaleres
az signalr create -n snake-signalr -g snake-rg --sku Free_F1 --unit-count 1

# Static Web App for klient
az staticwebapp create -n snake-client-xyz -g snake-rg \
	--source . \
	--location westeurope \
	--output-location "SnakeGame/bin/Release/net10.0/publish/wwwroot" \
	--app-location "SnakeGame" \
	--branch main \
	--login-with-github
```
I etterkant: hent Deployment Token for Static Web App og Publish Profile for WebApp.

### GitHub secrets som trengs
| Secret | Beskrivelse |
| ------ | ----------- |
| AZURE_APP_PUBLISH_PROFILE | XML fra WebApp (Download publish profile) |
| AZURE_STATIC_WEB_APPS_TOKEN | Deployment token fra Static Web App |

Workflows lagt til i `.github/workflows/`:
- `server-appservice.yml`
- `client-staticwebapp.yml`

### Konfigurer klientens server-URL
Rediger `Pages/Multi.razor` og erstatt `https://snake-server-xyz.azurewebsites.net` med faktisk hostnavn. Eller bruk query param: `/multi?server=https://<webapp>`.

### Test etter deploy
1. Åpne Static Web App URL: `https://<static-site>.azurestaticapps.net/multi`
2. Skriv Game ID (f.eks. demo) og Join.
3. Del URL til andre – de kobler mot samme server.

### Kostnadsnotater
- Free tiers: Static Web Apps + App Service F1 + SignalR Free gir lav kost eller gratis.
- Oppgradering: Hvis CPU begrensning, oppgrader plan til B1 (betalt) eller flytt server til Container Apps Consumption.
- Preview .NET (10) støttes ikke på Free Linux runtime; bruk LTS (8.0). Ønsker du .NET 10, lag Docker container:
	```bash
	# Eksempel Dockerfile (multistage)
	FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
	WORKDIR /src
	COPY SnakeShared/ SnakeShared/
	COPY SnakeServer/ SnakeServer/
	RUN dotnet publish SnakeServer/SnakeServer.csproj -c Release -o /app/publish

	FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS run
	WORKDIR /app
	COPY --from=build /app/publish .
	EXPOSE 8080
	ENV ASPNETCORE_URLS=http://0.0.0.0:8080
	ENTRYPOINT ["dotnet","SnakeServer.dll"]
	```
	Deretter deploy til Azure Container Apps eller WebApp for Containers.


## Tilpasning
| Hva | Hvor | Tips |
| --- | --- | --- |
| Grid-størrelse | `SnakeEngine` ctor | Øk til f.eks. 32 for større brett |
| Start-fart | `SpeedMs` i `Restart()` | Lavere tall = raskere start |
| Fart-økning | `if (Score % 50 == 0)` | Juster terskel eller reduksjon |
| Farger | `game.js` | Endre `ctx.fillStyle` |

## Videre idéer
- Highscore lagret i LocalStorage (JS interop).
- Pause (mellomrom stopper timer midlertidig).
- Hindringer som genereres hver N nivå.
- Mobil-touch kontroller (swipe events).

## License
MIT (valgfritt) – legg til hvis dere ønsker.
