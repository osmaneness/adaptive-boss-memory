using System;
using System.Collections.Generic;
using System.Linq;

namespace ThesisBoss
{
    public enum PlayerMacro { Approach, Retreat, Melee, Projectile, DodgeRight, DodgeLeft, DodgeOther }
    [Serializable] public sealed class SequenceCell
    {
        public string context;
        public double[] counts=new double[7];
        public int seen;
        public long touched;
    }
    [Serializable] public sealed class SequenceMemory
    {
        public int version=1, fights;
        public SequenceCell[] cells=new SequenceCell[0];
        public bool Valid
        {
            get
            {
                if(version!=1 || fights<0 || cells==null || cells.Length>192)return false;
                var keys=new HashSet<string>();
                foreach(var c in cells)
                {
                    if(c==null || c.context==null || c.counts==null || c.counts.Length!=7 || c.seen<0 || !keys.Add(c.context))return false;
                    var tokens=c.context.Split('.');if(tokens.Length<1 || tokens.Length>3)return false;
                    foreach(string t in tokens){int n;if(!int.TryParse(t,out n) || n<0 || n>6 || t!=n.ToString())return false;}
                    foreach(double n in c.counts)if(double.IsNaN(n)||double.IsInfinity(n)||n<0||n>1000)return false;
                }
                return true;
            }
        }
    }
    public struct SequenceForecast
    {
        public bool ready;
        public PlayerMacro next;
        public string context;
        public double confidence,lastTime;
        public int support,lastIndex;
    }
    public static class SequenceCombatRules
    {
        public static int MapAttack(SequenceForecast forecast,bool enabled,bool[] allowed,int original)
        {
            if(!enabled || !forecast.ready)return original;
            int proposed=forecast.next==PlayerMacro.DodgeRight?0:forecast.next==PlayerMacro.DodgeLeft?1:-1;
            return proposed>=0 && allowed[proposed]?proposed:original;
        }
    }
    // Online variable-order (1..3) event model. Only observed public events enter Observe.
    public sealed class SequenceLearner
    {
        public const double Forget=.88, Prior=.25, Threshold=.72, Horizon=2.5;
        public const int MinimumExamples=6, Capacity=192;
        readonly Dictionary<string,SequenceCell> cells=new Dictionary<string,SequenceCell>();
        readonly List<PlayerMacro> history=new List<PlayerMacro>();
        readonly int order, archivedFights;
        double lastTime=-1;
        SequenceMemory committed;
        public int Observations {get;private set;}
        public int Predictions {get;private set;}
        public int Correct {get;private set;}
        public int ContextCount=>cells.Count;
        public int RecalledFights=>archivedFights;
        public string History=>string.Join(".",history.Select(e=>((int)e).ToString()));
        public SequenceLearner(SequenceMemory memory=null,int maximumOrder=3)
        {
            if(maximumOrder<1 || maximumOrder>3)throw new ArgumentOutOfRangeException(nameof(maximumOrder));
            order=maximumOrder;
            if(memory==null || !memory.Valid)memory=new SequenceMemory();
            archivedFights=memory.fights;
            foreach(var c in memory.cells)
            {
                if(c.context.Split('.').Length>order)continue;
                double total=c.counts.Sum(),weight=Math.Min(2,total);
                var copy=new SequenceCell {context=c.context,seen=Math.Min(2,c.seen),touched=0};
                for(int k=0;k<7;k++)copy.counts[k]=total>0?c.counts[k]*weight/total:0;
                cells.Add(copy.context,copy);
            }
        }
        static void TimeCheck(double now)
        {if(double.IsNaN(now)||double.IsInfinity(now)||now<0)throw new ArgumentException("Invalid macro timestamp");}
        string Key(int length)=>string.Join(".",history.Skip(history.Count-length).Select(e=>((int)e).ToString()));
        public SequenceForecast Predict(double now)
        {
            TimeCheck(now);
            var empty=new SequenceForecast {lastTime=lastTime,lastIndex=Observations,context=History};
            if(lastTime<0 || now<lastTime || now-lastTime>Horizon)return empty;
            for(int length=Math.Min(order,history.Count);length>=1;length--)
            {
                SequenceCell cell;string key=Key(length);
                if(!cells.TryGetValue(key,out cell) || cell.seen<MinimumExamples)continue;
                double total=cell.counts.Sum();if(total<4)continue;
                int best=0;for(int k=1;k<7;k++)if(cell.counts[k]>cell.counts[best])best=k;
                double p=(cell.counts[best]+Prior)/(total+7*Prior);
                if(p>=Threshold)return new SequenceForecast {ready=true,next=(PlayerMacro)best,context=key,confidence=p,support=cell.seen,lastTime=lastTime,lastIndex=Observations};
            }
            return empty;
        }
        public SequenceForecast Observe(PlayerMacro macro,double now)
        {
            TimeCheck(now);
            if((int)macro<0 || (int)macro>6 || now<lastTime)throw new ArgumentException("Invalid/unsorted observed event");
            if(lastTime>=0 && now-lastTime>Horizon)history.Clear();
            var before=Predict(now);
            if(before.ready){Predictions++;if(before.next==macro)Correct++;}
            for(int length=1;length<=Math.Min(order,history.Count);length++)
            {
                string key=Key(length);SequenceCell cell;
                if(!cells.TryGetValue(key,out cell))
                {
                    if(cells.Count>=Capacity)
                    {string oldest=cells.Values.OrderBy(c=>c.touched).ThenBy(c=>c.context,StringComparer.Ordinal).First().context;cells.Remove(oldest);}
                    cell=new SequenceCell {context=key};cells.Add(key,cell);
                }
                for(int k=0;k<7;k++)cell.counts[k]*=Forget;
                cell.counts[(int)macro]++;cell.seen++;cell.touched=Observations+1;
            }
            history.Add(macro);if(history.Count>order)history.RemoveAt(0);
            lastTime=now;Observations++;return before;
        }
        public SequenceMemory Commit()
        {
            if(committed!=null)return committed;
            committed=new SequenceMemory {fights=archivedFights+1,cells=cells.Values.OrderBy(c=>c.context,StringComparer.Ordinal).Select(c=>new SequenceCell {context=c.context,counts=(double[])c.counts.Clone(),seen=c.seen,touched=c.touched}).ToArray()};
            return committed;
        }
    }
}
