# Rimfolk balance report

Written by the colony-year simulator in `Tools/Balance` (run it from the repository root with
`dotnet run -c Release --project Tools/Balance -- . --before Tools/Balance/before.json`). It plays a settled colony through one
60-day year (30 days of warm-up first, so standards and trust have settled) 120 times for each case, without the game:
the moods, wishes, dilemmas, events and ailments come from the def XML, the rates from the code (read from the source
where it can, see the last section), and the mood rules from the mod's own `GoodLifeMath`, `SmallMomentMath`, `HeartMath`,
`PressureMath`, `SetbackMath`, `AilmentMath` and `ArcMath`, compiled in as they are. Each colonist's heart is played hour by
hour (`HeartSim.cs`). What it can't know (how often the storyteller
sends visitors, how a player plays) is in `Tools/Balance/Rates.cs`, one documented table. Treat the numbers as
a model's: good for comparing settings and changes, not a promise about one game.

**Rimfolk's mood** below is everything Rimfolk adds to a colonist's mood, per colonist, averaged over the year:
its good memories (small joys as their short moments), its bad memories (small letdowns as their short moments: setbacks,
frictions, nuisances, quiet troubles, the pressures' and lasting setbacks' moments; a lapsed wish, a nightmare), and its
steady moods (trust, the colony's ways, ailments, strain, and what good things growing ordinary takes off Rimfolk's own
good moods, Rimfolk's own past their line among it). The game's own moods aren't in it; what growing ordinary takes off
them is in "The colony's mood" below.

## Against the targets

The targets are in DESIGN.md ("Balance targets").

| | Target | 6 colonists | 12 colonists | 6 colonists before |
|---|---|---|---|---|
| Rimfolk's mood, well run | +3 to +6 | +5.0 | +4.8 | +7.6 |
| Rimfolk's mood, average | 0 to +3 | +2.0 | +1.9 | +3.0 |
| Rimfolk's mood, neglectful | -4 to -10 | -7.6 | -6.6 | -7.6 |
| Rimfolk's good moods at a high point (P99), well run | well short of the top | +15.5 | +15.0 | +19.7 |
| Time with +12 or more from Rimfolk's good moods, well run | rare | 8% | 7% | 36% |
| Questions (decision letters) per day, average | 1 every 2-3 days (0.33-0.5) | 0.49 | 0.53 | 0.49 |
| Questions and wishes voiced per day, average | (for reference) | 0.98 | 1.06 | 0.99 |
| Questions within 12 hours of another, average | few | 8% | 10% | 8% |
| Time with an everyday ailment, average | 10-15% | 13% | 11% | 12% |
| Time with an everyday ailment, well run | under 10-15% | 9% | 8% | 9% |
| The colony's whole mood, well run (for reference) | as before | 68% | 69% | 69% |
| The colony's whole mood, average (for reference) | as before | 64% | 64% | 64% |
| The colony's whole mood, neglectful (for reference) | as before | 38% | 39% | 38% |
| Time under the minor-break line, neglectful (letdowns as moods: 45%) | no more than before | 35% | 31% | 37% |
| The heart's day off a colonist-year, neglectful (letdowns as moods: 0.72) | under one | 0.84 | 0.85 | 1.03 |
| Steady / in good heart / in high spirits, well run (for reference) | a well-run colony's reward | 42% / 36% / 6% | 43% / 35% / 6% | 43% / 34% / 6% |
| Steady / in good heart / in high spirits, average (for reference) | a well-run colony's reward | 8% / 0% / 0% | 9% / 0% / 0% | 5% / 0% / 0% |
| Steady / in good heart / in high spirits, neglectful (for reference) | a well-run colony's reward | 0% / 0% / 0% | 0% / 0% / 0% | 0% / 0% / 0% |

## Before and after the balance review of 2 December 2026

The simulator on the code and defs as they were before the balance review of 2 December 2026 (after content rounds 8
to 10, before Rimfolk's own good moods had a line of their own and small letdowns a point a day on the heart;
`Tools/Balance/before.json`), and as they are now (default settings).

| | 6 before | 6 after | 12 before | 12 after |
|---|---|---|---|---|
| Rimfolk's mood, well run | +7.6 | +5.0 | +6.8 | +4.8 |
|   good memories (raw), well run | +10.2 (+10.2) | +10.2 (+10.2) | +8.6 (+8.6) | +8.6 (+8.6) |
|   bad memories and steady bad, well run | -10.7 | -13.5 | -8.9 | -11.0 |
| Rimfolk's mood, average | +3.0 | +2.0 | +2.6 | +1.9 |
|   good memories (raw), average | +7.5 (+7.5) | +7.6 (+7.6) | +6.6 (+6.6) | +6.5 (+6.5) |
|   bad memories and steady bad, average | -6.2 | -7.3 | -5.5 | -6.2 |
| Rimfolk's mood, neglectful | -7.6 | -7.6 | -7.6 | -6.6 |
|   good memories (raw), neglectful | +5.2 (+5.2) | +5.2 (+5.2) | +4.6 (+4.6) | +4.8 (+4.8) |
|   bad memories and steady bad, neglectful | -13.4 | -13.3 | -12.7 | -11.9 |
| Rimfolk's good moods at a high point (P99), well run | +19.7 | +15.5 | +18.4 | +15.0 |
| Time with +12 or more from Rimfolk's good moods, well run | 36% | 8% | 24% | 7% |
| The colony's whole mood, well run | 69% | 68% | 69% | 69% |
| The colony's whole mood, average | 64% | 64% | 64% | 64% |
| The colony's whole mood, neglectful | 38% | 38% | 38% | 39% |
| Time under the minor-break line, neglectful | 37% | 35% | 36% | 31% |
| The heart's day off a colonist-year, neglectful | 1.03 | 0.84 | 1.11 | 0.85 |
| Strained / worn / near breaking, neglectful | 37% / 22% / 10% | 35% / 20% / 9% | 35% / 24% / 16% | 34% / 20% / 11% |
| Trust, year's average, average play | +12 | +13 | +10 | +9 |
| Questions per day, average play | 0.49 | 0.49 | 0.52 | 0.53 |
| Questions within 12 hours of another, average play | 8% | 8% | 9% | 10% |
| Days with two or more questions, average play | 6% | 6% | 7% | 7% |
| Wishes voiced per day, average play | 0.49 | 0.49 | 0.54 | 0.54 |
| Letters that only tell, per day, average play | 0.39 | 0.39 | 0.46 | 0.47 |
| News lines per day (one evening letter), average play | 1.69 | 1.67 | 2.30 | 2.27 |
| Time with an everyday ailment, well run | 9% | 9% | 8% | 8% |
| Time with an everyday ailment, average | 12% | 13% | 12% | 11% |
| Time with an everyday ailment, neglectful | 22% | 23% | 21% | 21% |
| Ailment days per colonist per year, average play | 7.5 | 7.6 | 7.1 | 6.8 |

## Rimfolk's mood per colonist

Good memories are as given (small joys as their moments); "raw" is the same. Steady moods are trust, the colony's
ways, ailments and strain, and what good things growing ordinary takes off Rimfolk's good moods (Rimfolk's own past
their line first, `GoodLifeMath.OwnTakeBack`, then the one rule on what is left of all of them). P10 and P90: a hard
and a good moment for one colonist.

