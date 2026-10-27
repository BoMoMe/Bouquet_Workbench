# MG geometry optimization

The optimization caches dimension-specific line paths, line masks and ordered two/three-flower placement templates. Occupancy, parent intersection and endpoint expansion use 64-bit masks. Cached arrays are treated as immutable. The candidate order remains the original endpoint/middle enumeration order, so RNG consumption, biases, DFS traversal, middle removal, terminal selection and node limits are unchanged. The cache contains geometry only; it does not cache or substitute generated boards.

## Measured comparison

Debug builds on this machine, seeds 0–5 for each board size, 200,000 construction nodes, 60-second chain deadline, one warm-up, direct generator calls. HTTP, saving and rendering excluded; final fillers included. The deadline was raised for the comparison so wall-clock truncation would not obscure behavioral equivalence.

| Board | Mean before | Mean after | Speedup | Allocated bytes reduction |
| --- | ---: | ---: | ---: | ---: |
| 5×5 | 26.8 ms | 15.2 ms | 1.76× | 53.1% |
| 6×6 | 3215.4 ms | 465.2 ms | 6.91× | 92.8% |

All 12 full output fingerprints match after excluding only elapsed time and the analysis computation timestamp. This includes cells, solution, entire construction history, search counters, filler decisions and diagnostics. Results are a small local benchmark, not a production-device performance guarantee. Allocated bytes measure cumulative allocation, not retained memory.

At a short wall-clock deadline, faster execution can explore more nodes before the same deadline; this may improve the retained result without changing generation rules. Node-bounded comparisons preserve exact outputs.

## Reproduction

- `python Tools/benchmark_manual.py --output Docs/mg-performance-optimized.json`
- `python Tools/verify_manual_geometry.py` compares ordered candidates and endpoint expansion against the committed pre-optimization implementation at `eb74ec3` over randomized 5×5/6×6 states.
- `python Tools/verify_manual_chain.py`
- `python Tools/verify_manual_islands.py`

Raw benchmark samples: `mg-performance-baseline.json` and `mg-performance-optimized.json`.
