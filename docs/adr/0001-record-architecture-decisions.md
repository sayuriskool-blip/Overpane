# 0001 — Record architecture decisions

- **Status:** Accepted
- **Date:** 2026-11-02

## Context
This project will be built over many sessions, mostly by AI coding agents. If the reasons behind decisions aren't written down, later sessions argue settled choices again or slowly drift away from them.

## Decision
We use lightweight ADRs in `docs/adr/`. Any decision that would be expensive to reverse gets an ADR before or alongside the code. Examples: a new dependency, a process boundary, a rendering technique, a persistence format.

## Consequences
Agents must read the ADR index before changing the architecture (see `AGENTS.md`). Changing a decision requires a new ADR that supersedes the old one.
