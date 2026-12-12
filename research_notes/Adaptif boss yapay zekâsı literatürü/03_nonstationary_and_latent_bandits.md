# Non-stationary multi-armed bandits and latent bandits for adaptive boss attack selection

Conventions used in these notes
- T (or n, N) = number of decisions; K (or A) = number of arms; Υ_T / M / L = number of change-points (breakpoints) or stationary segments; |S| = number of latent states.
- "Dynamic regret" = reward lost compared with an oracle that always plays the currently best arm (the right notion for a boss facing a player who changes strategy).
- VERIFIED = I opened the publisher / proceedings / arXiv / Crossref page given in the link. VERIFIED-SECONDARY = bibliographic data confirmed only through a search-result snippet or through another paper's reference list (primary page blocked by bot protection or paywall). UNVERIFIED = stated from background knowledge only; do not cite without checking.
- All numbers in "Inferences" that are labelled "my calculation" are plug-ins of the thesis budget (T = 30-80, K = 4-8) into formulas quoted from the papers; they are NOT results reported in any paper.

---

## 1. Passive forgetting: D-UCB, SW-UCB, discounted / sliding-window Thompson sampling, Rexp3, EXP3 / EXP3.S

### Takeaway
Passive methods (discount or window) are the simplest and, in published experiments at long horizons, often as good as or better than change-detection methods; their theory-recommended memory length scales like sqrt(T/Υ), which at T = 30-80 gives a window of only ~20-27 pulls shared across 4-8 arms. Every published evaluation used horizons of 5,000-1,000,000 steps; none of the papers gives evidence at tens of samples, so the thesis's own simulation is the only reliable guide.

### Cited Findings

**Garivier & Moulines (2011) — D-UCB and SW-UCB** (VERIFIED)
- Citation: A. Garivier, E. Moulines, "On Upper-Confidence Bound Policies for Switching Bandit Problems", Algorithmic Learning Theory (ALT 2011), LNCS, pp. 174-188, DOI 10.1007/978-3-642-24412-4_16 — [Crossref record](https://api.crossref.org/works/10.1007/978-3-642-24412-4_16). The arXiv version is titled "On Upper-Confidence Bound Policies for Non-Stationary Bandit Problems" (arXiv:0805.3415, 2008, 24 pages) — [arXiv](https://arxiv.org/abs/0805.3415).
- Setting: stochastic rewards, abrupt changes ("distributions stay constant over epochs but change at unknown times"), arbitrary (not recurring) regimes; tuning needs the number of breakpoints Υ_T and horizon T — [arXiv abstract](https://arxiv.org/abs/0805.3415).
- D-UCB index: discounted mean X̄_t(γ,i) = (1/N_t(γ,i)) Σ_s γ^(t−s) X_s(i) 1{I_s=i}, discounted count N_t(γ,i) = Σ_s γ^(t−s) 1{I_s=i}, bonus c_t = 2B sqrt(ξ log n_t(γ) / N_t(γ,i)) with n_t(γ) = Σ_i N_t(γ,i); rewards in [0,B]; analysis needs ξ > 1/2 — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/0805.3415).
- SW-UCB index: mean over the last τ rounds only, bonus c_t = B sqrt(ξ log(min(t,τ)) / N_t(τ,i)) — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/0805.3415).
- Recommended tuning and resulting bounds: D-UCB γ = 1 − (4B)^(−1) sqrt(Υ_T/T) gives O(sqrt(T Υ_T) log T) pulls of a suboptimal arm; SW-UCB τ = 2B sqrt(T log T / Υ_T) gives O(sqrt(Υ_T T log T)). Plain words: with a known number of switches, both lose on the order of sqrt(T × number of switches) rounds (up to logs); SW-UCB is "slightly better" (sqrt(log T) vs log T) — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/0805.3415).
- Lower bound: no policy can have regret of order below sqrt(T) when abrupt changes are possible (Corollary 14); a policy that is very good in the stationary case (e.g. UCB with log T pulls of bad arms) must be bad (≥ c·T/log T) when a change occurs — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/0805.3415). Plain words: you cannot have both "learn fast when nothing changes" and "react fast when something changes"; forgetting has an unavoidable price.
- Experiments: K = 3 Bernoulli arms, T = 10^4, two breakpoints; D-UCB with γ = 1 − 1/(4 sqrt(T)), SW-UCB with τ = 4 sqrt(T log T), ξ = 1/2; D-UCB and SW-UCB performed almost equally and beat tuned EXP3.S and UCB-1; UCB-1 "was very slow to return to arm 1 after the second" breakpoint (i.e. the A→B→A return is exactly where stationary UCB fails) — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/0805.3415).

**Kocsis & Szepesvári (2006) — Discounted UCB** (VERIFIED-SECONDARY)
- The only bibliographic form I could confirm is the one printed in Garivier & Moulines' reference list: "L. Kocsis and C. Szepesvári. Discounted UCB. 2nd PASCAL Challenges Workshop, Venice, Italy, April 2006." — [ar5iv full text of Garivier & Moulines](https://ar5iv.labs.arxiv.org/html/0805.3415). It is a workshop talk, not an archival paper with a DOI; cite it as such and cite Garivier & Moulines for the analysis.

**Raj & Kalyani (2017) — Discounted Thompson Sampling (dTS)** (VERIFIED; arXiv only)
- Citation: V. Raj, S. Kalyani, "Taming Non-stationary Bandits: A Bayesian Approach", arXiv:1707.09727, 2017; the arXiv comment says "Submitted to NIPS 2017"; no journal reference is listed, so treat it as a non-peer-reviewed preprint — [arXiv](https://arxiv.org/abs/1707.09727).
- Algorithm (Bernoulli): sample θ_k ~ Beta(S_k + α0, F_k + β0) for every arm, play the argmax; then for the played arm S ← γS + r, F ← γF + (1 − r); for ALL other arms S ← γS, F ← γF. With γ = 1, α0 = β0 = 1 it is standard TS — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/1707.09727).
- Guarantee: no regret bound; the paper derives an expression for the probability of picking a suboptimal arm — [arXiv abstract](https://arxiv.org/abs/1707.09727).
- Hyperparameter: γ only; no tuning formula is given. Values actually used: γ = 0.40 (fast sinusoidal, period 100), 0.75 (slow, period 1000), 0.60 (abrupt, period 250); 4 Bernoulli arms, T = 5000, baselines TS, Dynamic TS, REXP3, D-UCB, SW-UCB, EXP3-IX; dTS and its optimistic variant dOTS were best overall, with D-UCB close in the abrupt environment — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/1707.09727).

