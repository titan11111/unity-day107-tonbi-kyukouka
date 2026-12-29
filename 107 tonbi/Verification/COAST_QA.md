# Coastal Unity verification

2026-12-29 08:40:22

Result: PASS

- [x] Coastal scene and feathered kite references survive scene load
- [x] 18 food targets remain available
- [x] All 12 imported sound clips load successfully
- [x] Gliding wings have a broad span
- [x] Diving retains a visible swept wing silhouette
- [x] Perching folds the wings alongside the body
- [x] Capture pose opens the wings and extends the legs
- [x] Perched bird keeps its beak level

Measured local spans: glide=8.24, dive=5.45, perch=1.24, capture=3.72
- [x] Start resets score, food count, HP and time
- [x] Player start unlocks ambience and action sounds
- [x] No mesh has NaN/Infinity vertices 
- [x] Descending onto a roof lands the bird on it
- [x] Standing on a roof: lowest feather/foot is at the roof surface (0.01 m)
- [x] Tokotoko walking on a roof never sinks (worst 0.01 m, hover max 0.01 m)
- [x] Flap lifts off from the roof
- [x] Pulling back close to the sand lands the bird on the beach
- [x] Walking on sand keeps the feet on the ground (0.01 m)
- [x] Flap lifts off from the sand
- [x] Fish school is alive in the sea
- [x] Fish school can be queried
- [x] A flight segment crossing food awards a theft
- [x] The same food cannot score twice
- [x] Time limit ends the run
- [x] Retry restores a fresh run

Editor checks only. iPhone and WebGL device behavior are separate verification steps.
