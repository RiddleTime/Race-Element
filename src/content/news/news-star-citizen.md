---
title: Star Citizen, and a HUD built from instructions
slug: star-citizen-hud-from-instructions
description: Race Element now reads Star Citizen telemetry, and the first HUDs prove anyone can add one with a few clear sentences.
date: 2026-12-20
type: news
---

# Star Citizen support
With 2.9.2.0, Race Element reads Star Citizen's local game telemetry. Enable Game Telemetry in the game options (FOIP), paste the passphrase in Settings -> Games -> Star Citizen, and the app picks up your ship and player data. Two HUDs ship with it: Player Vitals, and Travel Time, which shows your quantum destination, ETA, distance to destination and current location. A raw LocalShipData viewer sits in the Pitwall section for the curious.

# Anyone can add a HUD
Travel Time started as a handful of plain sentences: show it during quantum travel, add the distance to destination, abbreviate metres where necessary, let me choose between the game's MM/GM and astronomical units, and cache the bitmaps properly. That was the whole brief. No shader work, no 3D engine — a HUD here is cached sprites over your desktop, and the game data is already mapped and waiting. If you can write down what you want to see and where it comes from, you can get a HUD built.

# What's next
The telemetry surface is wide: weapons, power, shields, contracts, environment. If there's a readout you keep alt-tabbing for, it's probably a candidate.