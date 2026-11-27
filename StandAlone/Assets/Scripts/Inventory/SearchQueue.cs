using System.Collections.Generic;
using System.Linq;

namespace Nightfall
{
    public sealed class SearchQueue
    {
        readonly List<GridItem> pending;
        int index;
        public float Elapsed {get;private set;}
        public bool Complete=>index>=pending.Count;
        public int Found=>index;
        public int Total=>pending.Count;
        public float RemainingSeconds=>Complete?0:QualityInfo.Seconds(pending[index].Data.Quality)-Elapsed;
        public float Progress=>Complete?1:Elapsed/QualityInfo.Seconds(pending[index].Data.Quality);
        public SearchQueue(IEnumerable<GridItem> items){pending=items.Where(i=>!i.Revealed).ToList();}
        public bool Tick(float seconds)
        {
            if(seconds<=0 || float.IsNaN(seconds) || float.IsInfinity(seconds))return false;
            bool changed=false;
            while(!Complete && seconds>0)
            {
                float remaining=QualityInfo.Seconds(pending[index].Data.Quality)-Elapsed;
                if(seconds<remaining){Elapsed+=seconds;break;}
                seconds-=remaining;pending[index].Revealed=true;index++;Elapsed=0;changed=true;
            }
            return changed;
        }
    }
}
