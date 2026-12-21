using System;

namespace WSUniversalLib
{
    public static class Calculation
    {
        public static int GetQuantityForOrder(int categoryId, int supplierId,
            int count, float price, float discount)
        {
            if (count < 1 || !(price > 0) || float.IsInfinity(price) ||
                !(discount >= 0 && discount <= 100)) return -1;

            decimal[] weights = { 0m, 1.15m, 1.40m, 2.05m };
            decimal[] yieldRates = { 0m, 0.997m, 0.9988m };
            if (categoryId < 1 || categoryId >= weights.Length ||
                supplierId < 1 || supplierId >= yieldRates.Length) return -1;
            if (discount == 100) return 0;
            try
            {
                decimal unit = (decimal)price * (100m - (decimal)discount) / 100m;
                decimal total = unit * count * weights[categoryId];
                return checked((int)Math.Ceiling(total / yieldRates[supplierId]));
            }
            catch (OverflowException)
            {
                return -1;
            }
        }
    }
}
