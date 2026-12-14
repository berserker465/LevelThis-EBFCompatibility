# Changelog

## 1.1.1 — 14/12/2026

- Fixed maximum body-part HP not increasing after levelling up due to Elite Bionics Framework caching outdated HP values.
- EBF's HP cache is now refreshed for the affected pawn whenever its health level changes, preserving normal caching behaviour.

## 1.1.0 — 13/12/2026

- Added a configurable maximum XP requirement per level.
- Supports both Simple and Compound Levelling.
- The XP ceiling applies equally to all pawns, regardless of species.
- Disabled by default to preserve the original levelling behaviour.

## 1.0.0 — 12/12/2026

- Initial standalone release for RimWorld 1.7.
- Fixed the incorrect current HP display and health calculation for body parts affected by Elite Bionics Framework when used alongside Level This! (Continued).
- Redirected the maximum-HP lookup to EBF's public API using Harmony, without modifying or redistributing either required mod.
- Preserved the original health levelling and injury calculations.
- Declared the required mods and load-order constraints.
