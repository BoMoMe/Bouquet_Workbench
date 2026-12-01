# Prebuilt progression trial

Open /playtest/prebuilt-progression/. Separate browser storage key bouquet.prebuilt-progression.v1 preserves previous experiments. Reads a static copy of the optimized progression-v1 bank: 7,000 boards, seven configurations; never calls generation. Source bank remains authoritative offline.

Starts with 6x6 relief (8 types). Retains trial-v2 cadence: varied steady sizes, a challenge after three completed boards since the last challenge, and one relief after challenge or substantial struggle. This is an experimental baseline, not the final adaptive design; rapid-clear escalation and style preference learning are not implemented. Challenges rotate 6x6 type counts 8/7/6; every fourth challenge is 7x7 with 8 types. The 5x5 steady family has five types as authored in the bank.

Selection is random among unseen filename identities within the chosen configuration; mixed challenge payloads are filtered by exact type count. Exhaustion is explicit, not recycled or regenerated. Board certificate is replayed before presentation. Existing current board survives reload. Records include board identity/revision in the filename stem, configuration, index hash, policy decision/reason, active time, cut intervals, wrong moves, assistance, rating and solution deviation. Settings remain blind during play. Next starts the timer; pause hides the board. Existing global 180-second interstitial simulation remains enabled. Export records before clearing browser storage.

Validation: JavaScript syntax; policy rollout and exact bank inventory checks. Full interactive browser play validation is pending.

The web copy uses .bin extensions for static-server MIME support; payload and filename identity/revision are unchanged.
