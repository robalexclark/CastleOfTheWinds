using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class SpellDurationSelfTest
{
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993,8,7,14,22,9,TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    public static void Run(NeImage[] games)
    {
        foreach (ushort duration in new ushort[]{0,1,100,101,600,32767,32768,65535})
        {
            var session = new OpeningGameSession(games[0],[45,45,45,45],timeProvider:new Clock());
            ItemStore.Put(session.Data,0xb6,0);
            ItemStore.Put(session.Data,0x4d14,65535); ItemStore.Put(session.Data,0x4d16,1);
            ItemStore.Put(session.Data,0x640+2*12,duration); session.Data[0x63e+2*12]=1;
            uint before=session.Snapshot().Clock;
            var pending=session.CastSpell(2);
            Require(pending.Casting is {Phase:"target"},"Live-duration Light lost target setup.");
            Require(pending.Clock-before==(duration is >100 and <32768 ? 1u : 0u),"Long-cast precharge boundary changed.");
            Require(ItemStore.Word(session.Data,0x32e)==(duration is >100 and <32768 ? 0 : duration),"Deferred time was not captured once.");
            var cancelled=session.CancelTarget(pending.Casting!.Id);
            Require(cancelled.Casting is null && cancelled.Clock==pending.Clock,"Cancel charged deferred time or refunded prepaid time.");
        }
        var selector=new OpeningGameSession(games[0],[45,45,45,45],timeProvider:new Clock());
        selector.Data[0x63e+10*12]=1; ItemStore.Put(selector.Data,0x640+10*12,50);
        ItemStore.Put(selector.Data,0xb6,0);
        uint start=selector.Snapshot().Clock;
        var opened=selector.CastSpell(10);
        Require(opened.Casting is {Phase:"item-selection"} && opened.Clock==start,"Short Identify charged before its modal returned.");
        var closed=selector.SelectIdentifyItem(opened.Casting!.Id,null);
        Require(closed.Casting is null && closed.Clock-start==50,"Short Identify Cancel lost its caller time charge.");
        Console.WriteLine("PASS live signed casting duration, zero/long/deferred time, target cancellation and selector caller continuation.");
    }
    static void Require(bool value,string message) { if(!value) throw new InvalidDataException(message); }
}
