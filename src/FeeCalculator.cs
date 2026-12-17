using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AgencyFee
{
    /// <summary>一档计费区间。金额单位：万元。</summary>
    public sealed class FeeBracket
    {
        public readonly decimal LowWan;
        public readonly decimal HighWan;   // 最高档为 decimal.MaxValue
        public readonly decimal Rate;      // 0.015m 表示 1.5%
        public readonly string RangeText;
        public readonly string RateText;

        public FeeBracket(decimal lowWan, decimal highWan, decimal rate, string rangeText, string rateText)
        {
            LowWan = lowWan;
            HighWan = highWan;
            Rate = rate;
            RangeText = rangeText;
            RateText = rateText;
        }
    }

    /// <summary>某一档实际计费金额。</summary>
    public sealed class FeeSegment
    {
        public readonly FeeBracket Bracket;
        public readonly decimal AmountWan;
        public readonly decimal FeeYuanExact;

        public FeeSegment(FeeBracket bracket, decimal amountWan, decimal feeYuanExact)
        {
            Bracket = bracket;
            AmountWan = amountWan;
            FeeYuanExact = feeYuanExact;
        }
    }

    /// <summary>一次完整计算的结果。</summary>
    public sealed class FeeResult
    {
        public decimal AmountWan;
        public decimal AmountYuan;
        public decimal FeeYuanExact;
        public decimal FeeYuan;          // 四舍五入至元
        public decimal EffectiveRate;     // 综合费率，百分数
        public List<FeeSegment> Segments;

        public FeeResult()
        {
            Segments = new List<FeeSegment>();
        }

        public bool HasAmount
        {
            get { return AmountWan > 0m; }
        }
    }

    /// <summary>
    /// 招标代理服务费计算核心。
    /// 计费方法：差额定率累进法；金额单位：万元；服务费结果四舍五入至元。
    /// 费率来自本项目招标文件《招标代理服务费》费率表。
    /// </summary>
    public static class FeeCalculator
    {
        public const decimal MaxAmountWan = 1000000000000m; // 防止异常输入造成溢出

        private static readonly FeeBracket[] _brackets = new FeeBracket[]
        {
            new FeeBracket(0m,           100m,          0.015m,     "100 以下",          "1.5%"),
            new FeeBracket(100m,         500m,          0.011m,     "100 – 500",         "1.1%"),
            new FeeBracket(500m,         1000m,         0.008m,     "500 – 1,000",       "0.8%"),
            new FeeBracket(1000m,        5000m,         0.005m,     "1,000 – 5,000",     "0.5%"),
            new FeeBracket(5000m,        10000m,        0.0025m,    "5,000 – 10,000",    "0.25%"),
            new FeeBracket(10000m,       50000m,        0.0005m,    "10,000 – 50,000",   "0.05%"),
            new FeeBracket(50000m,       100000m,       0.00035m,   "50,000 – 100,000",  "0.035%"),
            new FeeBracket(100000m,      500000m,       0.00008m,   "100,000 – 500,000", "0.008%"),
            new FeeBracket(500000m,      1000000m,      0.00006m,   "500,000 – 1,000,000", "0.006%"),
            new FeeBracket(1000000m,     decimal.MaxValue, 0.00004m, "1,000,000 以上",  "0.004%")
        };

        public static FeeBracket[] Brackets
        {
            get { return _brackets; }
        }

        public static FeeResult Calculate(decimal amountWan)
        {
            if (amountWan < 0m)
            {
                throw new ArgumentOutOfRangeException("amountWan", "中标金额不能为负数。");
            }
            if (amountWan > MaxAmountWan)
            {
                throw new ArgumentOutOfRangeException("amountWan", "中标金额超出工具可计算范围。");
            }

            FeeResult result = new FeeResult();
            result.AmountWan = amountWan;
            result.AmountYuan = amountWan * 10000m;

            decimal fee = 0m;
            for (int i = 0; i < _brackets.Length; i++)
            {
                FeeBracket bracket = _brackets[i];
                if (amountWan <= bracket.LowWan)
                {
                    break;
                }

                decimal top = amountWan < bracket.HighWan ? amountWan : bracket.HighWan;
                decimal segmentWan = top - bracket.LowWan;
                if (segmentWan <= 0m)
                {
                    continue;
                }

                // 万元 × 10000 = 元；再乘以费率。
                decimal segmentFee = segmentWan * 10000m * bracket.Rate;
                result.Segments.Add(new FeeSegment(bracket, segmentWan, segmentFee));
                fee += segmentFee;
            }

            result.FeeYuanExact = fee;
            result.FeeYuan = decimal.Round(fee, 0, MidpointRounding.AwayFromZero);
            result.EffectiveRate = result.AmountYuan > 0m
                ? fee / result.AmountYuan * 100m
                : 0m;
            return result;
        }

        /// <summary>把用户输入解析为万元金额，兼容千分位、全角数字和单位后缀。</summary>
        public static bool TryParseAmount(string input, string unit, out decimal amountWan, out string error)
        {
            amountWan = 0m;
            error = null;

            if (string.IsNullOrEmpty(input) || input.Trim().Length == 0)
            {
                error = "请输入中标金额";
                return false;
            }

            string text = input.Trim();
            if (text.EndsWith("万元", StringComparison.Ordinal))
            {
                text = text.Substring(0, text.Length - 2);
            }
            else if (text.EndsWith("元", StringComparison.Ordinal))
            {
                text = text.Substring(0, text.Length - 1);
            }

            StringBuilder sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '0' && c <= '9')
                {
                    sb.Append(c);
                }
                else if (c >= '０' && c <= '９') // 全角数字
                {
                    sb.Append((char)('0' + (c - '０')));
                }
                else if (c == '.' || c == '．')
                {
                    sb.Append('.');
                }
                else if (c == ',' || c == '，' || c == ' ' || c == '\u00A0' ||
                         c == '\t' || c == '￥' || c == '¥')
                {
                    // 忽略千分位、空格与货币符号
                }
                else
                {
                    error = "金额中只能包含数字和小数点";
                    return false;
                }
            }

            string clean = sb.ToString();
            if (clean.Length == 0)
            {
                error = "请输入有效金额";
                return false;
            }

            decimal value;
            if (!decimal.TryParse(clean, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value))
            {
                error = "金额格式不正确";
                return false;
            }

            bool isYuan = string.Equals(unit, "元", StringComparison.Ordinal);
            amountWan = isYuan ? value / 10000m : value;

            if (amountWan < 0m)
            {
                error = "金额不能为负数";
                return false;
            }
            if (amountWan == 0m)
            {
                error = "请输入大于 0 的金额";
                return false;
            }
            if (amountWan > MaxAmountWan)
            {
                error = "金额过大，请检查输入";
                return false;
            }

            return true;
        }

        public static string FormatWan(decimal value)
        {
            return value.ToString("#,##0.######", CultureInfo.InvariantCulture);
        }

        public static string FormatYuan(decimal value)
        {
            return value.ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        public static string FormatYuanInteger(decimal value)
        {
            return value.ToString("#,##0", CultureInfo.InvariantCulture);
        }

        public static string FormatPercent(decimal percent)
        {
            return percent.ToString("0.######", CultureInfo.InvariantCulture) + "%";
        }
    }
}
