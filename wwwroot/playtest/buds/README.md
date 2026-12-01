# Bud trial

Open /playtest/buds/ in the Workbench. The trial has 24 MG variants across 5×5, 6×6 and 7×7, with four buds per board in Paired buds and two in Match visible flowers. A cut checks the flowers exposed at the start of the move. Buds on collected tiles bloom after that cut and count toward clearing the board. Undo restores both layers.

The offline variant generator reads the compact bank and pairs bud tiles from different cuts of each MG reference solution. It adds a later cut for the revealed pair, then replays the entire solution with both layers. A candidate is accepted only if the replay clears the board. The resulting guarantee is one clearing route. The difficulty and quality of alternate routes still need playtesting.

Run python Tools/generate_bud_trial.py from the Workbench to rebuild the samples. The base generator and bank are unchanged. Unopened buds display a neutral question mark by default. Enable Show unopened bud colors and types to preview them. Once a bud opens, it always displays as a numbered flower. The board and undo history live in memory.

The Match visible flowers mode (?mode=visible-partners) has 24 separate variants. Each bud joins a distinct later cut with at least two matching flowers visible from the start. The recorded clearing route preserves those flowers until the bud opens. Players can cut them early and create a dead end. The same preview toggle applies. Rebuild with python Tools/generate_visible_partner_bud_trial.py.
