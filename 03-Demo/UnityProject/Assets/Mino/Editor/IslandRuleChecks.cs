using System;
using MinoIsland;
#if UNITY_EDITOR
using UnityEditor;
#endif

public static class IslandRuleChecks
{
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("Mino Island kural testi başarısız.");
    }

#if UNITY_EDITOR
    [MenuItem("Mino Island/Kuralları test et")]
#endif
    public static void RunAll()
    {
        int paths = 0;
        for (int a = 0; a < 4; a++)
        for (int b = 0; b < 4; b++)
        for (int c = 0; c < 4; c++)
        for (int d = 0; d < 4; d++)
        {
            if (a == b || a == c || a == d || b == c || b == d || c == d) continue;
            for (int order = 0; order < 2; order++)
            for (int roof = 0; roof < 2; roof++)
            for (int site = 0; site < 3; site++)
            {
                var s = new IslandState();
                Check(s.Valid() && !s.Merge(a,a) && !s.Merge(-1,b) && !s.Rescue() && !s.BeginBridge());
                Check(s.Merge(a,b) && s.Valid() && !s.Merge(b,c) && !s.Merge(a,c) && !s.SetRoof(roof));
                Check(s.Merge(c,d) && s.Valid() && (order == 0 ? s.Merge(b,d) : s.Merge(d,b)));
                Check(s.Valid() && s.step == Step.Launch && s.RaftIndex == (order == 0 ? d : b));
                Check(s.Rescue() && s.Valid() && !s.Rescue() && !s.SetRoof(2) && !s.PlaceHome(site));
                Check(s.SetRoof(roof) && s.Valid() && !s.PlaceHome(3) && s.PlaceHome(site));
                Check(s.Valid() && s.Stamps == 1 && !s.PlaceHome(site) && !s.FetchBranch());
                Check(s.BeginBridge() && s.Valid() && !s.FinishBridge() && s.FetchBranch() && s.Valid());
                Check(s.FinishBridge() && s.Valid() && !s.FinishBridge() && s.Stamps == 2);
                Check(s.SetRoof(1-roof) && s.Valid() && s.site == site && s.Stamps == 2);
                paths++;
            }
        }
        Check(paths == 288);
        Check(!new IslandState { version=7 }.Valid() && !new IslandState { pieces=null }.Valid());
        Check(!new IslandState { pieces=new[]{0,0,-1,1}, step=Step.Garden }.Valid());
#if UNITY_EDITOR
        UnityEngine.Debug.Log("Mino Island — 288 oyun akışı ve bozuk kayıt kontrolleri başarılı.");
#else
        Console.WriteLine("Mino Island — 288 oyun akışı ve bozuk kayıt kontrolleri başarılı.");
#endif
    }
}
