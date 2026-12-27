using System.Collections.Generic;
using System.Linq;

static class ModuleOrder
{
    // Focus and timer share one countdown. Clock and gaming are global.
    internal static List<int> Normalize(List<int> saved,bool audio=false,bool extras=false)
    {
        int[] first=audio?new[]{1,2,0}:new[]{0,1,2};
        int[] last=extras?new[]{7,11,3,4,5,9}:new[]{3,4,5,7,11,9};
        var defaults=first.Concat(last).ToList();
        return (saved??new()).Where(defaults.Contains).Concat(defaults).Distinct().ToList();
    }
    internal static List<int> Insert(List<int> order,int from,int target,bool after)
    {
        var next=new List<int>(order);
        if(from==target||!next.Contains(target)||!next.Remove(from))return next;
        next.Insert(next.IndexOf(target)+(after?1:0),from);
        return next;
    }
}
