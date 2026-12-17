# Eclipside Quick Backend

Minimal local backend for fast testing of:

- server time sync
- deterministic mission assignment
- mission progress tracking
- mission claiming
- mission reroll
- gacha pulls with pity and wallet updates

## Run locally

```bash
cd D:\AstroApe\Eclipside\Assets\BackendQuick
npm run dev
```

Development mode binds to `127.0.0.1:8080` by default. It supports test wallets and client-reported mission progress. Use a separate storage directory when testing with throwaway data.

## Authenticated service mode

`npm start` requires `FIREBASE_PROJECT_ID`, Firebase Application Default Credentials and a dedicated `DATA_DIR`. Use a fresh data directory for authenticated accounts. Every private request requires a valid Firebase ID token. Account identity, starting wallet and pity come from the server, and synced profile changes are limited to display name and equipped characters the server says the player owns. Client-reported mission progress is rejected until verified results are implemented.

Gacha requests in this mode must include a unique `requestId` and reuse it when retrying the same pull. A replay returns the original reward outcome and the player's current account state. The service still uses a single-process JSON store and is intended for staging. It needs TLS termination, abuse limits and a transactional datastore before public use.

Unity only bundles the local server in Windows Development builds. The game-wide backend switch remains disabled while the online integration is incomplete.

## Test Flow

1. Create or load a player:

```bash
curl -X POST http://localhost:8080/player/init ^
  -H "Content-Type: application/json" ^
  -d "{\"playerId\":\"test-player\"}"
```

2. Get server time:

```bash
curl "http://localhost:8080/time-sync?playerId=test-player"
```

3. Get current mission state:

```bash
curl "http://localhost:8080/missions/state?playerId=test-player"
```

4. Push mission progress:

```bash
curl -X POST http://localhost:8080/missions/progress ^
  -H "Content-Type: application/json" ^
  -d "{\"playerId\":\"test-player\",\"statKey\":\"KILLS_REGULAR\",\"amount\":120}"
```

5. Claim a completed mission:

```bash
curl -X POST http://localhost:8080/missions/claim ^
  -H "Content-Type: application/json" ^
  -d "{\"playerId\":\"test-player\",\"missionId\":\"daily_easy_kill_120\"}"
```

6. Do a gacha pull:

```bash
curl -X POST http://localhost:8080/gacha/pull ^
  -H "Content-Type: application/json" ^
  -d "{\"playerId\":\"test-player\",\"bannerId\":\"arcane_meteorite\",\"pullCount\":1}"
```

## Notes

- Daily reset uses `00:00 UTC`.
- Weekly reset uses `Monday 00:00 UTC`.
- Missions are assigned deterministically per player and reset cycle.
- Local mission progress comes from the test client and is available only in development mode.
- Local state defaults to `data/store.json`.
