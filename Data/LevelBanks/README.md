# Bouquet prebuilt level banks

**Delivery target: `progression-v2/`, 7,000 boards.** `progression-v1/` is the superseded nine-configuration request and generation checkpoint; preserve as research provenance, not a second shipping pack. Valid boards were reused in v2. Do not import both banks into the game.

| Folder under progression-v2 | Size | Intended role | Chain stage | Types | Target |
| --- | --- | --- | --- | --- | ---: |
| 5x5-relief-2a-6types | 5×5 | Relief | 2A | 6 | 1,000 |
| 5x5-steady-2a-5types | 5×5 | Steady | 2A | 5 | 1,000 |
| 6x6-relief-2a-8types | 6×6 | Relief | 2A | 8 | 1,000 |
| 6x6-steady-2a-6types | 6×6 | Steady | 2A | 6 | 1,000 |
| 6x6-challenge-2b-6to8types | 6×6 | Challenge | 2B | Random 6/7/8 per board | 1,000 total |
| 7x7-steady-2a-8types | 7×7 | Steady | 2A | 8 | 1,000 |
| 7x7-challenge-2b-8types | 7×7 | Challenge | 2B | 8 | 1,000 |

Every family enables island, final-cell and pocket fillers, uses diagonal biases 0.75 for seed/chain, group-size bias 0.5, minimum groups four (subject to MG's type-count floor), 200,000 chain construction nodes, 60-second safety deadline and existing pocket-search budget. Only fully filled outputs with the requested actual type count are accepted. The mixed 6×6 challenge chooses its type count deterministically from the seed, with no per-type quota; imported earlier valid 6/7/8 candidates preserve actual request provenance.

**Roles/styles are provisional configuration tags, not human-calibrated guarantees.** In particular 5×5 relief/steady and comfortable 6×6 families are candidate populations, not claims every member has the same difficulty. Some decoy-heavy puzzles can be enjoyable; style candidates do not pretend to measure decoy severity. Keep all observed per-board outcomes rather than blindly trusting the folder name.

## Logistics

- `manifest.json`: bank status, source hash, target counts, configurations and executor metadata. Only `Complete` means the final audit passed.
- `<configuration>/boards/mg-<fingerprint>.json`: one portable board definition per file, no Unity or generator runtime dependency.
- `<configuration>/index.json`: compact inventory with file paths, IDs, seeds, solution lengths and SHA-256 file hashes; mixed-family actual type distribution is also recorded.
- `<configuration>/progress.json`: resumable seed reservation, acceptance and rejection counters.
- `<configuration>/rejected-seeds.jsonl`: skipped partial layouts, failed candidates, geometry duplicates, type mismatches or generator exceptions. Rejections are not levels. No malformed/error result is accepted.

Do not count duplicate layouts as content variety. The entire delivered bank deduplicates the canonical board under all rotations/reflections and first-occurrence type relabeling. Cosmetic recolors therefore cannot inflate counts. IDs are based on this canonical fingerprint and are stable across export order. Parallel duplicate acceptance can choose a different equivalent source seed on a fresh run; the saved request and source fingerprint remain exact provenance of the accepted content.

## Solver/hint contract

Each board stores row-major local integer types (`0` empty), dimensions, local-type count, exact clearing cuts and independent verification metadata. Certificates are valid, **not necessarily optimal**. Do not use reference cut length as a proven minimum or punish a player for finding a shorter route.

`hintSupport.states` caches each reference-path occupancy mask, safe cut, exact removed cells, resulting mask and remaining reference cuts. Masks are hex strings to avoid JavaScript's numeric precision limit. Only use a cached hint when both the board geometry/type mapping fingerprint and current occupancy match. These are reference-path hints, not a complete strategy table. For an alternative player state, use the bounded game solver; unknown is not unsolvable. Never blindly advance a reference index after an alternative cut. Super Undo should first test the current state and rewind only when it is proven stuck, reusing verified saved states where available.

Metrics include initial distinct legal removal sets, cuttable types, per-type counts/imbalance, certificate diagonal/count statistics, base-chain group count and search-budget flags. `analysis.certificateRelativeGeometry` preserves the existing chain/dependency analysis; it describes the reference certificate, not forced player ordering. No human difficulty score is fabricated.

Gameplay type identities must map injectively to visually distinct accessible flowers when integrated into the game. Do not modulo-map eight types into six images or allow cosmetic ownership to invalidate a board. This pack contains no sprites, economy state, stars or production progression assignments.

## Generate, resume and audit

Requires Python standard library and installed .NET 8; no Unity, web server or external packages. The headless host directly compiles existing workbench domain/generation code. It does not create another generator implementation.

```text
dotnet build Tools/LevelBankHost/LevelBankHost.csproj -c Release --ignore-failed-sources
python Tools/generate_level_bank_7k.py
python Tools/verify_level_bank.py
python Tools/verify_level_bank_format.py
```

Generation resumes accepted JSON files and seed checkpoints. Do not run multiple batch executors against the same bank folder. Source/config hashes prevent silently mixing generation revisions. The parallel executor uses sixteen independent .NET processes and one synchronized Python acceptance owner; it records executor source separately while preserving original MG source hashes. Stop/resume may leave reserved seeds untested; gaps are acceptable, reused or mixed board definitions are not. A changed source/config requires a distinct bank version.

The old `generate_level_bank.py` / `generate_level_bank_parallel.py` record the initial 9,000-board request and must not be used to resume the final 7,000-board delivery. Raw source construction timelines are not shipped per board; compact reference geometry analysis and full seed/settings provenance are retained for authoring diagnostics.

## Repository storage

The complete authoring banks are stored losslessly in `authoring-banks.zip`. The playtest pages load their own runtime data. To restore the authoring files in a fresh checkout, run `python -m zipfile -e Data/LevelBanks/authoring-banks.zip Data/LevelBanks` from the Workbench root. Only run extraction in a fresh checkout or an empty destination so local edits are preserved. The restored folders and the local backup are ignored by Git.
