# Starfall · 2026-12-15

Read [README.md](README.md) and [the verification record](docs/testing.md). The original brief is Unity-RPG-Codex-Prompt.md. The Unity project is at the repository root. All four milestones have implementations. Use silent automation for this user. Pass `-noaudio` to Unity and `-mute` to ordinary Starfall players. QA never plays audio.

## Last verified

- Unity 6000.7.0f1, Linux Mono. `bash tools/unity.sh check` passed the 24-prefab audit, 38.5 s tutorial simulation, locked dashes, death and reset, three CLI hashes and six generated races. `bash tools/unity.sh play` passed a keyboard-driven Play Mode run in 33.620 s including upgrade, switch, exit and retry.
- `bash tools/check.sh` with .NET 10.0.301, Go 1.26.4, PostgreSQL 17.6, the self-contained generator and NumPy passed. 1,000 seeds solved both orders with zero failures, retries, fallbacks or duplicate layouts. 24 damaged fixtures rejected. Audio files passed signal and loop checks.
- Linux release and QA builds passed. Keyboard seed entry and disconnected weekly status verified in the final package. Native weekly seed 42 reached the portal at 157,800 ms, confirmed a duplicate submission and personal rank. The temporary API and PostgreSQL were stopped. The leaderboard remains provisional. Silent QA passed virtual gamepad and multitouch input, five restarts and rendered captures. See [gallery](docs/gallery).
- Linux software rendering reached 32.37 FPS on the Light profile at 1280 × 720. Human pacing, hardware performance, physical controllers, phones, signing and non-Linux builds remain unverified. Podman failed to create its user namespace. Native integration tests passed and the Compose definition validated.

## Next

The [revised Sunfall study](docs/concepts/sunfall/README.md) combines the Eclipse mage, Cinder Vigil warrior and Sunfall archer from the [first pass](docs/concepts/first-pass/README.md). It is a concept for review. Character selection and distinct class abilities are planned for a later pass. The playable build still uses the original mage.

Run `bash deployment/local.sh` on a host with a working Docker Compose engine and repeat the weekly test with a disposable database. Install the remaining platform modules, run the [platform checklist](docs/testing.md) and tune mobile performance from device measurements. No external deployment or publishing was performed.
