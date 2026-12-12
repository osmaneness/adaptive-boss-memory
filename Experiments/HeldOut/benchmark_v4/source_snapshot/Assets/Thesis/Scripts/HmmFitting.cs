using System;
using System.Collections.Generic;
using System.Linq;

namespace ThesisBoss
{
    [Serializable] public class HmmFitEvidence
    {
        public string method="Supervised counts on known simulation labels with Dirichlet alpha=1; not Baum-Welch";
        public double alpha=1;
        public string initialPolicy="Fixed uniform prior, not estimated from unbalanced fight starts";
        public int included,excluded;
        public double[] transitionCounts=new double[4],emissionCounts=new double[6];
    }
    public static class HmmFitting
    {
        public static HmmParameters Fit(IEnumerable<List<DecisionRecord>> sequences,out HmmFitEvidence evidence)
        {
            evidence=new HmmFitEvidence();
            foreach(var sequence in sequences)
            {
                foreach(var fight in sequence.GroupBy(r=>r.fight))
                {
                    DecisionRecord previous=null;
                    foreach(var row in fight.OrderBy(r=>r.decision))
                    {
                        if(row.knownTruth<0) { evidence.excluded++; previous=null; continue; }
                        if(row.knownTruth>1) throw new ArgumentException("Unknown state label");
                        int observation=row.direction>0?0:row.direction<0?1:2;
                        evidence.emissionCounts[row.knownTruth*3+observation]++; evidence.included++;
                        if(previous!=null && previous.decision+1==row.decision)
                            evidence.transitionCounts[previous.knownTruth*2+row.knownTruth]++;
                        previous=row;
                    }
                }
            }
            if(evidence.emissionCounts.Take(3).Sum()==0 || evidence.emissionCounts.Skip(3).Sum()==0)
                throw new ArgumentException("Training must contain both known states");
            var model=new HmmParameters {id="supervised-counts-candidate"};
            model.transition=Normalize(evidence.transitionCounts,2,2,evidence.alpha);
            model.emission=Normalize(evidence.emissionCounts,2,3,evidence.alpha);
            model.initial=new[]{.5,.5}; model.Validate(); return model;
        }
        static double[] Normalize(double[] counts,int rows,int columns,double alpha)
        {
            var result=new double[counts.Length];
            for(int r=0;r<rows;r++)
            {
                double total=0; for(int c=0;c<columns;c++) total+=counts[r*columns+c]+alpha;
                for(int c=0;c<columns;c++) result[r*columns+c]=(counts[r*columns+c]+alpha)/total;
            }
            return result;
        }
    }
}
