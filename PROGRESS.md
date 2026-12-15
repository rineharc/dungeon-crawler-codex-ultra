# Starfall · 2026-12-15

Read [README.md](README.md) and [the verification record](docs/testing.md). The original brief is Unity-RPG-Codex-Prompt.md. The Unity project is at the repository root. All four milestones have implementations. Use silent automation for this user. Pass `-noaudio` to Unity and `-mute` to ordinary Starfall players. QA never plays audio.

## Sunfall art pass

Branch `codex/character-art-directions` now implements [Sunfall with the Eclipse mage](docs/gallery/sunfall/sun-gate.png). The mage is the only playable class. Her skinned constellation mantle, crescent, moonstone and casting animation use the existing simulation. The Sun Gate, arcade, props, paving, lighting, title and HUD follow the [revised concept](docs/concepts/sunfall/README.md). See [art sources](docs/art.md), [close view](docs/gallery/sunfall/court-detail.png) and [test notes](docs/testing.md). The warrior, archer and class selection are deferred for review.

Unity verified 24 room prefabs, three textures, three shaders, the 38.5-second tutorial simulation and six seeded completions. The keyboard Play Mode run reached the portal in 33.637 seconds and retried. Linux QA verified one animated mage on entry and after five restarts, virtual gamepad and multitouch controls. Light averaged 31.94 FPS over 90 frames at 1280 × 720 on llvmpipe. The portable generator, Go and silent WAV checks passed. No server, trial rules or audio changes.

The refreshed Linux release is in `Builds/Linux/Starfall.x86_64` and `Builds/Starfall-Linux-x86_64.tar.gz`. The muted 1600 × 900 launch from this checkout reached First Light and opened the route map for seed 42.

## Original release verification

- Unity 6000.7.0f1, Linux Mono. `bash tools/unity.sh check` passed the 24-prefab audit, 38.5 s tutorial simulation, locked dashes, death and reset, three CLI hashes and six generated races. `bash tools/unity.sh play` passed a keyboard-driven Play Mode run in 33.620 s including upgrade, switch, exit and retry.
- `bash tools/check.sh` with .NET 10.0.301, Go 1.26.4, PostgreSQL 17.6, the self-contained generator and NumPy passed. 1,000 seeds solved both orders with zero failures, retries, fallbacks or duplicate layouts. 24 damaged fixtures rejected. Audio files passed signal and loop checks.
- Linux release and QA builds passed. Keyboard seed entry and disconnected weekly status verified in the final package. Native weekly seed 42 reached the portal at 157,800 ms, confirmed a duplicate submission and personal rank. The temporary API and PostgreSQL were stopped. The leaderboard remains provisional. Silent QA passed virtual gamepad and multitouch input, five restarts and rendered captures. See [gallery](docs/gallery).
- Linux software rendering reached 32.37 FPS on the Light profile at 1280 × 720. Human pacing, hardware performance, physical controllers, phones, signing and non-Linux builds remain unverified. Podman failed to create its user namespace. Native integration tests passed and the Compose definition validated.

## Next

Review First Light on a hardware GPU with Detailed graphics. Confirm the mage's silhouette while turning, the gate approach, and readability of the ability warnings. Keep new work on feature branches.

Run `bash deployment/local.sh` on a host with a working Docker Compose engine and repeat the weekly test with a disposable database. Install the remaining platform modules, run the [platform checklist](docs/testing.md) and tune mobile performance from device measurements. No external deployment or publishing was performed.
