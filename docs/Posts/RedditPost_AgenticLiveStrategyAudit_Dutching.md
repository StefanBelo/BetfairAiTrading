---
title: "Reddit Post: I Asked an AI Agent to Audit My Live Bfexplorer Strategy and Re-Settle It as a Dutch"
aliases: ["Reddit Post: Agentic Live Strategy Audit and Dutching Simulation", "Agentic Live Audit Reddit Intro"]
type: post
tags: [automation, bfexplorer, dutching, fsharp, horse-racing, mcp, post, reddit, trading]
date: 2026-11-08
---

# Reddit Post: Agentic Live Strategy Audit → Dutching Counterfactual

## Reddit Post Version:

**Title:** I let an AI agent audit a *running* Betfair strategy, then re-settle the same races as a dutch. The single-runner cases were −41% ROI.

Hey r/\[CommunityName]! 👋

Short one, but it changed how I debug strategies.

I had Bfexplorer open with strategies live (JIB, Handicapper, NRS). Instead of exporting results to a CSV and analysing them later, I asked the agent two things:

> "Check the current data from the running strategy — and simulate what the results would be if we ran a dutching strategy instead."

## What actually happened 🤖

1. The agent read the live app over **MCP** — monitored markets, active strategies, stored data contexts, settled bet results.
2. It **wrote its own F# script** (`DutchSettlement.fsx`) that re-settles those same picks as dutches at `StartPrice`, split by number of runners covered.
3. It ran that script **inside the running application** using the MCP tool **Execute Console Script**.
4. It gave me back a table, named the losers, and found a hole in my entry criteria.

No manual script run. No copy-paste. Same conversation.

![Agentic live debugging: strategy running in Bfexplorer on the left, agent reading settlement data on the right](images/AgenticBfexplorerLiveDebugging.png)

## The numbers (25 bets, £100 staked per market) 📊

| Group | Bets | Won | Net | ROI |
| :--- | ---: | ---: | ---: | ---: |
| All bets | 25 | 9 | +146.47 | +5.9% |
| **Real dutches (2+ runners)** | 20 | 8 | **+352.47** | **+17.6%** |
| — 3 runners | 13 | 4 | +220.72 | +17.0% |
| — 2 runners | 7 | 4 | +131.75 | +18.8% |
| **Single-runner "dutches"** | 5 | 1 | **−206.00** | **−41.2%** |

The table is a diagnosis, not a brag:

- Multi-runner dutches carried the whole session (+17.6%).
- The **single-runner cases** — where my criteria fell back to one eligible runner — lost £206 at −41.2%. A dutch of one is just a flat back, i.e. the exact behaviour the dutch was supposed to replace.
- Strike rate would have lied to me: 4 wins from 13 three-runner dutches (~31%) still returned +17.0%. Coverage was the edge, not selection.
- Two losses had **no cover at all** (winner outside the covered set — Kelso 15:00, Southwell 16:50). Dutching can't repair a selection failure; it just loses more slowly.

## Honest caveat ⚠️

This is a **modelled settlement**, not observed bets: same picks, recomputed at SP, fixed stake, no slippage / rule-4 / commission, 25 settlements from one session. It tells you where your *logic* leaks — it does not promise a P&L.

That said, the value isn't the +17.6%. It's that the question "what if we'd dutched instead?" cost about 90 seconds to answer.

## The bit worth stealing 🔁

The agent doesn't have a "model of my app". It has tools: read markets, read strategy settings, read data contexts, read settled results — and now **run my own F# in the console**. The last one turns a read-only assistant into something that can *measure* an idea on live data instead of speculating about it.

Anyone else letting an agent touch their live trading stack? Curious how you handle the "counterfactual vs actually matched" distinction — that's the part I find hardest to keep honest.

---

*Full write-up (with the script, console output and what the numbers do and don't prove): [Agentic Bfexplorer: Auditing a Live Strategy and Simulating a Dutching Alternative](https://github.com/StefanBelo/BetfairAiTrading/blob/main/docs/Posts/BfexplorerAgentic_LiveStrategyAudit_DutchingCounterfactual.md)*

*Betting carries financial risk. If you're not comfortable with that, enjoy the engineering and stay in practice mode.*