| Case | Good memories (raw) | Bad memories | Steady good | Steady bad | **Net** | P10 / P90 | Good moods on the mind | Mood | Standards |
|---|---|---|---|---|---|---|---|---|---|
| 6 colonists, well run | +10.2 (+10.2) | -2.5 | +8.3 | -11.0 | **+5.0** | +0.1 / +9.4 | 2.9 | 68% | 0.86 |
| 6 colonists, average | +7.6 (+7.6) | -3.6 | +1.8 | -3.7 | **+2.0** | -5.1 / +8.6 | 2.2 | 64% | 0.27 |
| 6 colonists, neglectful | +5.2 (+5.2) | -5.2 | +0.6 | -8.1 | **-7.6** | -17.1 / +1.4 | 1.6 | 38% | 0.00 |
| 12 colonists, well run | +8.6 (+8.6) | -2.2 | +7.2 | -8.8 | **+4.8** | +0.1 / +9.1 | 2.5 | 69% | 0.86 |
| 12 colonists, average | +6.5 (+6.5) | -3.1 | +1.6 | -3.1 | **+1.9** | -4.9 / +8.2 | 1.9 | 64% | 0.23 |
| 12 colonists, neglectful | +4.8 (+4.8) | -4.7 | +0.5 | -7.3 | **-6.6** | -16.0 / +2.1 | 1.5 | 39% | 0.00 |

Over the year (net, in five 10-day stretches plus one; good and bad in brackets), 6 colonists:

| Play | days 0-9 | days 10-19 | days 20-29 | days 30-39 | days 40-49 | days 50-59 |
|---|---|---|---|---|---|---|
| well run | +4.6 (+16.5 / -11.8) | +5.0 (+17.7 / -12.6) | +5.1 (+18.6 / -13.5) | +5.2 (+19.2 / -14.0) | +5.0 (+19.4 / -14.4) | +5.2 (+19.7 / -14.5) |
| average | +2.0 (+9.2 / -7.2) | +2.0 (+9.2 / -7.2) | +1.9 (+9.5 / -7.6) | +1.8 (+9.1 / -7.4) | +2.2 (+9.4 / -7.2) | +2.4 (+9.7 / -7.3) |
| neglectful | -6.5 (+5.5 / -12.0) | -6.7 (+5.8 / -12.5) | -7.6 (+5.7 / -13.3) | -8.0 (+5.5 / -13.6) | -8.1 (+5.8 / -13.9) | -8.5 (+5.8 / -14.3) |

Where it comes from (6 colonists): what each source adds to a colonist's mood on average.

| Source | well run | average | neglectful |
|---|---|---|---|
| Rimfolk's own past their line | -6.14 | -1.67 | -0.32 |
| good things grown ordinary | -4.23 | -0.36 | -0.00 |
| strain | -0.13 | -0.82 | -4.19 |
| the good side | +4.08 | +0.24 | +0.00 |
| trust | +2.62 | +0.41 | -2.26 |
| wishes | +2.11 | +0.95 | +0.27 |
| meetings | +1.86 | +1.28 | +0.35 |
| worship | +1.67 | +1.68 | +1.65 |
| life and honours | +1.35 | +1.10 | +0.83 |
| pressures (bad) | -0.21 | -0.68 | -1.22 |
| the colony's ways | +0.91 | +0.23 | -0.38 |
| wishes (bad) | -0.30 | -0.53 | -0.87 |
| moments | +0.72 | +0.65 | +0.59 |
| dilemmas | +0.67 | +0.50 | +0.32 |
| setbacks (lasting) (bad) | -0.27 | -0.38 | -0.65 |
| ailments | -0.24 | -0.34 | -0.59 |
| life goals | +0.59 | +0.44 | +0.25 |
| pressures | +0.55 | +0.20 | +0.02 |
| setbacks (bad) | -0.23 | -0.32 | -0.54 |
| frictions (bad) | -0.44 | -0.48 | -0.41 |
| worship (bad) | -0.38 | -0.31 | -0.29 |
| stories | +0.32 | +0.32 | +0.36 |
| social events | +0.35 | +0.34 | +0.35 |
| meetings (bad) | -0.14 | -0.21 | -0.32 |
| dilemmas (bad) | -0.17 | -0.24 | -0.28 |
| calendar | +0.25 | +0.23 | +0.24 |
| dreams (bad) | -0.12 | -0.13 | -0.23 |
| nuisances (bad) | -0.04 | -0.12 | -0.21 |
| events | +0.15 | +0.13 | +0.10 |
| encounters | +0.12 | +0.12 | +0.11 |
| health | -0.05 | -0.07 | -0.12 |
| social events (bad) | -0.11 | -0.09 | -0.09 |

What good things growing ordinary takes off (6 colonists):

| Play | Net with the rule | Net without it | Good memories with | without |
|---|---|---|---|---|
| well run | +5.0 | +15.7 | +10.2 | +10.6 |
| average | +2.0 | +3.9 | +7.6 | +7.7 |
| neglectful | -7.6 | -7.1 | +5.2 | +5.1 |

## The heart

Each colonist's strain, played hour by hour (`HeartSim.cs`): the life of each play style (fights, losses, bad nights,
hunger, low spirits, decrees; sleep, quiet hours, recreation, gatherings and talks), set so that it alone gives the
shares the report always assumed, and on top what small letdowns and joys bring (`SmallMomentMath`): what Rimfolk's
own weigh beyond their moment, and the pile of every small mood on a colonist's mind, the game's (a share of its moods,
`Rates.GameSmallBad`, `GameSmallGood`) and Rimfolk's. "As moods" is the same with letdowns and joys as moods of their
own and nothing to the heart (as before phase 3). Strain built and eased is per colonist over the 60-day year.

