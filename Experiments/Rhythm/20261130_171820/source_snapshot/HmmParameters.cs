using System;

namespace ThesisBoss
{
    [Serializable]
    public sealed class HmmParameters
    {
        public string id = "hand-set-pilot-v1";
        // Row-major: states right/left; observation columns right/left/neutral.
        public double[] transition = { .94, .06, .06, .94 };
        public double[] emission = { .75, .10, .15, .10, .75, .15 };
        public double[] initial = { .5, .5 };
        // Optional five attack-specific 2x3 emission matrices. Only the already chosen attack is context.
        public double[] actionEmission;
        public bool HasActionEmission => actionEmission!=null && actionEmission.Length>0;
        public string observationPolicy = "impact-v1";
        public string ObservationPolicy => string.IsNullOrEmpty(observationPolicy)?"impact-v1":observationPolicy;

        public HmmParameters Copy()
        {
            Validate();
            return new HmmParameters { id=id, transition=(double[])transition.Clone(),
                emission=(double[])emission.Clone(), initial=(double[])initial.Clone(),
                actionEmission=HasActionEmission?(double[])actionEmission.Clone():null,observationPolicy=ObservationPolicy };
        }
        public void Validate()
        {
            ValidateRows(transition,2,2); ValidateRows(emission,2,3); ValidateRows(initial,1,2);
            if(HasActionEmission) ValidateRows(actionEmission,10,3);
            if(ObservationPolicy!="impact-v1" && ObservationPolicy!="outcome-close-v1") throw new ArgumentException("Unknown observation policy");
        }
        static void ValidateRows(double[] values,int rows,int columns)
        {
            if(values==null || values.Length!=rows*columns) throw new ArgumentException("Invalid HMM matrix dimensions");
            for(int row=0;row<rows;row++)
            {
                double sum=0;
                for(int col=0;col<columns;col++)
                {
                    double p=values[row*columns+col];
                    if(double.IsNaN(p) || double.IsInfinity(p) || p<=0 || p>=1)
                        throw new ArgumentException("HMM probabilities must be finite and strictly inside (0,1)");
                    sum+=p;
                }
                if(Math.Abs(sum-1)>1e-9) throw new ArgumentException("HMM row does not sum to one");
            }
        }
    }
}
