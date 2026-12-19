using System;
using System.Collections.Generic;

namespace ShoeRules
{
    public static class Rules
    {
        public static decimal FinalPrice(decimal price, int discount)
        {
            if (price < 0 || discount < 0 || discount > 100)
                throw new ArgumentOutOfRangeException("Проверьте цену и скидку.");
            return Math.Round(price * (100 - discount) / 100m, 2, MidpointRounding.AwayFromZero);
        }

        public static Dictionary<int, int> ParseSizes(string input)
        {
            var result = new Dictionary<int, int>();
            long total = 0;
            foreach (string entry in input.Split(','))
            {
                string[] parts = entry.Split(':');
                if (parts.Length != 2 || !int.TryParse(parts[0], out int size) ||
                    !int.TryParse(parts[1], out int quantity) || size < 1 || size > 99 ||
                    quantity < 0 || result.ContainsKey(size))
                    throw new FormatException("Укажите каждый размер один раз и остаток от нуля. Пример 37:2, 38:4.");
                total += quantity;
                if (total > int.MaxValue) throw new OverflowException("Слишком большой остаток.");
                result.Add(size, quantity);
            }
            return result;
        }
    }
}