| Case | Strained / worn / near breaking | Day off a year | Built | of it: life / Rimfolk's letdowns / small moods (the game's) / (Rimfolk's) | The game's small moods' share | Eased by small joys (the game's / Rimfolk's) |
|---|---|---|---|---|---|---|
| 6 colonists, well run | 3% / 0% / 0% | 0.00 | 171 | 145 / 22 / 2 / 2 | 1% | 11 / 16 |
| 6 colonists, average | 13% / 3% / 1% | 0.07 | 301 | 261 / 24 / 10 / 6 | 3% | 24 / 21 |
| 6 colonists, neglectful | 35% / 20% / 9% | 0.84 | 446 | 385 / 27 / 16 / 11 | 4% | 9 / 17 |
| 12 colonists, well run | 3% / 0% / 0% | 0.00 | 170 | 146 / 21 / 2 / 2 | 1% | 10 / 16 |
| 12 colonists, average | 13% / 3% / 1% | 0.07 | 288 | 248 / 24 / 10 / 5 | 3% | 23 / 20 |
| 12 colonists, neglectful | 34% / 20% / 11% | 0.85 | 446 | 385 / 27 / 17 / 10 | 4% | 10 / 17 |
| 6 colonists, well run, as moods | 4% / 0% / 0% | 0.00 | 147 | 147 / 0 / 0 / 0 | 0% | 0 / 0 |
| 6 colonists, average, as moods | 13% / 3% / 1% | 0.07 | 250 | 248 / 0 / 0 / 0 | 0% | 0 / 0 |
| 6 colonists, neglectful, as moods | 35% / 18% / 7% | 0.72 | 400 | 394 / 0 / 0 / 0 | 0% | 0 / 0 |

The colony's mood: the whole of it, the game's moods included, and what good things growing ordinary takes off the
game's own good moods (it comes off every good mood by how ordinary each is: the game's comforts mostly).

| Case | Whole mood (P10 / P90) | Under the minor-break line | Taken off the game's good moods | Taken off Rimfolk's |
|---|---|---|---|---|
| 6 colonists, well run | 68% (63% / 74%) | 0% | -12.8 | -10.4 |
| 6 colonists, average | 64% (56% / 71%) | 0% | -1.4 | -2.0 |
| 6 colonists, neglectful | 38% (26% / 50%) | 35% | -0.0 | -0.3 |
| 12 colonists, well run | 69% (64% / 74%) | 0% | -12.3 | -8.3 |
| 12 colonists, average | 64% (56% / 71%) | 0% | -1.3 | -1.5 |
| 12 colonists, neglectful | 39% (27% / 51%) | 31% | -0.0 | -0.3 |
| 6 colonists, well run, without growing ordinary | 91% (80% / 100%) | 0% | +-0.0 | +0.0 |
| 6 colonists, average, without growing ordinary | 67% (56% / 79%) | 0% | +-0.0 | +0.0 |
| 6 colonists, neglectful, without growing ordinary | 39% (26% / 51%) | 34% | +-0.0 | +0.0 |
| 6 colonists, well run, letdowns and joys as moods | 67% (62% / 73%) | 0% | -12.4 | -11.0 |
| 6 colonists, average, letdowns and joys as moods | 63% (54% / 71%) | 0% | -0.8 | -2.2 |
| 6 colonists, neglectful, letdowns and joys as moods | 36% (24% / 47%) | 45% | -0.0 | -0.3 |

## The heart's good side

