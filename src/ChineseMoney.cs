using System;
using System.Collections.Generic;
using System.Text;

namespace AgencyFee
{
    /// <summary>把以元为单位的整数金额转换为人民币大写。</summary>
    public static class ChineseMoney
    {
        private static readonly string[] Digits =
            { "零", "壹", "贰", "叁", "肆", "伍", "陆", "柒", "捌", "玖" };

        private static readonly string[] Units = { "", "拾", "佰", "仟" };

        private static readonly string[] BigUnits = { "", "万", "亿", "万亿" };

        public static string ToChineseYuan(decimal yuan)
        {
            decimal rounded = decimal.Round(yuan, 0, MidpointRounding.AwayFromZero);
            if (rounded == 0m)
            {
                return "人民币零元整";
            }

            bool negative = rounded < 0m;
            if (negative)
            {
                rounded = -rounded;
            }

            if (rounded > 9999999999999999m)
            {
                return "金额过大";
            }

            long value = (long)rounded;
            string integer = IntegerToChinese(value);
            return "人民币" + (negative ? "负" : "") + integer + "元整";
        }

        public static string IntegerToChinese(long value)
        {
            if (value == 0)
            {
                return "零";
            }

            List<int> groups = new List<int>();
            long rest = value;
            while (rest > 0)
            {
                groups.Add((int)(rest % 10000L));
                rest /= 10000L;
            }

            StringBuilder sb = new StringBuilder();
            bool needZero = false;

            for (int i = groups.Count - 1; i >= 0; i--)
            {
                int group = groups[i];
                if (group == 0)
                {
                    if (sb.Length > 0)
                    {
                        needZero = true;
                    }
                    continue;
                }

                if (sb.Length > 0 && (needZero || group < 1000))
                {
                    if (sb[sb.Length - 1] != '零')
                    {
                        sb.Append('零');
                    }
                }

                sb.Append(GroupToChinese(group));
                if (i < BigUnits.Length)
                {
                    sb.Append(BigUnits[i]);
                }
                needZero = false;
            }

            while (sb.Length > 1 && sb[sb.Length - 1] == '零')
            {
                sb.Length--;
            }

            return sb.ToString();
        }

        private static string GroupToChinese(int group)
        {
            StringBuilder sb = new StringBuilder();
            bool pendingZero = false;

            for (int pos = 3; pos >= 0; pos--)
            {
                int divisor = 1;
                for (int k = 0; k < pos; k++)
                {
                    divisor *= 10;
                }

                int digit = (group / divisor) % 10;
                if (digit == 0)
                {
                    if (sb.Length > 0)
                    {
                        pendingZero = true;
                    }
                    continue;
                }

                if (pendingZero)
                {
                    sb.Append('零');
                    pendingZero = false;
                }

                sb.Append(Digits[digit]);
                sb.Append(Units[pos]);
            }

            return sb.ToString();
        }
    }
}
