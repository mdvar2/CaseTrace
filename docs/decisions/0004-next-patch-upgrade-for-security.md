# 0004: Next.js 16.4.5 instead of the module's 16.4.1

**Date:** 2026-12-16

## Decision
CaseTrace uses Next.js 16.4.5 (and eslint-config-next 16.4.5). Every other frontend
version is copied exactly from my module project, RondiTrack.

## Options weighed
1. **Stay on 16.4.1**, the module version. `npm audit` reports seven advisories
   (GHSA-vvgp-ww4w-46vf, GHSA-pc58-hwjq-p385 and five others) affecting 16.0.0 to 16.4.4.
   CaseTrace will be deployed publicly, so known holes matter.
2. **`npm audit fix --force`**, which installs 16.5.2: a new minor version with new
   features, a bigger change than the fix needs.
3. **The smallest patched version, 16.4.5**: the same 16.4 line, outside the affected range.

## Chosen
Option 3. This is the same practice I followed in RondiTrack: versions are pinned exactly,
`npm audit` must report 0 vulnerabilities, and a package moves only to the smallest
patched version when an advisory requires it (RondiTrack's README moved Vitest from
4.1.11 to 4.1.12 for the same reason).

## Cost
- A small difference from the module's exact version, which the panel may ask about.
- Re-checked after the change: lint, build and `npm audit` all pass.
