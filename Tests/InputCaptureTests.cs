using System;
using Bamex.StrandedDeep.BetterLabels;
internal static class InputCaptureTests
{
    private static int n;
    private static void Check(bool value, string name) { if (!value) throw new Exception(name); n++; Console.WriteLine("PASS " + name); }
    public static int Main()
    {
        var c=new InputCapture<object>(); var p1=new object(); var p2=new object(); var other=new object();
        Check(!c.Blocks(p1,1) && !c.Blocks(p2,1),"inactive pass through");
        Check(!c.Acquire(-1,p1) && !c.Acquire(2,p1) && !c.Acquire(0,null),"invalid acquire rejected");
        Check(c.Acquire(0,p1),"P1 acquire");
        Check(c.Blocks(p1,1) && !c.Blocks(p2,1) && !c.Blocks(other,1),"P1 only blocked");
        Check(c.BlockedReads(0)==1 && c.BlockedReads(1)==0,"blocked read counter belongs to P1");
        Check(!c.Acquire(0,p2) && !c.Acquire(1,p1),"no duplicate owner");
        Check(c.Acquire(1,p2) && c.Blocks(p1,1) && c.Blocks(p2,1),"both blocked");
        object prior=c.BeginRead(p1);
        try { Check(!c.Blocks(p1,1) && c.Blocks(p2,1) && c.IsCaptured(p1,1),"P1 editor bypass only");
            object nested=c.BeginRead(p2); try { Check(c.Blocks(p1,1) && !c.Blocks(p2,1),"nested owner scope"); }
            finally { c.EndRead(nested); }
            Check(!c.Blocks(p1,1) && c.Blocks(p2,1),"nested restore");
        } finally { c.EndRead(prior); }
        Check(c.Blocks(p1,1) && c.Blocks(p2,1),"bypass restored");
        prior=c.BeginRead(p1); try { throw new Exception("test"); } catch (Exception) {} finally { c.EndRead(prior); }
        Check(c.Blocks(p1,1),"exception restore");
        c.Release(0,other,2); Check(c.Blocks(p1,3),"wrong owner release ignored");
        c.Release(0,p1,4); Check(c.Blocks(p1,4) && c.Blocks(p2,4),"same frame fence");
        Check(!c.Blocks(p1,5) && c.Blocks(p2,5),"P1 free P2 remains blocked");
        bool rejected=false; try { c.BeginRead(p1); } catch(InvalidOperationException) { rejected=true; }
        Check(rejected,"closed editor cannot bypass");
        Check(c.Acquire(0,p1) && c.BlockedReads(0)==0 && c.Blocks(p1,5),"reopen resets counter");
        c.Release(1,p2,5); Check(c.Blocks(p2,5) && !c.Blocks(p2,6) && c.Blocks(p1,6),"P2 independent release");
        c.Clear(); Check(!c.Blocks(p1,6) && !c.Blocks(p2,5) && !c.HasOwner(p1),"disarm clears");
        Console.WriteLine("INPUT_CAPTURE_PASS="+n); return 0;
    }
}
