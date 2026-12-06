using System;

namespace Bamex.StrandedDeep.BetterLabels
{
    // Pure policy, shared by runtime and standalone tests. Exactly two local slots.
    internal sealed class InputCapture<T> where T : class
    {
        private readonly T[] _active = new T[2];
        private readonly T[] _released = new T[2];
        private readonly int[] _releaseFrame = new int[2];
        private readonly int[] _blockedReads = new int[2];
        [ThreadStatic] private static T _readOwner;

        internal bool Acquire(int slot, T owner)
        {
            if (slot < 0 || slot >= 2 || owner == null || _active[slot] != null ||
                Object.ReferenceEquals(_active[1-slot], owner)) return false;
            _active[slot] = owner;
            _released[slot] = null;
            _blockedReads[slot] = 0;
            return true;
        }
        internal void Release(int slot, T owner, int frame)
        {
            if (slot < 0 || slot >= 2 || owner == null || !Object.ReferenceEquals(_active[slot], owner)) return;
            _released[slot] = owner;
            _releaseFrame[slot] = frame;
            _active[slot] = null;
        }
        internal bool HasOwner(T owner)
        {
            return owner != null && (Object.ReferenceEquals(_active[0],owner) || Object.ReferenceEquals(_active[1],owner) ||
                Object.ReferenceEquals(_released[0],owner) || Object.ReferenceEquals(_released[1],owner));
        }
        internal bool IsCaptured(T owner, int frame)
        {
            if (owner == null) return false;
            for (int i=0;i<2;i++)
            {
                if (_released[i]!=null && _releaseFrame[i]!=frame) _released[i]=null;
                if (Object.ReferenceEquals(_active[i],owner) || Object.ReferenceEquals(_released[i],owner)) return true;
            }
            return false;
        }
        internal bool Blocks(T owner, int frame)
        {
            if (Object.ReferenceEquals(_readOwner,owner) || !IsCaptured(owner,frame)) return false;
            for (int i=0;i<2;i++)
                if (Object.ReferenceEquals(_active[i],owner) || Object.ReferenceEquals(_released[i],owner))
                {
                    if (_blockedReads[i] < Int32.MaxValue) _blockedReads[i]++;
                    break;
                }
            return true;
        }
        internal int BlockedReads(int slot) { return slot>=0 && slot<2 ? _blockedReads[slot] : 0; }
        internal T BeginRead(T owner)
        {
            if (owner == null || (!Object.ReferenceEquals(_active[0],owner) && !Object.ReferenceEquals(_active[1],owner)))
                throw new InvalidOperationException("Editor read without active capture");
            T previous=_readOwner;
            _readOwner=owner;
            return previous;
        }
        internal void EndRead(T previous) { _readOwner=previous; }
        internal void Clear()
        {
            for (int i=0;i<2;i++) { _active[i]=null; _released[i]=null; _blockedReads[i]=0; }
            _readOwner=null;
        }
    }
}
