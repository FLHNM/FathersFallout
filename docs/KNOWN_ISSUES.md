# Known issues & what's being worked on

Update 30 (alpha). Already known - no need to report these unless you have new details.

## Known issues

| Area | What you'll see |
| --- | --- |
| Steam join | Works between two PCs in our tests. If it fails for you, use **BY IP** and please [report it](https://github.com/FLHNM/FathersFallout/issues/new?template=bug_report.yml). |
| New characters | Co-op starts only after your character has left Vault 111. Saves from the pre-war intro won't connect: leave the vault, save, and load that save. Since Update 30 the launcher warns when you pick a level 1 save in Vault 111. |
| Faces | Other players see a close match of your face picked from the game's people (same hair and beard), not your exact face. Since Update 29 only clean faces are used (no more bleeding necks or black faces). |
| Power armor | Entering power armor has been tested with a simulated second player, not yet across two PCs. |
| Aiming up/down | Shown by the other player bending at the waist - shots go where they aim, but it doesn't use the game's full aim animation, so it can look stiff. |
| Time of day | If the other player's sky or time looks different from the host's, the joining player can press **Sync time with host** in the F1 menu. |
| Sliding | Since Update 21 a body whose walk stops playing restarts it by itself, usually within a second. A short slide can still happen now and then. |
| Companions | Shared since Update 23: the other players see a copy of your companion. If the other player's world has that same NPC standing nearby (their Piper in Diamond City while your Piper follows you), you only see your own Piper there. |
| Far-away NPCs | Guests with a lower view distance (`uGridsToLoad`) see fewer of the host's NPCs far away. Close by, everyone sees the same people. |
| Quest catch-up | Since Update 27 a guest who joins catches up on every stage the host has done, in order (earlier versions only moved to the host's current stage and skipped what earlier steps did). Gates and doors match the host's since Update 22. Tested with a simulated second player, not yet across two PCs. |
| New in Update 25 | Voice chat, power wires, settler jobs, guests' quest progress and quest buttons pressed by a guest have been tested with a simulated second player, not yet across two PCs. |
| New in Update 26 | Join Game from the Steam friends list and NPC dialogue for the other players are new: please report anything odd. NPC dialogue works since Update 26.1 (26.0 could crash when NPCs talked), tested with a simulated second player, not yet across two PCs. A game Steam starts by itself has no F4SE, so start the game from the launcher first. |
| New in Update 27 | Deaths from fire, poison and bleeding now match on every screen, essential characters can't be killed by another player's shots, NPC dialogue is shared with subtitles off too, and late joiners catch up on every quest stage. Tested with a simulated second player, not yet across two PCs. Talking to Piper at Diamond City's gate as the guest hasn't been tested yet. |
| New in Update 28 | **Dedicated server** (launcher: HOST → DEDICATED SERVER): players join it by IP only (Steam join needs a host's game), and in campaign co-op someone's game still runs the shared world - the first player in, or the world owner if one is set. Tested on one PC with a simulated player, not yet with two real games on one server or Wars in game. Friendly fire is now off by default in campaign co-op. **Teleport to host** (F1) is campaign only. |
| New in Update 29 | **Down, not dead**: the hit that would kill you puts you down, a friend revives you by crouching beside you for 3 seconds, or pick **RESPAWN AT HOST** / **LOAD LAST SAVE** / wait. Reviving needs Update 29 on both sides; switch it off in F1 > Sync. Unlocks (lockpick, key, terminal, quest) now reach every player and the server remembers them. The launcher tells you why the game didn't start. Wars: portable camp, respawn at your last bed, loot bag directions, crew revives. Tested with a simulated second player, not yet across two PCs. |
| New in Update 30 | Setup only, nothing changes in play. The launcher says what's wrong when INSTALL fails (started from inside the zip, the exe moved out of its folder, a file removed by an antivirus, F4SE or Address Library in the wrong folder or an old version). Joining the wrong mode or a different update now says so in plain words. SHARE LOG adds the launcher's system check and F4SE's log, and works before the game ever started. The two new in-game messages haven't been seen in a real join yet. |
| Wasteland Wars | Experimental. Survival mode, random starts and the latest squad changes have only been tested on one PC so far. Diamond City's gate stays shut and the town is empty. Your death bag is only in your own game, and what you build may not show for other players yet. Squads spread out when they spawn and set off, but still camp close together. The DLC islands aren't in it. |
| Voice chat | Uses the Windows default microphone. If nobody hears you: F1 → Voice chat → **hear myself** and the mic meter, then your default recording device in Windows Sound settings. |
| Random encounters | The small radiant quests that pop up on the road belong to the host's game; guests see the creatures and people, but not those quests in their log. |
| Mods | Different plugin lists work since Update 20, but things from a mod only one player has don't show for the others (a message on connect names those mods). Overhaul mods can still make the games disagree. |
| GOG | Not tested yet. IP join only. |
| Players | Tested with 2 players. |
| Quitting | Since Update 28 an error while the game is closing is logged as "GAME CLOSED" - no need to report those. |
| Host leaving | Ends the session for everyone (guests keep playing in their own world). |

## Being worked on / planned

- Exact faces for other players (not just a close match).
- Smoother aiming animation (full aim pose instead of bending at the waist).
- Wasteland Wars: Diamond City as a town, wider-roaming squads, shared death bags.
- More than 2 players tested.
- GOG tested.

Have an idea? [Suggest it](https://github.com/FLHNM/FathersFallout/issues/new?template=feature_request.yml).
