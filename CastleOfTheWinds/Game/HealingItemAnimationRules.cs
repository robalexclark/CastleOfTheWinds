namespace CastleOfTheWinds.Game;

public static class HealingItemAnimationRules
{
    // Native 10a8:2470 draws each 100-particle batch before checking the DOS clock.
    public static uint AdvanceRandom(uint random, Func<int> readClock)
    {
        int start = readClock();
        do
        {
            for (int particle = 0; particle < 100; particle++)
            {
                random = OriginalRandomRules.Next(random, 32).State;
                random = OriginalRandomRules.Next(random, 32).State;
                random = OriginalRandomRules.Next(random, 8).State;
            }
            int current = readClock();
            if (!SpellAnimationRules.Continue(start, current)) return random;
        } while (true);
    }
}
