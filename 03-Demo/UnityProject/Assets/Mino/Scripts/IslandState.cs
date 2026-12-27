using System;

namespace MinoIsland
{
    public enum Step { Merge, Launch, Roof, Site, Home, Fetch, Repair, Garden }

    /// <summary>One valid snapshot per completed gesture. No dependency on a scene, framerate or network.</summary>
    [Serializable]
    public sealed class IslandState
    {
        public const int Empty = -1, Branch = 0, Plank = 1, Raft = 2;
        public int version = 1;
        public Step step;
        public int[] pieces = { Branch, Branch, Branch, Branch };
        public int roof = -1, site = -1;
        public bool muted;

        public int Count(int piece)
        {
            int count = 0;
            foreach (int item in pieces) if (item == piece) ++count;
            return count;
        }
        public bool HasHome => site >= 0;
        public int Stamps => step == Step.Garden ? 2 : HasHome ? 1 : 0;
        public int RaftIndex => Array.IndexOf(pieces, Raft);

        public bool CanMerge(int from, int into)
        {
            return step == Step.Merge && from >= 0 && from < 4 && into >= 0 && into < 4 &&
                   from != into && pieces[from] >= Branch && pieces[from] <= Plank && pieces[from] == pieces[into];
        }

        public bool Merge(int from, int into)
        {
            if (!CanMerge(from, into)) return false;
            pieces[from] = Empty;
            if (++pieces[into] == Raft) step = Step.Launch;
            return true;
        }

        public bool Rescue()
        {
            if (step != Step.Launch) return false;
            pieces[RaftIndex] = Empty;
            step = Step.Roof;
            return true;
        }

        public bool SetRoof(int index)
        {
            if ((step != Step.Roof && !HasHome) || index < 0 || index > 1) return false;
            roof = index;
            if (step == Step.Roof) step = Step.Site;
            return true;
        }

        public bool PlaceHome(int index)
        {
            if (step != Step.Site || index < 0 || index > 2) return false;
            site = index;
            step = Step.Home;
            return true;
        }

        public bool BeginBridge() => Advance(Step.Home, Step.Fetch);
        public bool FetchBranch() => Advance(Step.Fetch, Step.Repair);
        public bool FinishBridge() => Advance(Step.Repair, Step.Garden);

        bool Advance(Step expected, Step next)
        {
            if (step != expected) return false;
            step = next;
            return true;
        }

        public bool Valid()
        {
            if (version != 1 || pieces == null || pieces.Length != 4 ||
                Array.Exists(pieces, p => p < Empty || p > Raft)) return false;
            if (step == Step.Merge || step == Step.Launch)
            {
                if (roof != -1 || site != -1) return false;
                if (step == Step.Launch) return Count(Raft) == 1 && Count(Empty) == 3;
                return Count(Raft) == 0 && Count(Branch) + 2 * Count(Plank) == 4;
            }
            if (Count(Empty) != 4) return false;
            if (step == Step.Roof) return site == -1 && roof == -1;
            if (roof < 0 || roof > 1) return false;
            if (step == Step.Site) return site == -1;
            return (int)step >= (int)Step.Home && (int)step <= (int)Step.Garden && site >= 0 && site <= 2;
        }
    }
}
