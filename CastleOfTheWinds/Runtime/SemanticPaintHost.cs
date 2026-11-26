using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

// Semantic Win16 paint lifetime shared by the public session and declared development hosts.
internal sealed class SemanticPaintHost(Func<RecoveredOpeningGame> world, ItemStore items, NeImage image)
{
    readonly LiveSceneGraphics graphics = new(image);
    byte[] Data => world().Player.Data;
    ushort Word(int offset) => ItemStore.Word(Data,offset);
    internal bool IsConfigured => paintHost is not null;
    internal object? ExportContext => paintHost is { } host ? new { clientRect=host.Client.ToArray(),dirtyRects=host.Dirty.Select(r=>r.ToArray()).ToArray(),virtualResources=host.VirtualResources } : null;
    internal void ClearEvents() => paintEvents.Clear();
    internal Action CaptureRollback()
    {
        var context=paintHost; var events=paintEvents.ToArray();
        return () => { paintHost=context; paintEvents.Clear();paintEvents.AddRange(events); };
    }
    internal sealed record Context(int[] Client, int[][] Dirty, bool VirtualResources);
    Context? paintHost;
    internal Action<bool,bool>? TerminalPainter { get; set; }
    readonly List<object> paintEvents = [];
    internal IReadOnlyList<object> Events => paintEvents.ToArray();
    internal object PendingRegions => paintHost is { Dirty.Length: > 0 } host
        ? new Dictionary<string,object> { [Word(0x4eae).ToString()] = host.Dirty }
        : new Dictionary<string,object>();
    internal void Configure(int[] client, int[][] dirty, bool virtualResources = false, bool requireWindow = true)
    {
        ValidateRectangles(client,dirty);
        if (requireWindow && !virtualResources && Word(0x4eae) == 0) throw new ArgumentException("Native UpdateWindow paint context requires a bound non-null main HWND.");
        paintHost = new(client.ToArray(), [], virtualResources);
        foreach (int[] rectangle in dirty) Invalidate(rectangle);
    }
    internal static void ValidateRectangles(int[] client, int[][] dirty)
    {
        if (client.Length != 4 || client[0] != 0 || client[1] != 0 || client[2] <= 0 || client[3] <= 0 || client.Any(value=>value is < short.MinValue or > short.MaxValue))
            throw new ArgumentException("Expected an origin-based signed Win16 client rectangle.");
        foreach (int[] rectangle in dirty)
            if (rectangle.Length != 4 || rectangle.Any(value=>value is < short.MinValue or > short.MaxValue)) throw new ArgumentException("Expected signed Win16 dirty rectangles.");
    }
    internal void Initialize((ushort Width, ushort Height)? clientSize = null)
    {
        // Native new-game/load ends with full invalidation; the port owns a logical
        // client matching its declared viewport and two successful software DCs.
        int width=clientSize?.Width ?? Word(0x495e)*32,height=clientSize?.Height ?? Word(0x4d68)*32;
        // Keep the owned parent layout consistent with1000:1ab8 before Options can resize its child.
        int bar = Word(0x9e) == 0 ? 0 : Math.Max(26, unchecked((ushort)(Word(0x4134) * 3)) >> 1) + 5;
        ItemStore.Put(Data,0x4128,unchecked((ushort)width)); ItemStore.Put(Data,0x412a,unchecked((ushort)(height+bar)));
        ItemStore.Put(Data,0x4138,unchecked((ushort)width)); ItemStore.Put(Data,0x413a,unchecked((ushort)(height+bar)));
        // Publish the logical game client read by native1058:0066, independently of browser CSS size.
        ItemStore.Put(Data,0x412c,unchecked((ushort)width)); ItemStore.Put(Data,0x412e,unchecked((ushort)height));
        Configure([0,0,width,height],[],virtualResources:true);
        Invalidate(null);
    }
    internal void ResizeClient(ushort width, ushort height)
    {
        if (paintHost is not { } host) return;
        Configure([0,0,width,height],[],host.VirtualResources);
        Invalidate(null);
    }
    static int[]? ClipPaint(int[] rectangle, int[] client)
    {
        int left=Math.Max(rectangle[0],client[0]),top=Math.Max(rectangle[1],client[1]),right=Math.Min(rectangle[2],client[2]),bottom=Math.Min(rectangle[3],client[3]);
        return left < right && top < bottom ? [left,top,right,bottom] : null;
    }
    internal void Invalidate(int[]? rectangle)
    {
        if (paintHost is not { } host) return;
        if (ClipPaint(rectangle ?? host.Client,host.Client) is { } clipped)
            paintHost = host with { Dirty = [.. host.Dirty,clipped] };
    }
    internal void InvalidateTile(MapPosition point)
        => Invalidate([(point.X-Word(0x3d84))*32,(point.Y-Word(0x4be8))*32,(point.X-Word(0x3d84)+1)*32,(point.Y-Word(0x4be8)+1)*32]);
    internal void Scroll(int dx, int dy)
    {
        if (paintHost is not { } host || dx == 0 && dy == 0) return;
        paintHost = host with { Dirty = [] };
        foreach (int[] r in host.Dirty) Invalidate([r[0]+dx,r[1]+dy,r[2]+dx,r[3]+dy]);
        int[] c=host.Client;
        if (dx > 0) Invalidate([c[0],c[1],Math.Min(c[2],c[0]+dx),c[3]]);
        else if (dx < 0) Invalidate([Math.Max(c[0],c[2]+dx),c[1],c[2],c[3]]);
        if (dy > 0) Invalidate([c[0],c[1],c[2],Math.Min(c[3],c[1]+dy)]);
        else if (dy < 0) Invalidate([c[0],Math.Max(c[1],c[3]+dy),c[2],c[3]]);
    }
    internal void BeforeRangedAnimation()
    {
        // Original10a0:1cd1/1cdf: animation option then literal UpdateWindow(main HWND).
        // A software production host owns equivalent resources; raw NULL HWND cannot dispatch.
        if (Word(0xb6) != 0 && (paintHost?.VirtualResources == true || Word(0x4eae) != 0)) Paint();
    }
    internal void Paint()
    {
        if (paintHost is not { } host)
            throw new NotSupportedException("Native10a0:03aa synchronous scrolling paint requires declared host dirty-region provenance."); // recovery-guard: e1-run-scroll-paint
        if (host.Dirty.Length == 0) return;
        if (Data[0x4eb6] is 4 or 5 or 6 && TerminalPainter is not null)
        {
            PaintTerminalRaw(true); return;
        }
        if (Data[0x4eb6] != 1)
            throw new NotSupportedException($"Native1000:0d30 synchronous paint for phase{Data[0x4eb6]} requires its phase-specific painter."); // recovery-guard: e1-run-scroll-paint
        PaintCore(host);
    }
    internal void PaintTerminalRaw(bool beginSucceeded)
    {
        if (paintHost is not { } host || TerminalPainter is null)
            throw new NotSupportedException("Native1000:0d30 terminal paint requires its owned window continuation."); // recovery-guard: e1-run-scroll-paint
        if (beginSucceeded) paintHost=host with { Dirty=[] };
        TerminalPainter(beginSucceeded,host.VirtualResources);
    }
    // Diagnostic raw03aa executes its registered-actor tail even with an empty rcPaint.
    internal void PaintRawNormal()
    {
        if (paintHost is not { } host) throw new ArgumentException("Raw normal paint requires declared host context.");
        PaintCore(host);
    }
    void PaintCore(Context host)
    {
        if (!host.VirtualResources) LiveSceneGraphics.RequireNativePaintResources(Data);
        int[] dirty=host.Dirty.Length == 0 ? [0,0,0,0] : [host.Dirty.Min(r=>r[0]),host.Dirty.Min(r=>r[1]),host.Dirty.Max(r=>r[2]),host.Dirty.Max(r=>r[3])];
        paintHost=host with { Dirty=[] }; // BeginPaint validates, then1106 may invalidate anew after EndPaint.
        graphics.ApplyNormalPaintGameplay(world(),items,dirty[0],dirty[1],dirty[2],dirty[3],(l,t,r,b)=>Invalidate([l,t,r,b]));
        if (!host.VirtualResources) paintEvents.Add(new { hwnd=Word(0x4eae),dirtyRect=dirty,viewport=new[]{Word(0x3d84),Word(0x4be8)},mode=0 });
    }

}
