namespace CastleOfTheWinds.Game;

public readonly record struct CurrencyWallet(uint Ones, uint Tens, uint Hundreds, uint Thousands, uint Bank);
public readonly record struct CurrencyCredit(int DenominationIndex, uint Quantity);
public readonly record struct CurrencyAdjustment(bool Add, uint Amount);
// Refresh records native1020:1c96 purse-view invalidation, not1068:1ce4 player-load recalculation.
public readonly record struct CurrencyPayment(CurrencyWallet Wallet, CurrencyAdjustment[] Adjustments, bool Refresh);

public static class CurrencyRules
{
    // Episode I 1058:1700. Coin quantities and the returned total are unsigned dwords.
    public static uint WalletTotal(CurrencyWallet wallet) => unchecked(wallet.Ones + wallet.Tens * 10 + wallet.Hundreds * 100 + wallet.Thousands * 1000);

    // Episode I 1058:176a/1822. Original callers must check affordability first.
    public static bool TryPay(CurrencyWallet wallet, uint amount, out CurrencyPayment payment)
    {
        payment = new(wallet, [], false);
        uint total = WalletTotal(wallet);
        if (unchecked(total + wallet.Bank) < amount) return false;
        uint fromWallet = Math.Min(total, amount);
        wallet = wallet with { Bank = wallet.Bank - (amount - fromWallet) };
        if (fromWallet == 0 && amount != 0)
        {
            payment = new(wallet, [], false);
            return true;
        }
        uint[] coins = [wallet.Ones, wallet.Tens, wallet.Hundreds, wallet.Thousands];
        var adjustments = new List<CurrencyAdjustment>(4);
        uint Borrow(int index, uint available, uint required)
        {
            if ((uint)index >= 4)
                throw new NotSupportedException("Native1058:1822 borrowing beyond four denomination slots requires adjacent purse storage recovery."); // recovery-guard: e1-container-transfer
            uint changed = BorrowQuantity(available, required);
            if (unchecked((int)coins[index]) < unchecked((int)changed)) coins[index] = unchecked(coins[index] + Borrow(index + 1, coins[index], changed));
            coins[index] = unchecked(coins[index] - changed);
            adjustments.Add(new(true, unchecked(changed * 9)));
            return unchecked(changed * 10);
        }
        if (coins[0] < fromWallet) coins[0] += Borrow(1, coins[0], fromWallet);
        coins[0] -= fromWallet;
        adjustments.Add(new(false, fromWallet));
        payment = new(new(coins[0], coins[1], coins[2], coins[3], wallet.Bank), adjustments.ToArray(), true);
        return true;
    }

    // 1058:1850 wraps the numerator; 1010:0a70 divides a signed long.
    internal static uint BorrowQuantity(uint available, uint required) =>
        unchecked((uint)(unchecked((int)(required - available + 9)) / 10));

    // Episode I 1058:19e0. Sale proceeds use ones, tens, then all remaining hundreds.
    public static CurrencyCredit[] PlanSaleCredit(uint amount)
    {
        var credits = new List<CurrencyCredit>(3);
        uint ones = amount % 10;
        if (ones != 0) credits.Add(new(0, ones));
        amount /= 10;
        uint tens = amount % 10;
        if (tens != 0) credits.Add(new(1, tens));
        amount /= 10;
        if (amount != 0) credits.Add(new(2, amount));
        return credits.ToArray();
    }

    // Episode I 1058:18f6 admitted-wallet branch. The caller performs capacity admission.
    // shortcut: missing-wallet/failed-admission coin-item fallback belongs to inventory integration.
    public static CurrencyPayment CreditAdmitted(CurrencyWallet wallet, int denominationIndex, uint quantity)
    {
        wallet = denominationIndex switch
        {
            0 => wallet with { Ones = unchecked(wallet.Ones + quantity) },
            1 => wallet with { Tens = unchecked(wallet.Tens + quantity) },
            2 => wallet with { Hundreds = unchecked(wallet.Hundreds + quantity) },
            3 => wallet with { Thousands = unchecked(wallet.Thousands + quantity) },
            _ => throw new ArgumentOutOfRangeException(nameof(denominationIndex))
        };
        return new(wallet, [new(true, quantity)], true);
    }
}
