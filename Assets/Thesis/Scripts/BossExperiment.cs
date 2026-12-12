using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace ThesisBoss
{
    [Serializable] public class ExperimentConfig
    {
        public string protocol = "development-diversity-v2";
        public string[] families = { "Reference", "FastConsistent", "SlowNoisy", "AttackAware" };
        public string[] schedules = { "Stationary", "AbruptReturn", "GradualSwitch" };
        public PlayerPolicySpec[] playerPolicies;
        public HmmParameters hmm;
        public int[] seeds = { 101, 102, 103 };
        public int[] windows = { 5, 10, 15 };
        public int decisionsPerFight = 48;
        public int earlyDecisions = 12;
        public float dt = 1f / 60;
        public string[] scenarios = { "ABA", "ABC" };
        // Defaults keep earlier protocols unchanged; B4/B5 are opt-in.
        public string[] modes = { "B0_Rules", "B1_SWUCB", "B2_HMM", "B3_HMM_Memory" };
        public int estimatorWindow = 8;
        public float estimatorThreshold = .8f; // B4 only
        public BossMode[] Modes => (modes==null || modes.Length==0 ? new[]{"B0_Rules","B1_SWUCB","B2_HMM","B3_HMM_Memory"} : modes)
            .Select(m=>(BossMode)Enum.Parse(typeof(BossMode),m)).ToArray();
        public string trainingStatus = "Hand-set HMM pilot; no fitted model; development data only";
        public string termination = "Fixed decision budget; health termination and player attacks disabled for controlled boss reward evaluation";
        public string randomization = "Counter-keyed seed/fight/decision/channel; matched exogenous draws across methods";
        public string unknownProtection = "Confidence/directional evidence only; no calibrated unknown-strategy likelihood detector";
        public string runtime, createdUtc, sourceSha256;
        public float telegraph = BossCombatRules.Telegraph, outcome = BossCombatRules.Outcome,
            recovery = BossCombatRules.Recovery, attackCooldown = BossCombatRules.AttackCooldown;
    }

    public sealed class DecisionRecord
    {
        public int seed, window, fight, decision, action, direction, hits, knownTruth, predictedProfile;
        public string scenario, family, schedule;
        public string TruthKind => knownTruth==-1?"unseen":knownTruth==-2?"mixed":"known";
        public float responseLatency;
        public double mixture, rightPreference;
        public Vector2 plannedDodge;
        public BossMode mode;
        public float selectedAt, resolvedAt, completedAt, dodgeStarted = -1, dodgeCompleted = -1;
        public float selectionMs, memoryWeight, distance;
        public string observationPolicy="impact-v1";
        public float observationTime=-1;
        public int impactDirection;
        public double priorRight, posteriorRight;
        public Vector2 selectedPosition, resolvedPosition;
        public bool allowed, hit, completedObservation;
        public string StableKey => string.Join("|", family,schedule,seed,window,scenario,mode,fight,decision,action,direction,hit,F(priorRight),F(posteriorRight),F(selectedAt),F(resolvedAt),F(resolvedPosition.x),F(resolvedPosition.y),knownTruth,F(mixture));
        internal static string F(double value) => value.ToString("0.000000",CultureInfo.InvariantCulture);
        public string Csv() => string.Join(",", seed,window,scenario,mode,fight,decision,action,allowed?1:0,
            F(selectedAt),F(resolvedAt),F(completedAt),F(dodgeStarted),F(dodgeCompleted),direction,hit?1:0,
            F(priorRight),F(posteriorRight),knownTruth<0?"":knownTruth.ToString(),predictedProfile,
            F(memoryWeight),F(selectionMs),F(distance),F(selectedPosition.x),F(selectedPosition.y),F(resolvedPosition.x),F(resolvedPosition.y),family,schedule,TruthKind,F(responseLatency),F(plannedDodge.x),F(plannedDodge.y),F(mixture),F(rightPreference),observationPolicy,F(observationTime),impactDirection);
        public const string Header = "seed,window,scenario,mode,fight,decision,action,allowed,select_time,resolve_time,complete_time,dodge_start,dodge_complete,observed_direction,hit,prior_right,posterior_right,known_truth,predicted_profile,memory_weight,selection_ms,distance,select_x,select_y,resolve_x,resolve_y,family,schedule,truth_kind,response_latency,planned_dodge_x,planned_dodge_y,mixture,right_preference,observation_policy,observation_time,impact_direction";
    }

    public sealed class FightRecord
    {
        public int seed, window, fight, decisions, hits, earlyHits, earlyCount, recalls, wrongRecalls, knownCount, correct;
        public string scenario, family, schedule;
        public int mixedRecalls;
        public BossMode mode;
        public double brier, logLoss, duration;
        public double EarlyRate => (double)earlyHits / earlyCount;
        public string Csv() => string.Join(",",seed,window,scenario,mode,fight,decisions,hits,earlyHits,earlyCount,recalls,wrongRecalls,
            knownCount,knownCount>0?DecisionRecord.F((double)correct/knownCount):"",knownCount>0?DecisionRecord.F(brier/knownCount):"",knownCount>0?DecisionRecord.F(logLoss/knownCount):"",DecisionRecord.F(duration),family,schedule,mixedRecalls);
        public const string Header = "seed,window,scenario,mode,fight,decisions,hits,early_hits,early_count,recalls,wrong_recalls,known_count,posterior_accuracy,brier_sum_over_classes,log_loss,fight_seconds,family,schedule,mixed_recalls";
    }

    public static class BossExperiment
    {
        public sealed class Progress { public int completed, total; public string label, directory; }
        // Explicit channels prevent action-dependent RNG consumption from shifting paired noise.
        public static double Noise(int seed,int fight,int decision,int channel)
        {
            unchecked
            {
                uint x=(uint)seed * 0x9e3779b9u ^ (uint)(fight+1)*0x85ebca6bu ^ (uint)(decision+1)*0xc2b2ae35u ^ (uint)(channel+1)*0x27d4eb2fu;
                x^=x>>16; x*=0x7feb352du; x^=x>>15; x*=0x846ca68bu; x^=x>>16;
                return (x+.5)/4294967296.0;
            }
        }

        public static List<DecisionRecord> Sequence(ExperimentConfig config,int seed,int window,string scenario,BossMode mode,string family="Reference",string schedule="Stationary",Func<int,int,int> sharedCue=null)
        {
            if(float.IsNaN(config.dt) || config.dt<=0 || config.dt>.05f || window<1 || config.decisionsPerFight<1 || config.earlyDecisions<1 || config.earlyDecisions>config.decisionsPerFight)
                throw new ArgumentException("Invalid experiment step or decision budget");
            if(scenario!="ABA" && scenario!="ABC" && scenario!="ABD") throw new ArgumentException("Unknown scenario");
            var memory=new ProfileMemory(); // Private per player/condition/seed; no filesystem memory is read.
            var records=new List<DecisionRecord>();
            for(int fight=0;fight<3;fight++)
            {
                // Round the serialized float so .8f is exactly .8 (Laplace confidences such as 12/15 land on the boundary).
                var brain=new BossLearning(mode,memory,window,config.hmm,config.estimatorWindow,Math.Round((double)config.estimatorThreshold,4));
                var ready=new float[5]; float now=0;
                Vector2 position=new Vector2(0,-2.5f);
                int baseTruth=fight==1 ? 1 : fight==2 && scenario=="ABC" ? -1 : fight==2 && scenario=="ABD" ? -3 : 0;
                // A: right-biased (.80/.13/.07); B: left-biased; C: 80% vertical.
                // These policies are not sampled from the HMM's .75/.10/.15 emission matrix.
                now=1.5f;
                for(int decision=0;decision<config.decisionsPerFight;decision++)
                {
                    float distance=Vector2.Distance(position,BossCombatRules.BossPosition);
                    var allowed=BossCombatRules.Allowed(now,ready,distance);
                    if(mode==BossMode.B5_Oracle_Memory)
                        brain.SetOracleTruth(SimulatedPlayerPolicy.Truth(schedule,baseTruth,decision,config.decisionsPerFight));
                    var timer=System.Diagnostics.Stopwatch.StartNew();
                    int action=brain.Select(allowed,distance); timer.Stop();
                    if(action<0) throw new InvalidOperationException("No legal attack at a scheduled decision");
                    var row=new DecisionRecord { seed=seed,window=window,scenario=scenario,mode=mode,fight=fight+1,decision=decision+1,
                        action=action,allowed=allowed[action],selectedAt=now,selectionMs=(float)timer.Elapsed.TotalMilliseconds,
                        memoryWeight=brain.LastMemoryWeight,priorRight=brain.Filter.Right,distance=distance,selectedPosition=position,family=family,schedule=schedule,
                        observationPolicy=config.hmm==null?"impact-v1":config.hmm.ObservationPolicy };
                    var attack=BossCombatRules.Lock(action,BossCombatRules.BossPosition,position);
                    var response=SimulatedPlayerPolicy.Respond(family,schedule,baseTruth,seed,fight,decision,config.decisionsPerFight,action);
                    Vector2 dodge=response.dodge; float latency=response.latency;
                    row.knownTruth=response.truth; row.mixture=response.mixture; row.rightPreference=response.rightPreference;
                    row.responseLatency=latency; row.plannedDodge=dodge;
                    float impact=now+BossCombatRules.Telegraph;
                    float close=impact+BossCombatRules.Outcome;
                    float next=close+BossCombatRules.Recovery;
                    Vector2 anchor=new Vector2((float)(Noise(seed,fight,decision,3)*2-1)*1.1f,
                        -1.4f-(float)Noise(seed,fight,decision,4)*1.3f);
                    bool started=false,finished=false,resolved=false;
                    float dodgeEnd=-1;
                    Vector2 dodgeOrigin=position;
                    // Fixed-step movement is continuous across decisions and uses the arena's collision rules.
                    while(now < next-.00001f)
                    {
                        float step=Mathf.Min(config.dt,next-now);
                        if(!started && dodge.sqrMagnitude>0 && now>=row.selectedAt+latency-.00001f)
                        { started=true; row.dodgeStarted=now; dodgeOrigin=position; dodgeEnd=now+BossCombatRules.DodgeDuration; }
                        if(started && !finished && now>=dodgeEnd-.00001f)
                        {
                            finished=true; row.dodgeCompleted=now;
                            // Late completions are used only if they are already visible by outcome close.
                            if(!resolved || row.observationPolicy=="outcome-close-v1" && BossCombatRules.AcceptCompletedDodge(row.observationPolicy,row.dodgeStarted,now,row.resolvedAt,close))
                            { row.direction=BossCombatRules.CompletedDirection(dodgeOrigin,position); row.completedObservation=true; row.observationTime=now; }
                        }
                        if(!resolved && now>=impact-.00001f)
                        {
                            resolved=true; row.resolvedAt=now; row.resolvedPosition=position;
                            row.impactDirection=row.direction;
                            row.hit=BossCombatRules.Overlaps(attack,position) && !(started && now<dodgeEnd);
                            close=now+BossCombatRules.Outcome; next=close+BossCombatRules.Recovery;
                        }
                        Vector2 velocity=started && now<dodgeEnd ? dodge*BossCombatRules.DodgeSpeed :
                            resolved ? Vector2.ClampMagnitude((anchor-position)/step,BossCombatRules.WalkSpeed) : Vector2.zero;
                        position=BossCombatRules.Move(position,velocity,step,BossCombatRules.BossPosition);
                        now+=step;
                    }
                    row.completedAt=close;
                    // Update once per completed attack, after all reward and response data were collected.
                    brain.Complete(action,row.hit,row.direction);
                    if(sharedCue!=null) brain.ObserveShared(sharedCue(fight,decision)); // after decision i, before i+1
                    row.posteriorRight=brain.Filter.Right; row.predictedProfile=brain.Filter.Profile;
                    row.hits=row.hit?1:0; records.Add(row);
                    ready[action]=close+BossCombatRules.AttackCooldown;
                }
                brain.Commit();
            }
            return records;
        }

        public static List<FightRecord> Summarize(List<DecisionRecord> records,int early)
        {
            return records.GroupBy(r=>r.fight).Select(group=>
            {
                var first=group.First(); var known=group.Where(r=>r.knownTruth>=0).ToArray();
                return new FightRecord { seed=first.seed,window=first.window,scenario=first.scenario,mode=first.mode,fight=first.fight,family=first.family,schedule=first.schedule,
                    decisions=group.Count(),hits=group.Sum(r=>r.hits),earlyHits=group.Where(r=>r.decision<=early).Sum(r=>r.hits),earlyCount=Math.Min(early,group.Count()),
                    recalls=group.Count(r=>r.memoryWeight>0),wrongRecalls=group.Count(r=>r.memoryWeight>0 && (r.knownTruth==-1 || r.knownTruth>=0 && (r.priorRight>=.5?0:1)!=r.knownTruth)),
                    mixedRecalls=group.Count(r=>r.memoryWeight>0 && r.knownTruth==-2),
                    knownCount=known.Length,correct=known.Count(r=>r.predictedProfile==r.knownTruth),
                    brier=known.Sum(r=>2*Math.Pow(r.posteriorRight-(r.knownTruth==0?1:0),2)),
                    logLoss=known.Sum(r=>-Math.Log(Math.Max(1e-12,r.knownTruth==0?r.posteriorRight:1-r.posteriorRight))),
                    duration=group.Last().completedAt };
            }).ToList();
        }

        public static string NewOutputDirectory() => Path.GetFullPath(Path.Combine(Application.dataPath,"..","Experiments","Development",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,6)));

        public static string SourceHash()
        {
            using(var hash=SHA256.Create())
            {
                string folder=Path.Combine(Application.dataPath,"Thesis","Scripts");
                string content=string.Join("\n",Directory.GetFiles(folder,"*.cs").OrderBy(p=>p,StringComparer.Ordinal).Select(p=>Path.GetFileName(p)+"\n"+File.ReadAllText(p)));
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(content))).Replace("-","").ToLowerInvariant();
            }
        }
        public static IEnumerable<Progress> Run(ExperimentConfig config,string output)
        {
            if(string.IsNullOrEmpty(config.protocol)) throw new ArgumentException("Protocol identifier required");
            if(config.families==null || config.schedules==null || config.families.Length==0 || config.schedules.Length==0 || config.seeds.Length<2 || config.windows.Length==0) throw new ArgumentException("Empty experiment factor or too few seeds");
            if(config.seeds.Distinct().Count()!=config.seeds.Length || config.windows.Distinct().Count()!=config.windows.Length || config.families.Distinct().Count()!=config.families.Length || config.schedules.Distinct().Count()!=config.schedules.Length || config.scenarios.Distinct().Count()!=config.scenarios.Length) throw new ArgumentException("Duplicate experiment factor");
            config.playerPolicies=config.families.Select(SimulatedPlayerPolicy.Describe).ToArray();
            Directory.CreateDirectory(output);
            config.runtime=Application.unityVersion; config.createdUtc=DateTime.UtcNow.ToString("O"); config.sourceSha256=SourceHash();
            File.WriteAllText(Path.Combine(output,"protocol.json"),JsonUtility.ToJson(config,true));
            File.WriteAllText(Path.Combine(output,"INCOMPLETE.txt"),"Batch running; do not use partial files as completed results.");
            var modes=config.Modes;
            if(modes.Distinct().Count()!=modes.Length || !modes.Contains(BossMode.B2_HMM) || !modes.Contains(BossMode.B3_HMM_Memory))
                throw new ArgumentException("Modes must be distinct and include B2 and B3 for the paired report");
            int count=0,total=config.seeds.Length*config.windows.Length*config.scenarios.Length*config.families.Length*config.schedules.Length*modes.Length;
            var fights=new List<FightRecord>(); var times=new List<float>();
            int violations=0;
            using(var decisions=new StreamWriter(Path.Combine(output,"decisions.csv")))
            using(var summary=new StreamWriter(Path.Combine(output,"fights.csv")))
            using(var events=new StreamWriter(Path.Combine(output,"adaptation_events.csv")))
            {
                decisions.WriteLine(DecisionRecord.Header); summary.WriteLine(FightRecord.Header);
                events.WriteLine(DiversityReport.EventHeader);
                foreach(string family in config.families) foreach(string schedule in config.schedules) foreach(int window in config.windows) foreach(string scenario in config.scenarios) foreach(int seed in config.seeds) foreach(BossMode mode in modes)
                {
                    var rows=Sequence(config,seed,window,scenario,mode,family,schedule);
                    DiversityReport.WriteEvents(rows,events);
                    foreach(var fightRows in rows.GroupBy(r=>r.fight))
                    {
                        var lastUse=Enumerable.Repeat(-100f,5).ToArray(); float lastComplete=-100;
                        double previousPosterior=config.hmm==null?.5:config.hmm.initial[0];
                        foreach(var row in fightRows)
                        {
                            if(row.selectedAt+.001f<lastUse[row.action]+BossCombatRules.AttackCooldown ||
                                row.selectedAt+.001f<lastComplete+BossCombatRules.Recovery ||
                                row.memoryWeight>3.001f || row.fight==1 && row.memoryWeight>0 ||
                                // The oracle's label may change between decisions by design; inferred estimators must not.
                                row.mode!=BossMode.B5_Oracle_Memory && Math.Abs(row.priorRight-previousPosterior)>1e-10) violations++;
                            lastUse[row.action]=row.completedAt; lastComplete=row.completedAt;
                            previousPosterior=row.posteriorRight;
                        }
                    }
                    foreach(var row in rows)
                    {
                        decisions.WriteLine(row.Csv()); times.Add(row.selectionMs);
                        if(!row.allowed || row.resolvedAt-row.selectedAt+1e-4 < BossCombatRules.Telegraph ||
                            row.completedAt+1e-4 < row.resolvedAt || row.direction!=0 && !BossCombatRules.AcceptCompletedDodge(row.observationPolicy,row.dodgeStarted,row.dodgeCompleted,row.resolvedAt,row.completedAt) || row.observationTime>row.completedAt+1e-4) violations++;
                    }
                    var stats=Summarize(rows,config.earlyDecisions); fights.AddRange(stats);
                    foreach(var fight in stats) summary.WriteLine(fight.Csv());
                    decisions.Flush(); summary.Flush(); events.Flush();
                    yield return new Progress {completed=++count,total=total,label=family+" / "+schedule+" / "+scenario+" / "+mode+" / seed "+seed+" / w "+window,directory=output};
                }
            }
            WriteReport(config,output,fights,times,violations);
            File.Delete(Path.Combine(output,"INCOMPLETE.txt"));
            File.WriteAllText(Path.Combine(output,"COMPLETE.txt"),"Development pilot completed. Independent unit: seed sequence, not individual attacks.\nSource SHA256: "+config.sourceSha256);
        }

        static void WriteReport(ExperimentConfig config,string output,List<FightRecord> fights,List<float> times,int violations)
        {
            DiversityReport.Write(config,output,fights,times,violations);
        }
    }
}