The other side of strain (`HeartMath`, "The good side"; `HeartSim.cs`): hardship spends it before strain builds; what a
gathering, a talk or a small joy eases beyond the strain there is fills it at its share, with friends close by and a
purpose (the heart's needs well met, drawn a day at a time per play style), deeds the colony speaks well of and a life
goal moving; it fades slowly. Steady from 20, in good heart from 45, in high spirits from 65 (+3, +6 and +10 mood); in high spirits, now and then, an inspiration or a kind word for someone close.
Filled and spent are per colonist over the 60-day year; "without" is the same seeds with its setting off.

| Case | Steady | In good heart | In high spirits | Strain at nothing (without) | Inspirations / kind words a colonist-year | Filled by | Spent by |
|---|---|---|---|---|---|---|---|
| 6 colonists, well run | 42% | 36% | 6% | 70% (62%) | 0.23 / 0.20 | purpose 59, belonging 46, good talks 36, small joys 21 | life 63, Rimfolk's letdowns 12, small moods 2, someone close worn down 0 |
| 6 colonists, average | 8% | 0% | 0% | 43% (39%) | 0.00 / 0.00 | purpose 32, good talks 21, belonging 20, small joys 10 | life 55, Rimfolk's letdowns 11, small moods 7, someone close worn down 1 |
| 6 colonists, neglectful | 0% | 0% | 0% | 6% (5%) | 0.00 / 0.00 | purpose 7, good talks 6, small joys 4, belonging 2 | life 13, Rimfolk's letdowns 4, small moods 3, someone close worn down 1 |
| 12 colonists, well run | 43% | 35% | 6% | 68% | 0.19 / 0.18 | purpose 59, belonging 46, good talks 35, small joys 21 | life 63, Rimfolk's letdowns 11, small moods 2, someone close worn down 0 |
| 12 colonists, average | 9% | 0% | 0% | 43% | 0.00 / 0.00 | purpose 32, good talks 21, belonging 21, small joys 10 | life 55, Rimfolk's letdowns 11, small moods 7, someone close worn down 1 |
| 12 colonists, neglectful | 0% | 0% | 0% | 5% | 0.00 / 0.00 | purpose 7, good talks 6, small joys 3, belonging 2 | life 13, Rimfolk's letdowns 4, small moods 3, someone close worn down 1 |
| 6 colonists, well run, lightTouch | 42% | 35% | 7% | 68% | 0.27 / 0.23 | purpose 58, belonging 45, good talks 35, small joys 22 | life 64, Rimfolk's letdowns 5, small moods 0, someone close worn down 0 |
| 6 colonists, average, lightTouch | 10% | 0% | 0% | 43% | 0.00 / 0.00 | purpose 32, good talks 20, belonging 20, small joys 11 | life 56, Rimfolk's letdowns 9, small moods 4, someone close worn down 1 |
| 6 colonists, neglectful, lightTouch | 0% | 0% | 0% | 3% | 0.00 / 0.00 | purpose 6, good talks 5, small joys 4, belonging 2 | life 11, small moods 3, Rimfolk's letdowns 3, someone close worn down 1 |
| 6 colonists, well run, storyRich | 43% | 33% | 5% | 68% | 0.16 / 0.19 | purpose 58, belonging 46, good talks 35, small joys 22 | life 62, Rimfolk's letdowns 12, small moods 2, someone close worn down 0 |
| 6 colonists, average, storyRich | 8% | 0% | 0% | 43% | 0.00 / 0.00 | purpose 32, good talks 21, belonging 21, small joys 10 | life 55, Rimfolk's letdowns 11, small moods 7, someone close worn down 1 |
| 6 colonists, neglectful, storyRich | 0% | 0% | 0% | 6% | 0.00 / 0.00 | purpose 7, good talks 6, small joys 4, belonging 2 | life 14, Rimfolk's letdowns 4, small moods 3, someone close worn down 1 |
| 6 colonists, well run, demanding | 44% | 32% | 4% | 67% | 0.15 / 0.14 | purpose 59, belonging 46, good talks 35, small joys 17 | life 62, Rimfolk's letdowns 13, small moods 3, someone close worn down 0 |
| 6 colonists, average, demanding | 7% | 0% | 0% | 41% | 0.00 / 0.00 | purpose 32, good talks 21, belonging 21, small joys 8 | life 53, Rimfolk's letdowns 11, small moods 7, someone close worn down 1 |
| 6 colonists, neglectful, demanding | 0% | 0% | 0% | 4% | 0.00 / 0.00 | purpose 7, good talks 6, small joys 3, belonging 2 | life 12, Rimfolk's letdowns 4, small moods 2, someone close worn down 1 |

What it changes (6 colonists, the same seeds with and without it):

| Play | Rimfolk's mood | Its own mood | Good moods at a high point (P99) | +12 or more | Strained / worn / near breaking | Under the minor-break line | Day off a year | Whole mood |
|---|---|---|---|---|---|---|---|---|
| well run | +4.1 to +5.0 | +4.1 | +14.8 to +15.5 | 6% to 8% | 5%/0%/0% to 3%/0%/0% | 0% to 0% | 0.00 to 0.00 | 68% to 68% |
| average | +1.9 to +2.0 | +0.2 | +16.0 to +16.0 | 8% to 8% | 14%/3%/1% to 13%/3%/1% | 0% to 0% | 0.08 to 0.07 | 64% to 64% |
| neglectful | -7.5 to -7.6 | +0.0 | +14.7 to +14.8 | 5% to 5% | 36%/18%/7% to 35%/20%/9% | 35% to 35% | 0.71 to 0.84 | 38% to 38% |

## The heart, made to count

Release 2 of `docs/design/heart-felt.md` (`HeartCountMath`): the bands felt in mood at -4, -8, -14 for strain and +3, +6, +10 for the good side ("mild bands": -3, -5, -8 and +2, +3, +5, as before), a bad afternoon now and then from worn down, and hearts
spreading a little between friends. Breaks are the mood-caused breaks to expect a colonist-year by the game's own lines
and mean times (`MentalBreaker`: under 35% one in 4 days, under 20% one in 0.8, under 5% one in 0.5), from the whole
mood each sample; the game's own cooldowns and a break's own end would make the real count a little lower. 6 colonists,
the same seeds with the bands felt and felt mildly.

| Play | Bands | Whole mood (P10) | Under the minor / major line | Breaks a colonist-year | Strained / worn / near breaking | Bad afternoons a colonist-year | Day off at 85 a year |
|---|---|---|---|---|---|---|---|
| well run | felt | 68% (63%) | 0% / 0% | 0.00 | 3% / 0% / 0% | 0.01 | 0.00 |
| well run | mild | 68% (63%) | 0% / 0% | 0.00 | 4% / 0% / 0% | 0.02 | 0.00 |
| average | felt | 64% (56%) | 0% / 0% | 0.00 | 13% / 3% / 1% | 0.17 | 0.07 |
| average | mild | 64% (56%) | 0% / 0% | 0.00 | 14% / 3% / 1% | 0.20 | 0.08 |
| neglectful | felt | 38% (26%) | 35% / 3% | 6.98 | 35% / 20% / 9% | 1.13 | 0.84 |
| neglectful | mild | 40% (29%) | 26% / 1% | 4.52 | 36% / 19% / 7% | 1.05 | 0.72 |

The plague and disaster cases, a colonist looked at hourly through the same rules over weeks, are measured in
`Tools/Tests/HeartFeltTests.cs` (printed when the tests run): breaks by the game's lines with the bands felt and felt
mildly, bad afternoons, how much a day off eases, and spreading held under its ceiling.

## Trust

Average trust in the council (-100 to 100; trusting from 25, devoted from 60, doubtful from -15, bitter from -45).

| Case | Start of year | End of year | Year's average | Trusting or devoted | Doubtful or bitter | By stretch |
|---|---|---|---|---|---|---|
| 6 colonists, well run | +33 | +70 | +55 | 88% | 0% | +37, +46, +53, +60, +65, +69 |
| 6 colonists, average | +9 | +17 | +13 | 26% | 7% | +10, +12, +13, +14, +15, +17 |
| 6 colonists, neglectful | -17 | -42 | -31 | 0% | 83% | -20, -25, -30, -34, -37, -40 |
| 12 colonists, well run | +21 | +46 | +35 | 66% | 0% | +24, +29, +34, +38, +42, +45 |
| 12 colonists, average | +6 | +12 | +9 | 16% | 5% | +7, +8, +9, +10, +10, +11 |
| 12 colonists, neglectful | -10 | -26 | -19 | 0% | 57% | -12, -15, -18, -20, -22, -25 |

## Letters and messages per day

Questions are choice letters (a dilemma, an event with answers, a calendar day, a meeting's vote, a mission
offered, a world event's question). Wishes are letters that ask without buttons. Letters only tell. Messages show
on screen as they happen; the evening's colony news gathers the rest into one letter a day. Flavour news (the
smaller encounters, moments and dreams) isn't shown at the default message level and isn't counted.

**6 colonists, average play**: 0.49 questions, 0.49 wishes voiced, 0.39 letters, 0.60 messages and 1.67 news lines a day.

| System | Questions | Wishes | Letters | Messages | News lines |
|---|---|---|---|---|---|
| wishes | 0.00 | 0.39 | 0.04 | 0.00 | 0.45 |
| event wishes | 0.00 | 0.10 | 0.00 | 0.00 | 0.00 |
| dilemmas | 0.10 | 0.00 | 0.00 | 0.00 | 0.00 |
| dilemmas (after a raid) | 0.04 | 0.00 | 0.00 | 0.00 | 0.00 |
| dilemmas (strangers) | 0.07 | 0.00 | 0.00 | 0.00 | 0.00 |
| events | 0.07 | 0.00 | 0.03 | 0.00 | 0.00 |
| encounters | 0.00 | 0.00 | 0.00 | 0.00 | 0.27 |
| social events | 0.00 | 0.00 | 0.00 | 0.00 | 0.30 |
| ailments | 0.00 | 0.00 | 0.02 | 0.00 | 0.11 |
| health | 0.00 | 0.00 | 0.01 | 0.00 | 0.11 |
| calendar | 0.10 | 0.00 | 0.03 | 0.00 | 0.00 |
| stories | 0.00 | 0.00 | 0.04 | 0.00 | 0.13 |
| camps | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 |
| world events | 0.04 | 0.00 | 0.02 | 0.00 | 0.00 |
| missions | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 |
| play-outs | 0.00 | 0.00 | 0.00 | 0.29 | 0.00 |
| meetings | 0.06 | 0.00 | 0.03 | 0.00 | 0.03 |
| decrees | 0.00 | 0.00 | 0.00 | 0.14 | 0.00 |
| dreams | 0.00 | 0.00 | 0.00 | 0.00 | 0.02 |
| people | 0.00 | 0.00 | 0.11 | 0.00 | 0.25 |
| colony | 0.00 | 0.00 | 0.04 | 0.17 | 0.00 |
| world | 0.00 | 0.00 | 0.01 | 0.00 | 0.00 |

**12 colonists, average play**: 0.53 questions, 0.54 wishes voiced, 0.47 letters, 0.61 messages and 2.27 news lines a day.

| System | Questions | Wishes | Letters | Messages | News lines |
|---|---|---|---|---|---|
| wishes | 0.00 | 0.34 | 0.04 | 0.00 | 0.50 |
| event wishes | 0.00 | 0.20 | 0.00 | 0.00 | 0.00 |
| dilemmas | 0.10 | 0.00 | 0.00 | 0.00 | 0.00 |
| dilemmas (after a raid) | 0.04 | 0.00 | 0.00 | 0.00 | 0.00 |
| dilemmas (strangers) | 0.08 | 0.00 | 0.00 | 0.00 | 0.00 |
| events | 0.07 | 0.00 | 0.03 | 0.00 | 0.00 |
| encounters | 0.00 | 0.00 | 0.00 | 0.00 | 0.26 |
| social events | 0.00 | 0.00 | 0.00 | 0.00 | 0.51 |
| ailments | 0.00 | 0.00 | 0.02 | 0.00 | 0.22 |
| health | 0.00 | 0.00 | 0.01 | 0.00 | 0.18 |
| calendar | 0.13 | 0.00 | 0.05 | 0.00 | 0.00 |
| stories | 0.00 | 0.00 | 0.07 | 0.00 | 0.19 |
| camps | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 |
| world events | 0.04 | 0.00 | 0.02 | 0.00 | 0.00 |
| missions | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 |
| play-outs | 0.00 | 0.00 | 0.00 | 0.31 | 0.00 |
| meetings | 0.06 | 0.00 | 0.03 | 0.00 | 0.03 |
| decrees | 0.00 | 0.00 | 0.00 | 0.13 | 0.00 |
| dreams | 0.00 | 0.00 | 0.00 | 0.00 | 0.04 |
| people | 0.00 | 0.00 | 0.15 | 0.00 | 0.35 |
| colony | 0.00 | 0.00 | 0.04 | 0.16 | 0.00 |
| world | 0.00 | 0.00 | 0.01 | 0.00 | 0.00 |

By play style (6 colonists):

| Play | Questions | Wishes | Letters | Messages | News lines | Questions within 12 h of another | Days with two or more questions |
|---|---|---|---|---|---|---|---|
| well run | 0.49 | 0.65 | 0.46 | 0.62 | 1.74 | 9% | 6% |
| average | 0.49 | 0.49 | 0.39 | 0.60 | 1.67 | 8% | 6% |
| neglectful | 0.47 | 0.55 | 0.36 | 0.55 | 1.85 | 8% | 6% |

## Ailments

Everyday ailments and what they leave behind (a lingering cough), per colonist over the year. "Not quiet" leaves
out the smallest (a stiff neck, hiccups, a smoke cough), which only a player who wants every message hears about.

| Case | Ailment days per colonist | Time with one | Time with one, not quiet | Caught, per colony | Circumstance, per colony | Serious, per colony |
|---|---|---|---|---|---|---|
| 6 colonists, well run | 5.7 | 9% | 8% | 1.3 | 29.7 | 0.3 |
| 6 colonists, average | 7.6 | 13% | 10% | 0.9 | 26.0 | 0.5 |
| 6 colonists, neglectful | 13.8 | 23% | 19% | 1.1 | 33.3 | 0.9 |
| 12 colonists, well run | 4.9 | 8% | 6% | 0.9 | 59.8 | 0.5 |
| 12 colonists, average | 6.8 | 11% | 9% | 1.0 | 52.7 | 0.6 |
| 12 colonists, neglectful | 13.0 | 21% | 17% | 1.0 | 68.7 | 1.0 |

What fills the time (days per colonist per year, 6 colonists):

| Ailment | well run | average | neglectful |
|---|---|---|---|
| Convalescent | 0.5 | 0.9 | 1.5 |
| Lice | 0.0 | 0.3 | 2.3 |
| HeadCold | 0.6 | 0.4 | 0.6 |
| ChestCold | 0.6 | 0.4 | 0.6 |
| RimrotCough | 0.0 | 0.2 | 1.3 |
| Insomnia | 0.1 | 0.3 | 1.0 |
| SmokeCough | 0.0 | 0.2 | 0.9 |
| ColdSore | 0.1 | 0.2 | 0.5 |
| StrainedBack | 0.2 | 0.3 | 0.3 |
| Sunburn | 0.2 | 0.2 | 0.2 |
| Splinter | 0.1 | 0.2 | 0.4 |
| SmokersCough | 0.1 | 0.2 | 0.3 |
| EyeStrain | 0.0 | 0.1 | 0.4 |
| StiffNeck | 0.0 | 0.1 | 0.5 |
| Toothache | 0.1 | 0.3 | 0.2 |
| Dreamfever | 0.2 | 0.1 | 0.2 |

"Serious, per colony" above is Rimfolk's serious illnesses as the settings ship, sharing the game's own rate. Those and
the game's own diseases, with the budget and without it, over six years a colony, are
`dotnet run -c Release --project Tools/Balance -- --illness` (IllnessSim.cs; DESIGN.md, "The shared illness budget"),
measured on 9 November 2026 for the soft budget (600 colony-years a case, the same seeds and the same hours of the game's
own with it and without; written here by hand, kept when the report is written again). `IllnessBudgetTests` reads these
tables against the targets in `IllnessBudgetMath` (Rimfolk's share 35% to 45% in an average colony, in all at most a
fifth above the game's own kept well or fairly, well below no budget's neglected, two at once rare).

A temperate forest at Strive to survive (the game's own every 50 days, 1.2 a year; held back three times in four, in all
at most about a quarter above the game's own):

| Case | The game's own | Without: Rimfolk's | Without: in all | With: Rimfolk's | With: the game's | With: in all | Above the game's own | Rimfolk's share | Held back | Came anyway | Put off | Two at once, without / with | The game's deadly, without / with |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 6 colonists, well run | 1.17 | 0.19 | 1.36 | 0.31 | 0.95 | 1.27 | +8% | 25 % | 0.22 | 0.06 | 0.20 | 0.12 / 0.09 | 0.81 / 0.67 |
| 6 colonists, average | 1.21 | 0.43 | 1.64 | 0.50 | 0.86 | 1.36 | +13% | 37 % | 0.35 | 0.13 | 0.46 | 0.17 / 0.09 | 0.78 / 0.56 |
| 6 colonists, neglectful | 1.22 | 1.11 | 2.33 | 0.83 | 0.59 | 1.42 | +17% | 58 % | 0.63 | 0.18 | 2.88 | 0.20 / 0.06 | 0.80 / 0.39 |
| 12 colonists, well run | 1.25 | 0.30 | 1.54 | 0.38 | 0.98 | 1.36 | +9% | 28 % | 0.27 | 0.09 | 0.32 | 0.23 / 0.16 | 0.80 / 0.63 |
| 12 colonists, average | 1.25 | 0.63 | 1.89 | 0.62 | 0.78 | 1.39 | +11% | 44 % | 0.48 | 0.11 | 0.99 | 0.26 / 0.14 | 0.82 / 0.50 |
| 12 colonists, neglectful | 1.16 | 1.40 | 2.56 | 0.91 | 0.55 | 1.46 | +26% | 62 % | 0.61 | 0.23 | 6.17 | 0.30 / 0.09 | 0.77 / 0.38 |

Two serious illnesses at once on one colonist, a colony-year, by which came on which:

| Case | Without: Rimfolk's on the game's | Without: the game's on Rimfolk's | Without: the game's own two | With: Rimfolk's on the game's | With: the game's on Rimfolk's | With: the game's own two |
|---|---|---|---|---|---|---|
| 6 colonists, well run | 0.008 | 0.008 | 0.105 | 0.000 | 0.010 | 0.080 |
| 6 colonists, average | 0.033 | 0.028 | 0.105 | 0.000 | 0.018 | 0.068 |
| 6 colonists, neglectful | 0.065 | 0.058 | 0.080 | 0.003 | 0.007 | 0.045 |
| 12 colonists, well run | 0.020 | 0.028 | 0.185 | 0.003 | 0.008 | 0.147 |
| 12 colonists, average | 0.045 | 0.025 | 0.190 | 0.002 | 0.005 | 0.137 |
| 12 colonists, neglectful | 0.100 | 0.058 | 0.140 | 0.013 | 0.005 | 0.068 |

Side by side, serious cases in all a colony-year: the game's own alone, 0.177.0's strict budget (as measured for it),
the soft budget now, and no budget:

| Case | The game's own | 0.177.0: in all | 0.177.0: Rimfolk's share | Now: in all | Now: above the game's own | Now: Rimfolk's share | Without the budget: in all |
|---|---|---|---|---|---|---|---|
| 6 colonists, well run | 1.17 | 1.18 | 8 % | 1.27 | +8% | 25 % | 1.36 |
| 6 colonists, average | 1.21 | 1.22 | 14 % | 1.36 | +13% | 37 % | 1.64 |
| 6 colonists, neglectful | 1.22 | 1.20 | 29 % | 1.42 | +17% | 58 % | 2.33 |
| 12 colonists, well run | 1.25 | 1.25 | 12 % | 1.36 | +9% | 28 % | 1.54 |
| 12 colonists, average | 1.25 | 1.25 | 21 % | 1.39 | +11% | 44 % | 1.89 |
| 12 colonists, neglectful | 1.16 | 1.16 | 32 % | 1.46 | +26% | 62 % | 2.56 |

At Adventure story's interval (`--interval 1.5`: every 75 days, 0.8 a year; Rimfolk's catching clock and the land's
serious illnesses lean with the interval as in the game, which 0.177.0's measure didn't):

| Case | The game's own | Without: Rimfolk's | Without: in all | With: Rimfolk's | With: the game's | With: in all | Above the game's own | Rimfolk's share | Held back | Came anyway | Put off | Two at once, without / with | The game's deadly, without / with |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 6 colonists, well run | 0.78 | 0.14 | 0.92 | 0.15 | 0.69 | 0.84 | +7% | 18 % | 0.09 | 0.03 | 0.06 | 0.06 / 0.03 | 0.54 / 0.48 |
| 6 colonists, average | 0.80 | 0.34 | 1.14 | 0.32 | 0.60 | 0.92 | +14% | 35 % | 0.21 | 0.07 | 0.22 | 0.07 / 0.04 | 0.53 / 0.39 |
| 6 colonists, neglectful | 0.84 | 1.09 | 1.92 | 0.59 | 0.44 | 1.03 | +23% | 57 % | 0.40 | 0.15 | 1.84 | 0.12 / 0.04 | 0.54 / 0.27 |
| 12 colonists, well run | 0.84 | 0.22 | 1.06 | 0.20 | 0.72 | 0.92 | +9% | 22 % | 0.13 | 0.05 | 0.12 | 0.11 / 0.08 | 0.53 / 0.45 |
| 12 colonists, average | 0.81 | 0.61 | 1.41 | 0.40 | 0.52 | 0.92 | +14% | 43 % | 0.29 | 0.08 | 0.55 | 0.11 / 0.05 | 0.54 / 0.35 |
| 12 colonists, neglectful | 0.77 | 1.41 | 2.18 | 0.64 | 0.34 | 0.99 | +28% | 65 % | 0.43 | 0.18 | 3.81 | 0.17 / 0.05 | 0.51 / 0.21 |

Two serious illnesses at once on one colonist, a colony-year, by which came on which:

| Case | Without: Rimfolk's on the game's | Without: the game's on Rimfolk's | Without: the game's own two | With: Rimfolk's on the game's | With: the game's on Rimfolk's | With: the game's own two |
|---|---|---|---|---|---|---|
| 6 colonists, well run | 0.008 | 0.002 | 0.048 | 0.000 | 0.000 | 0.030 |
| 6 colonists, average | 0.020 | 0.005 | 0.045 | 0.002 | 0.003 | 0.032 |
| 6 colonists, neglectful | 0.060 | 0.023 | 0.040 | 0.003 | 0.000 | 0.038 |
| 12 colonists, well run | 0.010 | 0.013 | 0.083 | 0.000 | 0.005 | 0.072 |
| 12 colonists, average | 0.018 | 0.018 | 0.070 | 0.000 | 0.003 | 0.043 |
| 12 colonists, neglectful | 0.052 | 0.032 | 0.090 | 0.000 | 0.005 | 0.047 |

Side by side, serious cases in all a colony-year: the game's own alone, 0.177.0's strict budget (as measured for it),
the soft budget now, and no budget:

| Case | The game's own | 0.177.0: in all | 0.177.0: Rimfolk's share | Now: in all | Now: above the game's own | Now: Rimfolk's share | Without the budget: in all |
|---|---|---|---|---|---|---|---|
| 6 colonists, well run | 0.78 | 0.79 | 15 % | 0.84 | +7% | 18 % | 0.92 |
| 6 colonists, average | 0.80 | 0.83 | 22 % | 0.92 | +14% | 35 % | 1.14 |
| 6 colonists, neglectful | 0.84 | 0.83 | 34 % | 1.03 | +23% | 57 % | 1.92 |
| 12 colonists, well run | 0.84 | 0.85 | 17 % | 0.92 | +9% | 22 % | 1.06 |
| 12 colonists, average | 0.81 | 0.82 | 30 % | 0.92 | +14% | 43 % | 1.41 |
| 12 colonists, neglectful | 0.77 | 0.74 | 38 % | 0.99 | +28% | 65 % | 2.18 |

## The presets

The style presets of the settings window, applied as the window applies them (6 colonists).

| Preset | Play | Net | Good memories | Bad + steady bad | Questions per day | Wishes per day | Time ill |
|---|---|---|---|---|---|---|---|
| default | well run | +5.0 | +10.2 | -13.5 | 0.49 | 0.65 | 9% |
| default | average | +2.0 | +7.6 | -7.3 | 0.49 | 0.49 | 13% |
| default | neglectful | -7.6 | +5.2 | -13.3 | 0.47 | 0.55 | 23% |
| lightTouch | well run | +6.4 | +8.4 | -7.5 | 0.45 | 0.31 | 5% |
| lightTouch | average | +4.7 | +6.4 | -3.3 | 0.45 | 0.25 | 7% |
| lightTouch | neglectful | -2.3 | +4.6 | -7.4 | 0.44 | 0.31 | 13% |
| storyRich | well run | +5.1 | +11.4 | -14.5 | 0.58 | 0.66 | 9% |
| storyRich | average | +2.4 | +8.5 | -8.0 | 0.57 | 0.49 | 12% |
| storyRich | neglectful | -7.0 | +5.9 | -13.5 | 0.53 | 0.54 | 22% |
| demanding | well run | +1.2 | +7.4 | -13.0 | 0.50 | 0.70 | 10% |
| demanding | average | -3.6 | +5.4 | -10.4 | 0.50 | 0.54 | 15% |
| demanding | neglectful | -16.0 | +3.6 | -20.0 | 0.48 | 0.66 | 25% |

## How often things happen (per colony per year)

| What | 6, well run | 6, average | 6, neglectful | 12, well run | 12, average | 12, neglectful |
|---|---|---|---|---|---|---|
| after-effects | 0.6 | 0.8 | 1.1 | 0.8 | 1.1 | 1.3 |
| ailments | 29.7 | 26.0 | 33.3 | 59.8 | 52.7 | 68.7 |
| ambitions reached | 2.8 | 1.9 | 0.6 | 2.8 | 1.9 | 0.6 |
| calendar days | 8.0 | 8.0 | 8.0 | 11.0 | 11.0 | 11.0 |
| camps | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| catching ailments | 1.3 | 0.9 | 1.1 | 0.9 | 1.0 | 1.0 |
| convalescence | 2.4 | 3.8 | 5.9 | 4.9 | 7.4 | 12.1 |
| days of one faith for the colony | 2.3 | 2.6 | 2.6 | 2.3 | 2.8 | 2.5 |
| decree requests | 8.1 | 8.2 | 8.0 | 7.8 | 8.0 | 7.9 |
| dilemmas | 13.3 | 12.9 | 11.7 | 13.5 | 13.2 | 11.9 |
| dreams | 108.5 | 107.0 | 107.6 | 215.6 | 216.5 | 215.4 |
| encounters | 54.2 | 52.2 | 49.1 | 53.6 | 53.0 | 48.2 |
| evenings of faith | 1.5 | 1.7 | 1.5 | 1.4 | 1.8 | 1.6 |
| events | 6.1 | 6.3 | 6.1 | 6.1 | 5.9 | 6.3 |
| friction moments | 204.4 | 265.5 | 361.3 | 404.2 | 531.0 | 722.8 |
| meetings | 3.8 | 3.8 | 3.8 | 3.8 | 3.8 | 3.8 |
| missions | 0.2 | 0.1 | 0.2 | 0.1 | 0.1 | 0.1 |
| moments | 710.5 | 663.7 | 589.8 | 1423.2 | 1326.9 | 1181.3 |
| nuisances | 27.6 | 81.9 | 140.7 | 53.3 | 165.2 | 283.4 |
| personal touches | 10.1 | 10.1 | 10.0 | 9.9 | 9.9 | 10.0 |
| play-outs | 3.9 | 3.4 | 2.2 | 3.5 | 3.2 | 2.3 |
| quiet troubles | 3.2 | 0.6 | 0.0 | 5.9 | 1.2 | 0.0 |
| serious illnesses | 0.3 | 0.5 | 0.9 | 0.5 | 0.6 | 1.0 |
| serious illnesses put off | 0.1 | 0.5 | 2.6 | 0.2 | 0.9 | 5.4 |
| small joys | 258.7 | 127.1 | 55.6 | 514.1 | 253.6 | 110.8 |
| small letdowns | 644.7 | 1243.1 | 2151.4 | 1196.1 | 2399.6 | 4265.8 |
| social events | 71.3 | 71.5 | 71.2 | 117.4 | 117.5 | 117.6 |
| stories | 3.4 | 3.4 | 3.3 | 4.9 | 5.0 | 5.2 |
| the game's deadly diseases | 0.7 | 0.6 | 0.4 | 0.7 | 0.5 | 0.5 |
| the game's diseases | 1.0 | 0.9 | 0.6 | 1.0 | 0.7 | 0.7 |
| the game's diseases came anyway | 0.1 | 0.1 | 0.2 | 0.1 | 0.1 | 0.2 |
| the game's diseases held back | 0.2 | 0.4 | 0.6 | 0.2 | 0.4 | 0.7 |
| two at once: Rimfolk's on the game's | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| two at once: the game's on Rimfolk's | 0.0 | 0.0 | 0.1 | 0.0 | 0.0 | 0.0 |
| two at once: the game's own two | 0.1 | 0.1 | 0.0 | 0.1 | 0.1 | 0.1 |
| two serious illnesses at once | 0.1 | 0.1 | 0.1 | 0.1 | 0.2 | 0.2 |
| wishes granted | 32.6 | 15.7 | 4.5 | 34.0 | 16.7 | 5.4 |
| wishes lapsed | 6.6 | 13.7 | 28.4 | 7.2 | 15.4 | 35.0 |
| wishes made | 39.1 | 29.4 | 33.0 | 41.7 | 32.2 | 40.5 |
| world events | 1.0 | 1.0 | 1.0 | 1.1 | 1.1 | 1.1 |

## What the model reads and assumes

From the defs: 2555 moods, 357 dilemmas, 598 events and missions, 237 encounters,
146 social events, 131 moments, 308 dreams, 28 nuisances, 144 wishes,
80 ailments and illnesses, 13 catching ones, 114 world events (589 defs for other mods left out).

From the code, read from the source each run:

| Constant | File | Value | Found |
|---|---|---|---|
| wishes wait for a new colony (days) | `CouncilGameComponent.cs` | 3 | yes |
| trust for a wish granted | `CouncilDynamics.cs` | 12 | yes |
| trust for a promised wish granted | `CouncilDynamics.cs` | 18 | yes |
| trust lost for a wish let lapse | `CouncilDynamics.cs` | 9 | yes |
| trust lost for a broken promise | `CouncilDynamics.cs` | 18 | yes |
| trust for a promise made | `CouncilDynamics.cs` | 4 | yes |
| trust kept each day (drift back to neutral) | `Standing.cs` | 0.985 | yes |
| trust: devoted from | `Standing.cs` | 60 | yes |
| trust: trusting from | `Standing.cs` | 25 | yes |
| trust: doubtful at or below | `Standing.cs` | 15 | yes |
| trust: bitter at or below | `Standing.cs` | 45 | yes |
| standards rise per day from 85% mood | `Standards.cs` | 0.06 | yes |
| standards rise per day from 70% mood | `Standards.cs` | 0.04 | yes |
| standards fall per day under 40% mood | `Standards.cs` | 0.06 | yes |
| standards fall per day otherwise | `Standards.cs` | 0.01 | yes |
| a discomfort becomes a wish, per hour | `CouncilDynamics.cs` | 0.35 | yes |
| dilemmas wait for a new colony (days) | `Dilemmas/Dilemmas.cs` | 5 | yes |
| a dilemma after a raid, per hour | `Dilemmas/Dilemmas.cs` | 0.08 | yes |
| Rimfolk's most of the storyteller's Misc pool | `Happenings/Happenings.cs` | 0.5 | yes |
| the same kind of event twice running | `Happenings/Happenings.cs` | 0.5 | yes |
| what every mission offer weighs together in the events' draw | `Missions/NeighboursFourMath.cs` | 6.8 | yes |
| encounter chance per hour: Visitor | `Strangers/Encounters.cs` | 0.1 | yes |
| stranger question per hour: Visitor | `Strangers/Encounters.cs` | 0.02 | yes |
| encounter chance per hour: Trader | `Strangers/Encounters.cs` | 0.1 | yes |
| stranger question per hour: Trader | `Strangers/Encounters.cs` | 0.02 | yes |
| encounter chance per hour: Lodger | `Strangers/Encounters.cs` | 0.05 | yes |
| stranger question per hour: Lodger | `Strangers/Encounters.cs` | 0.02 | yes |
| encounter chance per hour: Prisoner | `Strangers/Encounters.cs` | 0.03 | yes |
| stranger question per hour: Prisoner | `Strangers/Encounters.cs` | 0.004 | yes |
| encounter chance per hour: Fallen | `Strangers/Encounters.cs` | 0.25 | yes |
| stranger question per hour: Fallen | `Strangers/Encounters.cs` | 0.08 | yes |
| encounter chance per hour: Pet | `Strangers/Encounters.cs` | 0.02 | yes |
| stranger question per hour: Pet | `Strangers/Encounters.cs` | 0.002 | yes |
| encounter chance per hour: Wild | `Strangers/Encounters.cs` | 0.015 | yes |
| stranger question per hour: Wild | `Strangers/Encounters.cs` | 0.002 | yes |
| encounters per day at most | `Strangers/Encounters.cs` | 3 | yes |
| social events per day: colonists divided by | `Social/SocialEvents.cs` | 5 | yes |
| social events per day at least | `Social/SocialEvents.cs` | 0.4 | yes |
| social events per day at most | `Social/SocialEvents.cs` | 2 | yes |
| a social event, per waking hour | `Social/SocialEvents.cs` | 0.3 | yes |
| hours between one colonist's moments | `Social/Moments.cs` | 6 | yes |
| nuisance tries per colonist per hour | `Strangers/Nuisances.cs` | 0.04 | yes |
| nuisance tries per hour at most | `Strangers/Nuisances.cs` | 0.5 | yes |
| hours between one colonist's nuisances | `Strangers/Nuisances.cs` | 12 | yes |
| a dream on waking | `Dreams/Dreams.cs` | 0.3 | yes |
| hours between dreams | `Dreams/Dreams.cs` | 18 | yes |
| days between catching ailments (a map) | `Ailments/AilmentTracker.cs` | 60 | yes |
| days between serious illnesses (a map) | `Ailments/AilmentTracker.cs` | 300 | yes |
| everyday ailments at once | `Ailments/AilmentTracker.cs` | 2 | yes |
| days between two serious illnesses (the colony) | `Ailments/AilmentTracker.cs` | 30 | yes |
| world events at once | `World/WorldSituations.cs` | 2 | yes |
| a decree request, per day | `Decrees/Decrees.cs` | 0.35 | yes |
| hours between Rimfolk's questions that can wait | `Lean/LetterGap.cs` | 12 | yes |

Mirrored in `Tools/Balance/Rates.cs` (estimates, not read from anywhere):

- The storyteller sends an everyday event every 4.8 days (Cassandra); the base game's own weigh 20, and Rimfolk's events share the rest up to the code's cap.
- A big threat every 9 days. Strangers at home: visitor 12% of hours, trader 8% of hours, lodger 3% of hours, prisoner 20% of hours, fallen 2% of hours, pet 85% of hours, wild 95% of hours.
- 60% of picked events can be cast; dilemmas, encounters and social events are cast 80% of the time times how often the conditions they name hold (a tie, a memory of a death, an illness: `Rates.Gates`). Each trait a filter names reaches 7% of colonists.
- Colonists talk 0.6 times a waking hour; the moments that fit (their weight times how often their conditions hold) compete with chitchat's 1.
- A settled calendar holds 8 days (6 colonists) or 11 (12); a personal story runs 8-20 days; an ambition 8-18.
- What colonists do all day (builders, growers, crafters, cooks, researchers, hunters, doctors) and the share of days that bring each ailment's cause, by season.
- The play styles: the game's own moods around Rimfolk, how many wishes are granted and how soon, which answers are chosen, how ailments are tended, how often pressures and setbacks come:

| | well run | average | neglectful |
|---|---|---|---|
| The game's own moods (good / bad) | +34 / -8 | +26 / -13 | +18 / -22 |
| Wishes granted | 80% | 50% | 12% |
| Promises made / kept | 20% / 95% | 12% / 70% | 5% / 30% |
| Lasting discomforts that voice a wish, per colonist | 0.1 | 0.5 | 1.8 |
| Answers: best for the colony / left to the default | 70% / 5% | 35% / 20% | 10% / 65% |
| Ambitions reached | 75% | 50% | 15% |
| Ailments tended (quality) | 85% (85%) | 55% (65%) | 20% (50%) |
| Setbacks (factor on the table) | x0.6 | x1.0 | x1.6 |
| A varied table | 55% | 20% | 2% |
| The same meal again (stage 1 / 2 / 3) | 6% / 0% / 0% | 28% / 10% / 0% | 45% / 20% / 0% |
| The same work again (stage 1 / 2 / 3) | 9% / 3% / 0% | 18% / 7% / 3% | 27% / 14% / 7% |
| Strained / worn / near breaking from life alone (the heart's life is set to it) | 2% / 0% / 0% | 8% / 2% / 0% | 20% / 8% / 2% |
| The colony's ways (-4 / -2 / +2 / +4) | 0% / 8% / 35% / 10% | 2% / 13% / 20% / 4% | 5% / 20% / 10% / 0% |

Not modelled: quirks, heirlooms and the colony's trait pride (small steady moods either way), decrees' own moods
(the player's choice), secrets, vendettas and nemeses' moods (rare), the base game's moods themselves (a fixed
good and bad per play style, of which a share counts as small for the heart), battles from events, the heart's trait
factors and its feelings (fear, grief, despair: in the life), and other mods' content.
The links between systems (`Interplay/`: strain eased, bonds, wishes made likelier by a run of setbacks, stories
moved on) give no mood of their own and aren't modelled; the social events, encounters and dreams they brought
are read from the defs like any other.

The "before" column is the simulator on the code and defs as they were before the heart's good side (6 November
2026, right after phase 3 of the review); the presets' rows always use the presets as they are now. Phase 3's own
before and after are in DESIGN.md ("Balance targets", "One heart").