**Trovò, Paladino, Restelli & Gatti (2020) — Sliding-Window Thompson Sampling (SW-TS)** (VERIFIED)
- Citation: F. Trovò, S. Paladino, M. Restelli, N. Gatti, "Sliding-Window Thompson Sampling for Non-Stationary Settings", Journal of Artificial Intelligence Research 68 (2020) 311-364, DOI 10.1613/jair.1.11407 — [JAIR page](https://www.jair.org/index.php/jair/article/view/11407); page range read from the PDF header — [JAIR PDF](https://www.jair.org/index.php/jair/article/download/11407/26587).
- Setting: stochastic Bernoulli rewards; abrupt, smooth, and mixed non-stationarity; regimes arbitrary — [JAIR page](https://www.jair.org/index.php/jair/article/view/11407).
- Algorithm: at each round, for each arm use Beta(S_{i,t,τ} + 1, T_{i,t,τ} − S_{i,t,τ} + 1) where S and T are successes and pulls of arm i within the last τ rounds; sample, play argmax — [JAIR PDF](https://www.jair.org/index.php/jair/article/download/11407/26587).
- Bound (abrupt case): if the number of breakpoints is constant in N and τ ∝ sqrt(N), dynamic pseudo-regret is Õ(sqrt(N)); with one phase and τ = N the bound reduces to the O(log N) of ordinary TS — [JAIR PDF](https://www.jair.org/index.php/jair/article/download/11407/26587).
- Experiments: N ∈ {10^4, 10^5, 10^6}, K ∈ {5, 10, 20, 30}, four equal phases with means redrawn uniformly; window set to τ = 4 sqrt(N log N) "as is discussed by Garivier and Moulines (2008)" — [JAIR PDF](https://www.jair.org/index.php/jair/article/download/11407/26587).
- Window sensitivity (important for the thesis): the empirically best window was always LONGER than the theoretical one, the regret penalty for using the theoretical window was below 50%, and "overestimating the length of the sliding window, is safer than" underestimating it; the best window also grows with the number of arms K because each arm needs samples — [JAIR PDF](https://www.jair.org/index.php/jair/article/download/11407/26587).

**Besbes, Gur & Zeevi (2014 / 2019) — Rexp3 and the variation budget** (VERIFIED for the arXiv/journal version)
- Citation of the version I opened: O. Besbes, Y. Gur, A. Zeevi, "Optimal Exploration-Exploitation in a Multi-Armed-Bandit Problem with Non-stationary Rewards", arXiv:1405.3316 (v1 2014, v2 2019); the text states "To appear in Stochastic Systems, 2019" and that it extends an earlier extended abstract (Besbes et al. 2014) — [arXiv](https://arxiv.org/abs/1405.3316), [ar5iv full text](https://ar5iv.labs.arxiv.org/html/1405.3316). The NeurIPS 2014 extended abstract ("Stochastic Multi-Armed-Bandit Problem with Non-stationary Rewards") was NOT opened: UNVERIFIED.
- Setting: stochastic rewards whose means drift arbitrarily (gradual or abrupt) subject to a total "variation budget" V_T = bound on Σ_t max_arm |μ_{t+1} − μ_t|; mean sequence picked by a non-adaptive adversary; benchmark is the dynamic oracle — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/1405.3316).
- Algorithm: split time into batches of length Δ = ⌈(K log K)^(1/3) (T/V_T)^(2/3)⌉ and restart Exp3 (weights reset to 1) at each batch with γ = min{1, sqrt(K log K / ((e−1)Δ))} — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/1405.3316).
- Bounds: lower bound C·K^(1/3) V_T^(1/3) T^(2/3) for any policy; Rexp3 upper bound C̄·(K log K)^(1/3) V_T^(1/3) T^(2/3). Plain words: if the total amount of drift is V_T, the best achievable loss grows like T^(2/3), which is worse than the sqrt(T) of the "few abrupt switches" model — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/1405.3316).
- Hyperparameters: needs V_T and T — [ar5iv full text](https://ar5iv.labs.arxiv.org/html/1405.3316).

**Auer, Cesa-Bianchi, Freund & Schapire (2002) — EXP3, EXP3.S** (bibliographic data VERIFIED; content not opened)
- Citation: P. Auer, N. Cesa-Bianchi, Y. Freund, R. E. Schapire, "The Nonstochastic Multiarmed Bandit Problem", SIAM Journal on Computing 32(1):48-77, 2002, DOI 10.1137/S0097539701398375 — [Crossref record](https://api.crossref.org/works/10.1137/S0097539701398375). The SIAM page itself returned HTTP 403.
- How it is used as a baseline by others: Garivier & Moulines tuned EXP3.S with α = 1/T and the true Υ_T = 2 and found it worse than D-UCB / SW-UCB on abrupt Bernoulli problems — [ar5iv](https://ar5iv.labs.arxiv.org/html/0805.3415). Liu et al. fitted regret growth exponents on a switching Bernoulli environment: Exp3.R 0.92, D-UCB 0.89, Rexp3 0.85, SW-UCB 0.84, Exp3.S 0.83, CUSUM-UCB 0.72, PHT-UCB 0.69 — [ar5iv](https://ar5iv.labs.arxiv.org/html/1711.03539). Raj & Kalyani report REXP3 "struggles early" and degrades with more arms — [ar5iv](https://ar5iv.labs.arxiv.org/html/1707.09727).

### Inferences
- My calculation, SW-UCB window from Garivier & Moulines' formula τ = 2B sqrt(T log T / Υ_T) with B = 1: T = 60, Υ = 2 gives τ ≈ 22; T = 80, Υ = 2 gives τ ≈ 26; T = 30, Υ = 1 gives τ ≈ 20. With 6 arms that is about 3-4 samples per arm inside the window; a Bernoulli mean estimated from 4 samples has standard error up to 0.25, so SW-UCB at this scale is essentially "explore every arm continuously" and its confidence bonus dominates the mean.
- My calculation, D-UCB discount γ = 1 − (1/4) sqrt(Υ_T/T): T = 60, Υ = 2 gives γ ≈ 0.954 (effective memory 1/(1−γ) ≈ 22 pulls); T = 80, Υ = 2 gives γ ≈ 0.960 (≈ 25 pulls). So the theory-recommended D-UCB and SW-UCB have practically the same memory length at the thesis's horizon.
- The dTS values reported by Raj & Kalyani (γ = 0.4-0.75, i.e. an effective memory of roughly 2-4 pulls by the geometric-series argument, which is my interpretation, not the paper's) were tuned for T = 5000 problems with periodic drift and should not be copied to a 60-pull fight.
- Trovò et al.'s finding that longer-than-theoretical windows are safer and that the best window grows with K supports choosing the window in the thesis by simulation and erring on the long side; it also supports the proposal's idea that pure forgetting is too wasteful with 4-8 arms.
- EXP3-family algorithms are designed for adversarial rewards and pay for that robustness; every stochastic piecewise-stationary experiment found above ranks them below UCB/TS variants. They are worth one line in the thesis as the "adversarial player" baseline (a player who deliberately counter-adapts), not as a main competitor.
- Rexp3's batch length formula needs V_T; with T ≤ 80 any sensible batch is a large fraction of the fight, so Rexp3 degenerates to "restart once or twice per fight" and is not a meaningful baseline at this horizon.

### Gaps
- No source found that evaluates D-UCB / SW-UCB / dTS / SW-TS at horizons below ~1000 pulls. The shortest horizons found in this literature are T = 5000 (Raj & Kalyani; Besson et al.).
- The regret bound of EXP3.S itself (commonly quoted as order sqrt(S K T log(KT)) for S switches) was not opened in the primary source: UNVERIFIED.
- The original Kocsis & Szepesvári workshop material was not located online; only the citation string is confirmed.
- Lattimore & Szepesvári, "Bandit Algorithms" (Cambridge University Press, 2020), chapter on non-stationary bandits: the book's table of contents was located by search ([Cambridge TOC](https://assets.cambridge.org/97811084/86828/toc/9781108486828_toc.pdf)) but the chapter text was not read; nothing in these notes relies on it.

---

## 2. Active change detection: CUSUM-UCB / PHT-UCB, M-UCB, GLR-klUCB, Adapt-EvE, ADSWITCH, Bayesian change-point TS, Memory Bandits

### Takeaway
Change-detection bandits restart statistics when a detector fires; their guarantees assume segments long enough for each arm to be sampled many times, which a 30-80 pull fight cannot provide. Plugging the thesis budget into the published tuning rules shows frequentist detectors (M-UCB, GLR) need on the order of the entire fight (or far more) per arm to detect a realistic Bernoulli shift, so in this regime detection must come from pooled evidence across arms (a model-based filter such as an HMM / Bayesian change-point posterior) rather than per-arm tests.

### Cited Findings

**Liu, Lee & Shroff (2018) — CD-UCB framework, CUSUM-UCB, PHT-UCB** (VERIFIED)
- Citation: F. Liu, J. Lee, N. Shroff, "A Change-Detection Based Framework for Piecewise-Stationary Multi-Armed Bandit Problem", Proc. AAAI Conference on Artificial Intelligence 32(1), 2018, DOI 10.1609/aaai.v32i1.11746 — [DOI](https://doi.org/10.1609/aaai.v32i1.11746), [arXiv:1711.03539](https://arxiv.org/abs/1711.03539) (comment "accepted by AAAI 2018"). Page numbers 3651-3658 come from a search snippet of mlanthology only (VERIFIED-SECONDARY).
- Setting: stochastic Bernoulli arms, abrupt changes, arbitrary regimes; tuning uses T and the number of changes γ_T — [ar5iv](https://ar5iv.labs.arxiv.org/html/1711.03539).
- Algorithm: UCB on observations since each arm's last restart; with probability α play a uniformly random arm (to feed the detectors); one detector per arm; on alarm reset ONLY that arm (per-arm restart) — [ar5iv](https://ar5iv.labs.arxiv.org/html/1711.03539).
- CUSUM detector: first M samples estimate the baseline mean û0; then two random walks g+ = max(0, g+ + y − û0 − ε), g− = max(0, g− + û0 − y − ε); alarm when either exceeds h. PHT replaces û0 with the running mean; no regret bound is given for PHT-UCB — [ar5iv](https://ar5iv.labs.arxiv.org/html/1711.03539).
- Assumptions: shortest segment longer than K·M; every change at least 3ε in magnitude with ε known — [ar5iv](https://ar5iv.labs.arxiv.org/html/1711.03539).
- Bound with h = (1/C1) log(T/γ_T) and α = K sqrt((C2 γ_T)/(C1 T) log(T/γ_T)): O(γ_T log T / Δ² + sqrt(T γ_T log(T/γ_T))); expected detection delay E[D] ≤ C2(h + 1) (in samples of that arm, so the wall-clock delay is multiplied by K/α under forced exploration) — [ar5iv](https://ar5iv.labs.arxiv.org/html/1711.03539).
- Hyperparameters: M, ε, h, α (four) — [ar5iv](https://ar5iv.labs.arxiv.org/html/1711.03539).
- Experiments: T = 10^5 synthetic; Yahoo! data with K = 5 and K = 100; CUSUM-UCB and PHT-UCB beat D-UCB, SW-UCB, Rexp3, Exp3.S, Exp3.R — [ar5iv](https://ar5iv.labs.arxiv.org/html/1711.03539).

**Cao, Wen, Kveton & Xie (2019) — M-UCB** (VERIFIED)
- Citation: Y. Cao, Z. Wen, B. Kveton, Y. Xie, "Nearly Optimal Adaptive Procedure with Change Detection for Piecewise-Stationary Bandit", Proc. 22nd Int. Conf. on Artificial Intelligence and Statistics (AISTATS), PMLR 89:418-427, 2019 — [PMLR](https://proceedings.mlr.press/v89/cao19a.html), [arXiv:1802.03692](https://arxiv.org/abs/1802.03692).
- Algorithm: UCB1 since last restart + deterministic uniform exploration (fraction γ) + a very simple test on the last w rewards of the played arm: alarm if |sum of newer half − sum of older half| > b; on alarm restart ALL arms (global restart) — [ar5iv](https://ar5iv.labs.arxiv.org/html/1802.03692).
- Bound: O(sqrt(M K T log T)) for M segments; plain words: nearly the best possible rate when the number of segments is known — [arXiv abstract](https://arxiv.org/abs/1802.03692).
- Tuning: w ≈ (4/δ²)[sqrt(log(2KT²)) + sqrt(log(2T))]² where δ is the smallest change to be detected; b = sqrt(w log(2KT²)/2); γ from Corollary 1; needs T, M, δ — [ar5iv](https://ar5iv.labs.arxiv.org/html/1802.03692).
- Assumption: each segment longer than L = w⌈K/γ⌉ — [ar5iv](https://ar5iv.labs.arxiv.org/html/1802.03692).
- Experiments: w = 800, change-points every 20,000 steps; Yahoo! data T = 432,000, K = 6, M = 9; M-UCB cut regret ~50% vs EXP3/EXP3.S and ~60% vs SW-UCB / D-UCB — [ar5iv](https://ar5iv.labs.arxiv.org/html/1802.03692).

**Besson, Kaufmann, Maillard & Seznec (2022) — GLR-klUCB** (VERIFIED)
- Citation: L. Besson, E. Kaufmann, O.-A. Maillard, J. Seznec, "Efficient Change-Point Detection for Tackling Piecewise-Stationary Bandits", Journal of Machine Learning Research 23, 2022 — [JMLR page located by search](https://jmlr.org/papers/v23/20-1384.html), [arXiv:1902.01575](https://arxiv.org/abs/1902.01575). Issue/pages "23(77):1-40" come from a search snippet (VERIFIED-SECONDARY).
- Setting: stochastic bounded rewards, abrupt changes, arbitrary regimes; does NOT need the number of changes or the size of the changes — [arXiv abstract](https://arxiv.org/abs/1902.01575).
- Algorithm: kl-UCB since last restart + forced exploration at rate α_k + Bernoulli Generalised Likelihood Ratio test on each arm's sample stream: statistic sup_s [s·kl(μ̂_{1:s}, μ̂_{1:n}) + (n − s)·kl(μ̂_{s+1:n}, μ̂_{1:n})], alarm when it exceeds β(n, δ); the paper recommends β(n, δ) = ln(n^(3/2)/δ) in practice; local (per-arm) or global restart — [ar5iv](https://ar5iv.labs.arxiv.org/html/1902.01575).
- Bound: O(sqrt(Υ_T A T ln T)) on "easy" instances (segments long relative to detection delays) with α_k = α0 sqrt(kA ln T / T), δ = T^(−γ); experiments use δ = 1/sqrt(T) — [ar5iv](https://ar5iv.labs.arxiv.org/html/1902.01575).
- Detection delay: of the order (1/Δ²) ln(1/δ) samples of the changed arm, and the change must itself occur after about that many pre-change samples — [ar5iv](https://ar5iv.labs.arxiv.org/html/1902.01575).
- Experiments (the most useful published head-to-head): A = 3 or 5 Bernoulli arms, 4-6 breakpoints, T ∈ {5000, 10000, 20000, 100000}; baselines Oracle-restart klUCB, klUCB, Exp3.S, SW-klUCB, D-klUCB, AdSwitch, M-klUCB, CUSUM-klUCB. At the SHORTEST horizon T = 5000, the passive SW-klUCB (Problem 1) or even plain stationary klUCB (Problem 2) had the lowest regret; GLR-klUCB only became clearly best at T ≥ 20000. The authors state the asymptotic regime of their analysis is reached only for T ≥ 20000 on Problem 2. M-UCB and CUSUM-UCB were sensitive to tuning; CUSUM with ε = 0.05 produced false alarms — [ar5iv](https://ar5iv.labs.arxiv.org/html/1902.01575).

**Auer, Gajane & Ortner (2019) — ADSWITCH** (VERIFIED)
- Citation: P. Auer, P. Gajane, R. Ortner, "Adaptively Tracking the Best Bandit Arm with an Unknown Number of Distribution Changes", Proc. 32nd Conference on Learning Theory (COLT), PMLR 99:138-158, 2019 — [PMLR](https://proceedings.mlr.press/v99/auer19a.html).
- Claim: first algorithm with (nearly) optimal minimax regret against the optimal non-stationary policy WITHOUT being tuned to the number of changes — [PMLR](https://proceedings.mlr.press/v99/auer19a.html).
- Practical note from a third party: Besson et al. could only afford 50 repetitions for AdSwitch (versus 1000 for others), i.e. it is computationally heavy, and it was not the best performer in their tables — [ar5iv](https://ar5iv.labs.arxiv.org/html/1902.01575).

**Hartland, Gelly, Baskiotis, Teytaud & Sebag (2006) — Adapt-EvE** (VERIFIED-SECONDARY)
- Citation as found: C. Hartland, S. Gelly, N. Baskiotis, O. Teytaud, M. Sebag, "Multi-armed Bandit, Dynamic Environments and Meta-Bandits", 2006, HAL hal-00113668; a later paper's reference list places it at the NIPS 2006 workshop "Online Trading of Exploration and Exploitation" — [HAL record located by search](https://hal.archives-ouvertes.fr/hal-00113668/en/) (the HAL page itself was blocked by bot protection when fetched).
- Content per search snippet: Adapt-EvE extends UCB-Tuned to abruptly changing environments with a change-point test, a γ-restart strategy that discounts memory, and a "meta-bandit" that decides, as a second bandit problem, whether to trust the restarted learner or the old one after an alarm — [HAL record located by search](https://hal.archives-ouvertes.fr/hal-00113668/en/). Trovò et al. also cite Hartland et al. (2006) for the motivation that general-purpose bandits fail under non-stationarity — [JAIR PDF](https://www.jair.org/index.php/jair/article/download/11407/26587).

**Mellor & Shapiro (2013) — Change-Point Thompson Sampling (CTS)** (VERIFIED)
- Citation: J. Mellor, J. Shapiro, "Thompson Sampling in Switching Environments with Bayesian Online Change Detection", Proc. 16th Int. Conf. on Artificial Intelligence and Statistics (AISTATS), PMLR 31:442-450, 2013 — [PMLR](https://proceedings.mlr.press/v31/mellor13a.html), [arXiv:1302.3721](https://arxiv.org/abs/1302.3721). Note the exact title says "Change Detection" on PMLR and "Change Point Detection" on arXiv.
- Setting: stochastic, abrupt switches at a constant switching rate (a geometric / hazard-rate model, i.e. a memoryless Markov switching process); variants for global switching (all arms change together) and per-arm switching, with the switch rate known or inferred — [arXiv abstract](https://arxiv.org/abs/1302.3721).
- Guarantee: none (no regret bound in the abstract); evaluation on four synthetic environments plus Yahoo! click data and foreign-exchange data — [arXiv abstract](https://arxiv.org/abs/1302.3721).

**Alami, Maillard & Féraud (2017) — Memory Bandits** (VERIFIED-SECONDARY)
- Citation as found: R. Alami, O. Maillard, R. Féraud, "Memory Bandits: a Bayesian approach for the Switching Bandit Problem", listed by its HAL/CORE record as NIPS 2017 (Long Beach) — [CORE copy located by search](https://core.ac.uk/download/163070276.pdf) (direct fetch returned HTTP 403; it is a workshop-type contribution, check HAL for the exact track before citing).
- Content per search snippet: extends Thompson sampling to switching bandits, building on Mellor & Shapiro; each "expert" is a Thompson-sampling procedure started at a given time, and experts are weighted by posterior probability and combined by Bayesian aggregation — [CORE copy located by search](https://core.ac.uk/download/163011545.pdf).

### Inferences
- Naming trap: in "Memory Bandits" the "memory" is the set of run-length experts (how long ago the last change happened), NOT a store of past regimes that can be recalled on an A→B→A return. Based on the description above it does not reuse old-regime statistics. (Inference from the snippet-level description; the full text was not readable.)
- My calculation, M-UCB window from the paper's formula w ≈ (4/δ²)[sqrt(log(2KT²)) + sqrt(log(2T))]² with K = 6, T = 60: for a change of δ = 0.5 in hit probability, w ≈ 476 samples of ONE arm; even for δ = 1 (an attack going from always-hit to never-hit), w ≈ 119. A whole fight is 30-80 pulls across all arms, so M-UCB with theoretically valid thresholds can never fire. It can only be run with hand-set (w, b), losing its guarantee.
- My calculation, GLR test with the practical threshold β(n, δ) = ln(n^(3/2)/δ), δ = 1/sqrt(60) ≈ 0.13: for the most extreme possible change (an arm's rewards go from all 1s to all 0s, statistic = n·ln 2) the test first fires at n = 8 samples of that arm (4 before, 4 after). For a realistic shift of hit probability 0.8 → 0.3 the expected statistic is about 0.13 per sample, and the threshold is only crossed at roughly n ≈ 65 samples of that single arm. So per-arm sequential tests are structurally too slow for this horizon unless only very large shifts matter.
- Consequence for the thesis design: detection has to pool evidence across all arms (the hidden player strategy changes the hit probability of all attacks at once, which is the "global switching" case of Mellor & Shapiro and the single-latent-state case of latent bandits). A 2-state HMM filter does exactly this pooling: every pull, of whatever arm, updates one shared belief. This is the strongest theoretical argument for the proposal's HMM component over CUSUM/GLR-style detectors.
- The Besson et al. tables show that at the shortest horizon tested (T = 5000) passive forgetting or even no forgetting beat change detection. A fortiori, at T = 60 a thesis should expect stationary TS/UCB and SW/discounted variants to be hard-to-beat baselines, and should report them.
- CUSUM-UCB needs four hyperparameters and its assumption "segment longer than K·M" already consumes the fight for K = 6 and any M ≥ 5.

### Gaps
- No paper found reports detection delay for Bernoulli bandit rewards at n < 100 samples; the figures above are my plug-in calculations, not published results.
- Adapt-EvE and Memory Bandits full texts could not be opened (HAL bot protection, CORE 403); their descriptions rest on search snippets.
- ADSWITCH's explicit bound was not extracted (abstract only); commonly quoted as order sqrt(K L T log T): UNVERIFIED.

---

## 3. Latent bandits and regime-switching bandits: how close are they to "HMM filter + bandit + per-strategy memory"?

### Takeaway
The proposal's core idea is already a named problem class. "Non-Stationary Latent Bandits" (Hong et al., arXiv 2020) is precisely a bandit whose reward model is selected by a hidden Markov-chain state, solved by Thompson sampling on an HMM forward-filter posterior, with reward models and transition matrix learned OFFLINE (mTS) or given as priors and refined ONLINE (umTS); "Regime Switching Bandits" (Zhou et al., NeurIPS 2021) is the same model with everything learned online by spectral HMM estimation, at a T^(2/3) rate and long exploration phases unsuitable for 30-80 pulls. The closest work to the proposal's specific "change detector + stored statistics of past regimes re-injected" mechanism is Re et al. (ECML-PKDD 2021).

### Cited Findings

**Maillard & Mannor (2014) — Latent Bandits** (VERIFIED)
- Citation: O.-A. Maillard, S. Mannor, "Latent Bandits", Proc. 31st Int. Conf. on Machine Learning (ICML), PMLR 32(1):136-144, 2014 — [PMLR](https://proceedings.mlr.press/v32/maillard14.html).
- Setting: reward distributions indexed by (arm, type); types fall into a small number of clusters; three cases: (1) all cluster reward distributions known, only the current type's cluster unknown; (2) multiple classes; (3) agnostic, nothing known. Stationary latent state (no switching). Algorithms with non-trivial regret for each — [PMLR](https://proceedings.mlr.press/v32/maillard14.html).

**Zhou & Brunskill (2016) — Latent Contextual Bandits** (VERIFIED)
- Citation: L. Zhou, E. Brunskill, "Latent Contextual Bandits and their Application to Personalized Recommendations for New Users", 25th International Joint Conference on Artificial Intelligence (IJCAI 2016), arXiv:1604.06743 — [arXiv](https://arxiv.org/abs/1604.06743).
- Idea: learn a set of latent user classes from PRIOR users and exploit them for a NEW user (cold start); claims a better regret bound than existing contextual bandits; evaluated on a large real dataset and a preliminary user study — [arXiv](https://arxiv.org/abs/1604.06743). This is the "several fights / several players" transfer pattern.

**Hong, Kveton, Zaheer, Chow, Ahmed & Boutilier (2020) — Latent Bandits Revisited** (VERIFIED)
- Citation: J. Hong, B. Kveton, M. Zaheer, Y. Chow, A. Ahmed, C. Boutilier, "Latent Bandits Revisited", Advances in Neural Information Processing Systems 33 (NeurIPS 2020) — [NeurIPS proceedings](https://proceedings.neurips.cc/paper/2020/hash/9b7c8d13e4b2f08895fb7bcead930b46-Abstract.html), [arXiv:2006.08714](https://arxiv.org/abs/2006.08714).
- Setting: the agent knows (from offline learning) the reward model of every arm under every latent state, but not which latent state it is in; the latent state is FIXED during the interaction; stochastic σ-sub-Gaussian rewards — [ar5iv](https://ar5iv.labs.arxiv.org/html/2006.08714).
- Algorithms: mUCB (keep the set of latent states still consistent with observed rewards, act optimistically over that set), mTS (posterior over latent states P_t(s) ∝ P_1(s) Π_ℓ P(R_ℓ | A_ℓ, s); sample a state, play its best arm), and misspecification-aware versions mmUCB / mmTS (mmTS samples the state AND the reward-model parameters jointly from a conjugate posterior) — [ar5iv](https://ar5iv.labs.arxiv.org/html/2006.08714).
- Bound: regret ≤ 3|S| + 2σ sqrt(6 |S| n log n) for mUCB (and Bayes regret for mTS). Plain words: the cost depends on the number of latent states, not on the number of arms; compare with the sqrt(K n) order for learning K independent arms. With model error ε (holding with probability 1−δ) an extra nδ + 2nε is paid: a wrong offline model costs regret linearly — [ar5iv](https://ar5iv.labs.arxiv.org/html/2006.08714).
- Experiments at SHORT horizons (most relevant published evidence for the thesis): 10 arms, 5 latent states, Gaussian noise σ = 0.5, horizon at most 500; with accurate offline models mUCB/mTS beat UCB1 and TS; with noisy offline models mTS degrades and mmTS is better; in the worst 10% of runs plain UCB1/TS beat the non-robust mUCB/mTS — [ar5iv](https://ar5iv.labs.arxiv.org/html/2006.08714).

**Hong, Kveton, Zaheer, Chow, Ahmed, Ghavamzadeh & Boutilier (2020) — Non-Stationary Latent Bandits** (VERIFIED; arXiv only)
- Citation: J. Hong, B. Kveton, M. Zaheer, Y. Chow, A. Ahmed, M. Ghavamzadeh, C. Boutilier, "Non-Stationary Latent Bandits", arXiv:2012.00386, 1 Dec 2020, 15 pages. The arXiv page lists no conference or journal; cite as a preprint — [arXiv](https://arxiv.org/abs/2012.00386).
- Model: latent state S_1 ~ P_1, S_t ~ P(· | S_{t−1}; φ) with φ an |S| × |S| transition matrix (a Markov chain); reward depends on (context, arm, latent state); actions do not influence the latent state; described as a special POMDP. The paper does not use the word "HMM" but its belief update is the HMM forward filter — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).
- What is offline vs online: in mTS both the per-state reward models θ* and the transition matrix φ* are assumed known (learned offline); in umTS only PRIORS over them are known (exponential-family conjugate priors on rewards per state, a Dirichlet prior on each transition row) and both are refined online by posterior sampling — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).
- mTS update (Eq. 4): P_{t+1}(s') ∝ Σ_s P_t(s) · P(s' | s; φ*) · P(R_t | A_t, X_t, s; θ*); sample B_t ~ P_t; play argmax_a μ(a, X_t, B_t; θ*) — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).
- umTS: exact joint posterior over state trajectory and model is intractable; the practical version is a particle filter where each particle carries a latent trajectory, a sampled reward model and a sampled transition matrix, weights are updated by the reward likelihood, and particles are resampled when the effective sample size is low — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).
- Bounds: Bayes regret O(n^(2/3) sqrt(|S| L̃ log n)) for mTS, with L̃ = 1 + p·n the expected number of switches (p = probability of leaving a state); umTS adds δn + εn for model uncertainty. No dependence on the number of arms. The authors call the bound conservative; it is only sublinear if switches are rare (p of order 1/n) — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).
- Experiments: 5 arms, 5 latent states, n = 2000, changes every 200 rounds or with probability 0.0025; MovieLens 1M with 20 arms, 5 latent states; baselines CD-UCB / CD-TS (change detector), Exp3.S / Exp4.S; model-based TS beat all baselines "especially at short horizons"; umTS beat mTS when the offline model was imperfect. Dirichlet prior used: 796 pseudo-counts on self-transition vs 1 elsewhere (a strongly "sticky" prior) — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).
- The paper claims to be the first to extend latent bandits to evolving latent states and cites Bayesian policy reuse (Rosman et al. 2016) as related work — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).

**Zhou, Xiong, Chen & Gao (2021) — Regime Switching Bandits** (VERIFIED)
- Citation: X. Zhou, Y. Xiong, N. Chen, X. Gao, "Regime Switching Bandits", Advances in Neural Information Processing Systems 34 (NeurIPS 2021) — [NeurIPS proceedings](https://proceedings.neurips.cc/paper/2021/hash/240ac9371ec2671ae99847c3ae2e6384-Abstract.html), [arXiv:2001.09390](https://arxiv.org/abs/2001.09390).
- Model: I arms, one common hidden regime following an M-state Markov chain with transition matrix P; Bernoulli rewards with mean matrix μ (M × I); the agent knows only M and I; P, μ and the current regime are all unknown — [ar5iv](https://ar5iv.labs.arxiv.org/html/2001.09390).
- Algorithm SEEU: episodes of (a) pure uniform-random exploration for τ1 steps, during which the arm-reward pairs form an ordinary HMM whose parameters are estimated by a spectral method of moments, then (b) exploitation for τ2·sqrt(k) steps using the optimistic model in a confidence set and the optimal belief-based POMDP policy. Hyperparameters: initial belief, δ, τ1, τ2; the planning step assumes an optimisation oracle (no efficient method given) — [ar5iv](https://ar5iv.labs.arxiv.org/html/2001.09390).
- Assumptions: P invertible; μ full row rank (so M ≤ I); every transition probability strictly positive — [ar5iv](https://ar5iv.labs.arxiv.org/html/2001.09390).
- Bound: regret O(T^(2/3) sqrt(log T)) against the best POMDP policy that knows P and μ but not the regime (a stronger benchmark than "best fixed arm", weaker than "knows the regime") — [ar5iv](https://ar5iv.labs.arxiv.org/html/2001.09390).
- Experiment: 2 hidden states, 2 arms; SW-UCB (tuned window), Exp3.S and ε-greedy show near-linear regret against this benchmark, SEEU shows the T^(2/3) slope. The authors argue windowed/switching baselines fail here because the number of regime changes is linear in T — [ar5iv](https://ar5iv.labs.arxiv.org/html/2001.09390).

**Russo, Metelli & Restelli (2024) — Switching Latent Bandits** (VERIFIED-SECONDARY)
- Citation as found: A. Russo, A. M. Metelli, M. Restelli, "Switching Latent Bandits", Transactions on Machine Learning Research, 2024 (earlier version at EWRL 2023) — [mlanthology record located by search](https://mlanthology.org/tmlr/2024/russo2024tmlr-switching), [DBLP record located by search](https://dblp.dagstuhl.de/rec/journals/tmlr/RussoMR24.html).
- Setting per search snippet: latent state evolves by a Markov chain; the per-state reward distributions are KNOWN; the goal is to LEARN THE TRANSITION MATRIX online; an explore-then-commit algorithm (SL-EC) with Õ(T^(2/3)) regret — [Politecnico di Milano repository record](https://re.public.polimi.it/handle/11311/1287330). This is the mirror image of the thesis's situation (thesis: transition model can be fixed by design, arm statistics are learned).

**Re, Chiusano, Trovò, Carrera, Boracchi & Restelli (2021) — change detection + recurring concepts** (VERIFIED via anthology record; full text not readable)
- Citation: G. Re, F. Chiusano, F. Trovò, D. Carrera, G. Boracchi, M. Restelli, "Exploiting History Data for Nonstationary Multi-Armed Bandit", ECML-PKDD 2021, pp. 51-66, DOI 10.1007/978-3-030-86486-6_4 — [mlanthology record](https://mlanthology.org/ecmlpkdd/2021/re2021ecmlpkdd-exploiting).
- Content (abstract): active (change-detection) bandits "don't reuse past information when the same conditions recur"; the paper proposes a framework for abruptly changing settings that combines break-point prediction (estimate when the past change happened, so post-change samples are kept rather than discarded) with recurring-concept definitions tailored to bandits (reuse information from a recurring state when appropriate); the framework does not change the regret order of the underlying active algorithms; synthetic and real-data experiments show benefits — [mlanthology record](https://mlanthology.org/ecmlpkdd/2021/re2021ecmlpkdd-exploiting).

**Shivaswamy & Joachims (2012) — bandits with history (warm start)** (VERIFIED)
- Citation: P. Shivaswamy, T. Joachims, "Multi-armed Bandit Problems with History", Proc. 15th Int. Conf. on Artificial Intelligence and Statistics (AISTATS), PMLR 22:1046-1054, 2012 — [PMLR](https://proceedings.mlr.press/v22/shivaswamy12.html).
- Result: stochastic bandit where some arms have already been observed before the algorithm starts; three algorithms that fold the historic observations in; "a logarithmic amount of historic data can reduce regret from logarithmic to constant" — [PMLR](https://proceedings.mlr.press/v22/shivaswamy12.html).

**Saber, Saci, Maillard & Durand (2021) — Routine Bandits** (VERIFIED-SECONDARY)
- Citation as found: H. Saber, L. Saci, O.-A. Maillard, A. Durand, "Routine Bandits: Minimizing Regret on Recurring Problems", ECML-PKDD 2021, pp. 3-18, DOI 10.1007/978-3-030-86486-6_1 — [mlanthology record located by search](https://mlanthology.org/ecmlpkdd/2021/saber2021ecmlpkdd-routine). Abstract not read; the title indicates a learner that repeatedly faces one of a finite set of recurring bandit instances.

**Bayesian Policy Reuse / BPR+ (opponent-switching literature)** (VERIFIED-SECONDARY)
- Per search results: BPR (Rosman, Hawasly & Ramamoorthy, Machine Learning, 2016) keeps a belief over known task types, updated every interaction, and selects the policy with the best expected reward under that belief; BPR+ (Hernandez-Leal, Rosman, Taylor, Sucar & de Cote, AAMAS 2016 extended abstract) extends it to opponents whose strategy switches, adds exploration to detect switches, and learns new opponent models online; Deep BPR+ is Zheng et al., NeurIPS 2018 — [NeurIPS 2018 page for Deep BPR+](https://proceedings.neurips.cc/paper/2018/hash/85422afb467e9456013a2a51d4dff702-Abstract.html), [AAMAS 2016 extended abstract PDF](https://ifaamas.csc.liv.ac.uk/Proceedings/aamas2016/pdfs/p1315.pdf). Hong et al. (2020) explicitly list Bayesian policy reuse as related work to latent bandits — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).

### Inferences
- Mapping of the thesis proposal onto the literature:
  - "2-state HMM filter over hidden player strategy" + "per-strategy arm statistics" = the model of Non-Stationary Latent Bandits with |S| = 2 and K = 4-8 Bernoulli arms. The proposal's HMM filter IS Eq. 4 of that paper.
  - The proposal differs in two ways: (a) it does not assume per-state reward models are known offline; it learns them during play (closest to umTS, which needs priors and a particle filter); (b) it uses SW-UCB as the acting rule and injects stored statistics as capped pseudo-observations, which is a warm-start heuristic (Shivaswamy & Joachims) combined with recurring-concept reuse (Re et al.), rather than posterior sampling.
  - Regime Switching Bandits has the same generative model as the proposal and learns everything online, but only through long uniform-exploration phases and a spectral estimator; with T = 30-80 and K = 4-8 the estimator has far too little data, so it is a related-work citation, not a feasible baseline.
- Therefore "HMM + bandit + memory" is NOT a novel problem formulation: the formulation is known (Hong et al. 2020; Zhou et al. 2021; Russo et al. 2024) and "change detection + recalling a previous regime's statistics" is known (Re et al. 2021; BPR+). What does not appear in the sources found is (i) this particular combination (HMM posterior gating a windowed UCB with capped pseudo-counts), (ii) any evaluation at tens of pulls, and (iii) any application to boss / enemy attack selection. The defensible novelty claim is the application and the extreme short-horizon regime, not the algorithmic idea.
- The n^(2/3) bounds of both Hong et al. and Zhou et al. are far from tight at tiny horizons and should be presented in the thesis only as "sublinear, depends on number of latent states rather than number of arms", not as quantitative predictions.
- The "sticky" Dirichlet prior in Hong et al. (796 : 1) corresponds to an expected dwell time of several hundred rounds. For a fight where the player may switch strategy two or three times in 60 decisions, a self-transition probability of roughly 0.93-0.97 (dwell 15-30 decisions) is the analogous design choice; this is my scaling, not a published recommendation.
- Hong et al.'s finding that non-robust mTS/mUCB lose to plain UCB1/TS in the worst 10% of runs when the offline model is wrong is a direct warning for the proposal: the stored per-strategy statistics must be treated as uncertain (this justifies the CAP on pseudo-observations, which plays the role of the ε-robustness in mmTS/umTS).

### Gaps
- "Chen et al. on recurring/seasonal non-stationarity" named in the brief: no such paper could be identified with confidence in the searches run; not cited. The recurring-regime works actually found are Re et al. (2021) and Saber et al. (2021).
- Restless bandits with hidden Markov states: only seen as related work in Zhou et al. (they cite Guha et al. 2010, Ortner et al. 2014, Slivkins & Upfal 2008 and distinguish them because each restless arm has its OWN chain, whereas here one common chain drives all arms — [ar5iv](https://ar5iv.labs.arxiv.org/html/2001.09390)); those primary papers were not opened: UNVERIFIED.
- Whether Non-Stationary Latent Bandits was later published at a peer-reviewed venue could not be established; the arXiv record shows none.
- Full texts of Re et al. (2021), Russo et al. (2024), Saber et al. (2021) and the BPR papers were not readable (403 / not fetched); exact mechanisms (e.g. which statistical test declares a concept "recurring") must be checked in the papers before detailed claims are made.

---

## 4. Combining an HMM posterior with per-state Beta-Bernoulli arm posteriors: an implementable recipe

### Takeaway
Yes: the principled combination is posterior (Thompson) sampling over the pair (latent state, reward model), exactly mTS / umTS of Hong et al.; with Bernoulli rewards and Beta priors every step is closed-form except the joint state-trajectory posterior, which the paper approximates with a small particle filter. A UCB analogue exists only as an analysis device (SW-mUCB), so the TS form is the one to implement.

### Cited Findings
- mTS (known per-state models): keep belief P_t over latent states; each round sample B_t ~ P_t, play A_t = argmax_a μ(a, B_t), observe R_t, update P_{t+1}(s') ∝ Σ_s P_t(s) P(s'|s) P(R_t | A_t, s) — [ar5iv, Non-Stationary Latent Bandits](https://ar5iv.labs.arxiv.org/html/2012.00386).
- umTS (uncertain models): sample (B_t, θ) jointly from the posterior over latent state and reward parameters, play argmax_a μ(a, B_t; θ); the exact posterior sums over all latent trajectories and is "computation-inefficient", so Algorithm 3 uses N particles, each with its own trajectory B_{1:t}, reward model θ (conjugate posterior updated with that particle's sufficient statistics) and transition matrix φ (Dirichlet posterior updated with that particle's transition counts); action = argmax of the weight-averaged predicted means; reweight by the likelihood of R_t; resample when the effective sample size (Σ w²)^(−1) is small — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).
- Stationary-latent-state version (mmTS): sample the state from its marginal posterior, then the parameters from the conditional conjugate posterior; exact for exponential families — [ar5iv, Latent Bandits Revisited](https://ar5iv.labs.arxiv.org/html/2006.08714).
- mUCB: maintain the set of latent states whose predicted rewards are consistent with what was observed (gap statistic G_t(s) ≤ σ sqrt(6 N_t(s) log n)) and act optimistically over (state, arm) in that set — [ar5iv](https://ar5iv.labs.arxiv.org/html/2006.08714). SW-mUCB (sliding-window version) is used in the non-stationary paper only to prove the bound, not as the deployed policy — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).
- Global-switching Bayesian change-point TS is the model-free sibling: Thompson sampling over a posterior on "time since last switch", all arms switching together — [arXiv, Mellor & Shapiro](https://arxiv.org/abs/1302.3721).

### Inferences
Concrete algorithm for the thesis setting (|S| = 2 strategies, K arms, Bernoulli hit/miss). Steps 1-4 follow Hong et al.'s Algorithm 3 specialised to Beta-Bernoulli; the "soft-count" shortcut in step 5 is my simplification and is NOT from the paper.

1. State. For each particle i = 1..N (N around 50-200 is ample for 2 states): current latent state b_i ∈ {0,1}; Beta parameters (α_i[s][a], β_i[s][a]) for every state s and arm a; weight w_i. Transition matrix: either fixed by design, P(stay) = ρ (e.g. 0.9-0.97), or per-particle Dirichlet counts c_i[s][s'] with a sticky prior.
2. Act. For each particle draw θ_i[a] ~ Beta(α_i[b_i][a], β_i[b_i][a]) for all arms (or use the posterior mean). Either (TS form) pick one particle with probability w_i and play argmax_a θ_i[a]; or (weighted form used in the paper) play argmax_a Σ_i w_i θ_i[a].
3. Observe r ∈ {0,1} for the played arm a. Reweight each particle by the predictive likelihood: w_i ← w_i × m_i^r (1 − m_i)^(1−r), with m_i = α_i[b_i][a] / (α_i[b_i][a] + β_i[b_i][a]); normalise.
4. Learn and propagate. In each particle: α_i[b_i][a] += r, β_i[b_i][a] += 1 − r (this is the "per-strategy memory": statistics of state 0 are untouched while the particle believes it is in state 1 and are immediately available again on return, which gives the A→B→A recall for free). Then sample the next state b_i' from the transition row of b_i (updating Dirichlet counts if the transition matrix is learned). If (Σ w_i²)^(−1) < N/2, resample particles.
5. Cheap deterministic approximation (my simplification; label it as a heuristic in the thesis): keep ONE belief vector p_t(s) updated by the forward filter using current posterior means as emission probabilities, and ONE table of Beta parameters updated with fractional counts α[s][a] += p_t(s)·r, β[s][a] += p_t(s)·(1−r). Act by sampling s ~ p_t then Thompson-sampling within state s. This is an online-EM-style approximation of umTS; it loses the posterior correlation between "which state" and "what the state's statistics are", and it suffers from label symmetry (both states start identical), so the two states must be initialised asymmetrically or seeded from previous fights.
6. Relation to the current proposal. The proposal's "capped pseudo-observations" is a tempered version of step 4's memory: capping α + β for a recalled state at some N_cap is equivalent to treating the stored statistics as a prior worth at most N_cap pulls, the same role the prior-strength / ε-robustness plays in mmTS/umTS. Using SW-UCB instead of TS as the acting rule adds a second forgetting mechanism on top of the HMM, which is not needed in the model-based formulation; an ablation "HMM-TS without window" versus "HMM + SW-UCB" is the natural experiment.
- Identifiability caveat (my reasoning): with nothing known in advance, two latent states and ~60 Bernoulli observations spread over 4-8 arms, the per-state models are learned from roughly 4-7 samples per (state, arm) cell even with perfect state knowledge. The latent-bandit advantage quoted in the literature (dependence on |S| rather than K) only materialises when the per-state models come from somewhere else: earlier fights of the same player, other players, or designer-authored strategy prototypes. This is the offline/online split in Hong et al. and it should be made explicit in the thesis.

### Gaps
- No source found gives a regret guarantee for the soft-count (fractional update) approximation in step 5, nor for a particle filter with a fixed small number of particles; Hong et al. analyse the exact posterior only.
- No published Beta-Bernoulli-specific pseudocode for umTS was found; the specialisation above is mine and should be validated in simulation.

---

## 5. Bandits in games: opponent adaptation, content / difficulty selection

### Takeaway
Bandits are used in game AI mostly for strategy / controller selection between matches (RTS bots), inside tree search (UCT, naive sampling), and for player modelling or experience adaptation; the nearest precedent to the thesis is Sato et al. (2015), who used Sliding-Window UCB to switch between rule-based controllers of a fighting-game AI on FightingICE. Evaluations are typically win rates against fixed bots or small user studies with very few interactions per player.

### Cited Findings
- **Fighting game, SW-UCB (closest precedent)** (VERIFIED-SECONDARY): N. Sato, S. Temsiririrkkul, S. Sone, K. Ikeda, "Adaptive Fighting Game Computer Player by Switching Multiple Rule-based Controllers", 2015; per search results it combines several rule-based players as controllers, switches among them at regular time intervals, and selects the controller with Sliding-Window UCB because the opponent makes the problem non-stationary; built from 3 rule-based players on FightingICE; the combined player outperformed each of the 3 component players and improved slightly against an online-learning opponent — [JAIST repository record](https://dspace.jaist.ac.jp/dspace/handle/10119/12993), [CORE copy](https://core.ac.uk/download/58967969.pdf) (direct fetch returned HTTP 403; venue was reported by the search tool as a 2015 IEEE conference and must be confirmed on the repository page).
- **Player modelling with bandits, very short horizon** (VERIFIED): R. C. Gray, J. Zhu, D. Arigo, E. Forman, S. Ontañón, "Player Modeling via Multi-Armed Bandits", Proc. International Conference on the Foundations of Digital Games (FDG 2020), arXiv:2102.05264 — [arXiv](https://arxiv.org/abs/2102.05264).
  - Arms: 3 configurations of social-comparison content shown per day; reward: average of z-scored daily steps and self-reported motivation; horizon: 21 decisions per player — [ar5iv](https://ar5iv.labs.arxiv.org/html/2102.05264).
  - Method: because standard bandit evaluations look at behaviour "in the limit", the authors tuned and compared strategies in SIMULATION before the user study (Random, UCB1, ε-greedy, ε-first, ε-decreasing, regression variants; up to 50 million simulated trials) and chose ε-decreasing with a 9-step forced exploration phase (each arm 3 times) — [ar5iv](https://ar5iv.labs.arxiv.org/html/2102.05264).
  - User study: 53 enrolled, 48 completed ≥ 14 days (25 random-arm control, 23 bandit); change in motivation 0.111 vs 0.013 (p = 0.047); change in steps not significant (p = 0.764) — [ar5iv](https://ar5iv.labs.arxiv.org/html/2102.05264).
- **RTS strategy selection** (VERIFIED-SECONDARY): A. R. Tavares, H. Azpúrua, A. Santos, L. Chaimowicz, "Rock, Paper, StarCraft: Strategy Selection in Real-Time Strategy Games", AIIDE 2016 (pp. 93-99 per search snippet) — [AAAI OJS page](https://ojs.aaai.org/index.php/AIIDE/article/view/12857). Per search summary it frames choosing among whole bots/strategies as a game, compares Nash-equilibrium play with safe opponent exploitation using AIIDE 2015 tournament bots, and finds that deviating from Nash to exploit weaker opponents can pay off. Note: per this summary the paper is about game-theoretic strategy selection; I could not confirm that it uses UCB specifically.
- **Combinatorial bandits in RTS search** (VERIFIED-SECONDARY): S. Ontañón, "The Combinatorial Multi-Armed Bandit Problem and Its Application to Real-Time Strategy Games", AIIDE 2013 — [AAAI OJS page](https://ojs.aaai.org/index.php/AIIDE/article/view/12681); journal version S. Ontañón, "Combinatorial Multi-armed Bandits for Real-Time Strategy Games", Journal of Artificial Intelligence Research 58:665-702, 2017 — [JAIR page](https://jair.org/index.php/jair/article/view/11053). These use bandits (naive sampling) INSIDE Monte Carlo tree search to cope with huge branching factors; this is action sampling during planning, not adaptation to a changing human.
- **Bandit literature using opponent-style evaluation**: the opponent-switching line (BPR+, Deep BPR+) evaluates on repeated games against opponents that switch among a library of strategies — [Deep BPR+ at NeurIPS 2018](https://proceedings.neurips.cc/paper/2018/hash/85422afb467e9456013a2a51d4dff702-Abstract.html).

### Inferences
- Sato et al. is the single most important related-work item for positioning: same genre family (action / fighting), same base algorithm as the proposal's acting rule (SW-UCB), arms = behaviours. The thesis's differentiators are finer-grained arms (individual attack archetypes at each decision point rather than whole controllers on a timer), an explicit latent-strategy model, and regime memory.
- Gray et al. is the methodological template for a short-horizon thesis: tune by large-scale simulation with a parametrised synthetic player first, use forced initial exploration, then run a small human study and expect weak statistical power.
- With reward = "attack hits", maximising reward maximises difficulty. Whether that is desirable (versus targeting a hit rate) is a design question outside the bandit literature reviewed here; none of the sources above addresses it.

### Gaps
- No paper was found that uses a multi-armed bandit for boss or enemy attack selection against a human in a 2D action game, nor any latent / HMM bandit in a game-AI venue. Absence in the searches run is not proof of absence; a targeted search of IEEE CoG / AIIDE / FDG proceedings and IEEE Transactions on Games is still needed.
- Bandit-based dynamic difficulty adjustment: the searches returned only non-bandit DDA work (imitation + reinforcement learning for fighting games, arXiv:2408.06818) and generic overviews; no verified bandit-DDA citation can be given.
- Sato et al.'s numerical results (win rates, window size, switching interval) and exact venue were not readable; Tavares et al.'s and Ontañón's details rest on search summaries.

---

## 6. How much can memory gain over relearning at 30-80 Bernoulli pulls with 4-8 arms?

### Takeaway
Theory says prior information of the right kind can remove almost all exploration cost (Shivaswamy & Joachims: a logarithmic amount of history turns logarithmic regret into constant regret; Hong et al.: regret scales with the number of latent states instead of the number of arms), but only if the stored information is still valid; if it may be biased and no bound on the bias is known, no algorithm can beat plain UCB (Cheung & Lyu). At T = 30-80 all published regret bounds are numerically vacuous, so the size of the gain has to be measured by simulation.

### Cited Findings
- Value of history, stationary case: "a logarithmic amount of historic data can reduce regret from logarithmic to constant" — [Shivaswamy & Joachims, AISTATS 2012](https://proceedings.mlr.press/v22/shivaswamy12.html).
- Value of a known latent structure: with per-state models known, regret ≤ 3|S| + 2σ sqrt(6|S| n log n), independent of the number of arms; the authors compare this with the Ω(sqrt(K n)) lower bound for K independent arms and note the gain when |S| is much smaller than K; with offline-model error ε the regret gains a term 2nε, i.e. linear in the horizon — [Latent Bandits Revisited (ar5iv)](https://ar5iv.labs.arxiv.org/html/2006.08714).
- Empirical gain at short horizon (≤ 500 rounds, 10 arms, 5 states): model-based mUCB/mTS beat UCB1/TS with good offline models; with poor offline models and in the worst 10% of runs, plain UCB1/TS beat non-robust mUCB/mTS; the robust mmTS was best — [Latent Bandits Revisited (ar5iv)](https://ar5iv.labs.arxiv.org/html/2006.08714). Non-stationary version: model-based methods beat change-detection baselines "especially at short horizons" — [Non-Stationary Latent Bandits (ar5iv)](https://ar5iv.labs.arxiv.org/html/2012.00386).
- When stored data may be wrong: W. C. Cheung, L. Lyu, "Online Bandits with (Biased) Offline Data: Adaptive Learning under Distribution Mismatch", arXiv:2405.02594 (earlier version accepted to ICML 2024 per the arXiv page): offline data from a possibly different distribution helps only if a non-trivial upper bound on the difference is known; without such a bound "no non-anticipatory policy can beat the classical UCB policy, even with offline data"; their MIN-UCB uses the offline data when it looks informative and ignores it otherwise — [arXiv](https://arxiv.org/abs/2405.02594).
- Recalling a recurring regime does not change the regret ORDER of change-detection bandits but improves empirical performance — [Re et al., ECML-PKDD 2021 (anthology record)](https://mlanthology.org/ecmlpkdd/2021/re2021ecmlpkdd-exploiting).
- Price of forgetting: with abrupt changes no policy achieves regret below order sqrt(T), versus log T in a stationary problem — [Garivier & Moulines (ar5iv)](https://ar5iv.labs.arxiv.org/html/0805.3415).
- Cold start across users: latent classes learned from earlier users speed up learning for a new user — [Zhou & Brunskill, IJCAI 2016 (arXiv)](https://arxiv.org/abs/1604.06743).
- Practice at 21 decisions: a forced exploration phase of 9 pulls (3 per arm for 3 arms) was chosen after simulation — [Gray et al. (ar5iv)](https://ar5iv.labs.arxiv.org/html/2102.05264).

### Inferences
- My calculation: Hong et al.'s known-model bound with |S| = 2, n = 60, σ = 0.5 (the largest possible standard deviation of a Bernoulli) gives 3·2 + 2·0.5·sqrt(6·2·60·ln 60) ≈ 6 + 54 = 60, i.e. the bound equals the horizon. The worst-case rate for learning K = 6 arms from scratch, sqrt(K n) = sqrt(360) ≈ 19 before constants, is likewise a large fraction of 60. Neither bound discriminates between algorithms at this scale; they justify the DIRECTION of the design (identify 1 of 2 states instead of learning 6 arms), not its magnitude.
- Back-of-envelope sample accounting (my reasoning): after a strategy switch, a memoryless learner needs a few pulls per arm to re-rank 4-8 arms, i.e. roughly 10-25 of the 30-80 decisions per switch; with two or three switches per fight, relearning can consume most of the fight. A learner with valid per-strategy memory only needs to decide WHICH of 2 known tables applies, a 1-bit question to which every pull of any arm contributes. This is the mechanism by which memory can matter much more at T = 60 than asymptotic rates suggest, and it is what the simulation should quantify (regret after each switch, with and without memory, as a function of how different the two strategies' hit-probability tables are).
- Cheung & Lyu's impossibility result is the formal justification for capping pseudo-observations: stored statistics from an earlier visit to "strategy A" are biased offline data if the player's strategy A has drifted; an uncapped injection can be worse than no memory, a cap bounds the damage at roughly the cap's worth of pulls. The cap is the proposal's (implicit) bias bound; the thesis should report sensitivity to it and include a "memory is wrong" stress test (returning strategy differs from the stored one).
- Cross-fight memory (several fights per player) is where the largest gains are theoretically available: it converts the problem from "learn per-state models online" (umTS, hard at 60 pulls) into "identify the state given offline models" (mTS, cost independent of K).

### Gaps
- No source gives a finite-sample, non-asymptotic quantification of the memory gain for Bernoulli bandits at T < 100; the minimax lower-bound constant for K-armed bandits in Lattimore & Szepesvári (chapter 15) could not be opened and is not quoted.
- No lower bound was found for recurring-regime (A→B→A) piecewise-stationary bandits that separates "with memory" from "without memory" algorithms.
- "Artificial Replay" (Banerjee et al., 2022) and the linear-bandit offline-data lower bounds (arXiv:2508.08420) surfaced in search only; not opened, not relied on: UNVERIFIED.

---

## 7. Recommended baseline set for the thesis

### Takeaway
Use a ladder of eight to nine baselines that isolates each ingredient of the proposal (forgetting, detection, latent-state inference, memory), bracketed by a stationary learner below and two oracles above; skip algorithms whose published tuning rules are infeasible at 30-80 pulls and say so explicitly.

### Cited Findings
- Stationary learners remained competitive or best at the shortest horizons tested in the change-detection literature (klUCB best on one T = 5000 problem) — [Besson et al. (ar5iv)](https://ar5iv.labs.arxiv.org/html/1902.01575).
- D-UCB and SW-UCB are the canonical passive baselines with tuning formulas — [Garivier & Moulines (ar5iv)](https://ar5iv.labs.arxiv.org/html/0805.3415); SW-TS and dTS are their Bayesian counterparts — [Trovò et al., JAIR](https://www.jair.org/index.php/jair/article/view/11407), [Raj & Kalyani, arXiv](https://arxiv.org/abs/1707.09727).
- GLR-klUCB needs only δ (and an exploration rate), no knowledge of the number or size of changes, whereas M-UCB and CUSUM-UCB are tuning-sensitive — [Besson et al. (ar5iv)](https://ar5iv.labs.arxiv.org/html/1902.01575).
- An oracle that restarts at the true change-points (Oracle-klUCB) is a standard reference in this literature — [Besson et al. (ar5iv)](https://ar5iv.labs.arxiv.org/html/1902.01575).
- Global-switching Bayesian change-point TS exists as a model-free alternative to an HMM — [Mellor & Shapiro, PMLR](https://proceedings.mlr.press/v31/mellor13a.html).
- mTS / umTS are the model-based latent-state algorithms — [Hong et al., arXiv:2012.00386](https://arxiv.org/abs/2012.00386).
- Exp3.S is routinely included as the adversarial reference and routinely loses on stochastic problems — [Liu et al. (ar5iv)](https://ar5iv.labs.arxiv.org/html/1711.03539).
- At short horizons, tuning by simulation and a forced exploration phase are established practice in game research — [Gray et al. (ar5iv)](https://ar5iv.labs.arxiv.org/html/2102.05264).

### Inferences
Recommended set (my recommendation, justified by the findings above):

| # | Baseline | What it isolates | Source | Notes for T = 30-80 |
|---|---|---|---|---|
| 0 | Uniform random; fixed scripted pattern | floor / current industry practice | - | sanity check |
| 1 | Stationary Thompson sampling (Beta(1,1)) and UCB1 or kl-UCB | value of any non-stationarity handling | standard | expected to be surprisingly strong |
| 2 | SW-UCB and D-UCB | passive forgetting (frequentist) | Garivier & Moulines 2011 | sweep τ ∈ {10, 15, 20, 30, 40}, γ ∈ {0.90, 0.95, 0.97}; report best and theory value |
| 3 | SW-TS and dTS | passive forgetting (Bayesian) | Trovò et al. 2020; Raj & Kalyani 2017 | usually better than UCB forms at small samples because the UCB bonus is loose |
| 4 | GLR-klUCB with global restart | active detection, no memory | Besson et al. 2022 | include to SHOW detection is too slow; add a hand-tuned M-UCB or CUSUM-UCB only if a second detector is wanted |
| 5 | Global change-point TS (Mellor & Shapiro) | Bayesian detection pooled across arms, no memory | Mellor & Shapiro 2013 | the fairest "no memory" competitor to the HMM |
| 6 | mTS with oracle per-strategy tables | upper bound for latent-state inference | Hong et al. 2020 | shows the best achievable with perfect memory |
| 7 | umTS-style HMM-TS (particle or soft-count), learning tables online | principled version of the proposal | Hong et al. 2020 | main scientific competitor to the proposal |
| 8 | Proposal: HMM + SW-UCB + capped pseudo-observations, plus ablations (no memory; no HMM; no cap; TS instead of SW-UCB) | each proposal ingredient | this thesis | ablations matter more than extra external baselines |
| 9 | Oracles: restart-at-true-change TS (no memory) and "knows current strategy" per-strategy TS (perfect memory) | separates detection loss from memory gain | Besson et al. 2022 for the first | the gap between the two oracles IS the value of memory |
| opt. | Exp3.S | adversarial reference | Auer et al. 2002 | one line; expected to be worst on stochastic synthetic players, relevant if humans counter-adapt |

- Not recommended as runnable baselines, with reason: Rexp3 (batch length formula degenerates at T ≤ 80); ADSWITCH (heavy, built for large T); SEEU / Regime Switching Bandits (needs long uniform exploration and spectral estimation); M-UCB / CUSUM-UCB with theoretical tuning (required per-arm window exceeds the fight, see section 2). They belong in the related-work text.
- Evaluation protocol suggested by the literature: dynamic regret against the per-step best arm; regret measured separately in the windows after each switch and specifically after a RETURN to an earlier strategy; synthetic players with controlled switch times and controlled distance between strategies' hit tables; hyperparameters tuned on one set of synthetic players and frozen; several thousand simulated fights per condition because variance at T = 60 is large; then a small human study.

### Gaps
- No published benchmark exists for this horizon; the ranking of these baselines at T = 30-80 is an open empirical question that the thesis itself will answer.

---

## 8. Which existing algorithm is closest to "HMM posterior over latent player strategy + per-strategy arm statistics"?

### Takeaway
Closest overall: Hong et al., "Non-Stationary Latent Bandits" (arXiv:2012.00386), specifically umTS (uncertainty-aware model-based Thompson sampling) — an HMM forward-filter posterior over a Markov latent state combined with per-state conjugate reward posteriors. Closest to the proposal's concrete mechanism of re-injecting stored statistics when a regime recurs: Re et al., "Exploiting History Data for Nonstationary Multi-Armed Bandit" (ECML-PKDD 2021). Same model with fully online learning but impractical at this horizon: Zhou et al., "Regime Switching Bandits" (NeurIPS 2021).

### Cited Findings
- Non-Stationary Latent Bandits: Markov-chain latent state, belief update P_{t+1}(s') ∝ Σ_s P_t(s) P(s'|s) P(R_t | A_t, s), per-state reward models with conjugate priors, Dirichlet prior on transitions, particle-filter implementation; reward models learned offline and fine-tuned online — [ar5iv](https://ar5iv.labs.arxiv.org/html/2012.00386).
- Regime Switching Bandits: identical generative model (common hidden Markov regime, Bernoulli rewards), nothing known in advance, spectral HMM estimation during uniform exploration, O(T^(2/3) sqrt(log T)) regret — [NeurIPS 2021](https://proceedings.neurips.cc/paper/2021/hash/240ac9371ec2671ae99847c3ae2e6384-Abstract.html), [ar5iv](https://ar5iv.labs.arxiv.org/html/2001.09390).
- Switching Latent Bandits: per-state reward models known, transition matrix learned — [mlanthology](https://mlanthology.org/tmlr/2024/russo2024tmlr-switching).
- Exploiting History Data: change-detection bandit + break-point prediction + recurring-concept reuse, regret order unchanged — [mlanthology](https://mlanthology.org/ecmlpkdd/2021/re2021ecmlpkdd-exploiting).
- Bandits with history: principled folding of pre-existing observations into UCB-type algorithms — [PMLR](https://proceedings.mlr.press/v22/shivaswamy12.html).
- Biased stored data needs a bias bound to be useful — [Cheung & Lyu, arXiv](https://arxiv.org/abs/2405.02594).

### Inferences
- Recommended framing sentence for the thesis: "Boss attack selection against a player with a hidden, switching, possibly recurring strategy is a non-stationary latent bandit (Hong et al., 2020), equivalently a regime-switching bandit (Zhou et al., 2021), with |S| = 2 latent states, K = 4-8 Bernoulli arms and an extremely short horizon; the proposed method is a lightweight, warm-started approximation of model-based posterior sampling in this model, using a sliding-window UCB actor and capped pseudo-observations to bound the effect of stale per-state statistics."
- Summary comparison (my synthesis of the cited findings):

| Aspect | Thesis proposal | NS Latent Bandits (umTS) | Regime Switching Bandits (SEEU) | Re et al. 2021 |
|---|---|---|---|---|
| Latent dynamics | 2-state HMM | Markov chain, any size | Markov chain, M ≤ number of arms | none (segments + recurrence test) |
| State inference | HMM forward filter | HMM forward filter / particles | belief under spectrally estimated HMM | change detector + break-point estimate |
| Per-state arm statistics | stored, re-injected, capped | conjugate posterior per state, prior from offline data | estimated mean matrix | stored data of past segments reused if concept recurs |
| Acting rule | SW-UCB | Thompson sampling | optimistic POMDP planning | underlying CD-bandit (UCB-type) |
| Learned offline | nothing (or earlier fights) | reward models + transitions (priors) | nothing | nothing |
| Guarantee | none | Bayes regret O(n^(2/3) sqrt(abs(S) L log n)) + model-error terms | O(T^(2/3) sqrt(log T)) | same order as base algorithm |
| Tested horizons | 30-80 (planned) | 2000 | long (log-log slope plots) | not read |

- Honest novelty statement: the formulation and each ingredient exist separately; the combination, the extreme short-horizon regime and the game-boss application are, as far as the searches in these notes show, not published. The thesis should claim an application-driven, simulation-validated design and an empirical study of memory value at tens of pulls, not a new bandit problem.

### Gaps
- A systematic forward-citation search of Hong et al. (2020) and Zhou et al. (2021) (e.g. via Semantic Scholar; DBLP was blocked by bot protection during this session) was not completed; later work that already combines HMM filtering with windowed UCB and regime memory may exist and should be checked before the novelty claim is finalised.
- Full texts of Re et al. (2021) and Russo et al. (2024) should be read to confirm the table rows above, which are based on abstracts / search summaries.
