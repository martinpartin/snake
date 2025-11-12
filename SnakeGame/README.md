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

## Struktur
```
Game/SnakeEngine.cs  -> Spilllogikk (posisjoner, score, fart)
Pages/Home.razor     -> UI + timer + JS interop
wwwroot/js/game.js   -> Tegning og input
wwwroot/index.html   -> Laster game.js
```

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
