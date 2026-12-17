using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AgencyFee
{
    /// <summary>无界面自检入口，供构建脚本调用。</summary>
    public static class SelfTest
    {
        private static int _passed;
        private static int _failed;
        private static readonly List<string> _failures = new List<string>();

        public static int Main(string[] args)
        {
            try { Console.OutputEncoding = Encoding.UTF8; }
            catch { }

            Console.WriteLine("招标代理服务费计算核心自检");
            Console.WriteLine("----------------------------------------");

            CheckFee("0 万元", 0m, 0m, 0m);
            CheckFee("100 万元", 100m, 15000m, 1.5m);
            CheckFee("500 万元", 500m, 59000m, 1.18m);
            CheckFee("1,000 万元", 1000m, 99000m, 0.99m);
            CheckFee("5,000 万元", 5000m, 299000m, 0.598m);
            CheckFee("10,000 万元", 10000m, 424000m, 0.424m);
            CheckFee("50,000 万元", 50000m, 624000m, 0.1248m);
            CheckFee("100,000 万元", 100000m, 799000m, 0.0799m);
            CheckFee("500,000 万元", 500000m, 1119000m, 0.02238m);
            CheckFee("1,000,000 万元", 1000000m, 1419000m, 0.01419m);
            CheckFee("1,000,001 万元", 1000001m, 1419000m, 0.01419m);
            CheckFee("1,234.5678 万元", 1234.5678m, 110728m, 0.8969m);
            CheckFee("0.3333 万元（四舍五入 49.995→50）", 0.3333m, 50m, 1.5m);
            CheckFee("999,999.9999 万元", 999999.9999m, 1419000m, 0.01419m);

            CheckExact("1,234.5678 万元计算值", 1234.5678m, 110728.39m);
            CheckSegments("5,000 万元档数", 5000m, 4);
            CheckSegments("1,000,001 万元档数", 1000001m, 10);

            CheckChinese(0m, "人民币零元整");
            CheckChinese(1m, "人民币壹元整");
            CheckChinese(10m, "人民币壹拾元整");
            CheckChinese(101m, "人民币壹佰零壹元整");
            CheckChinese(1001m, "人民币壹仟零壹元整");
            CheckChinese(10000m, "人民币壹万元整");
            CheckChinese(10001m, "人民币壹万零壹元整");
            CheckChinese(99000m, "人民币玖万玖仟元整");
            CheckChinese(100000m, "人民币壹拾万元整");
            CheckChinese(1000000m, "人民币壹佰万元整");
            CheckChinese(1000001m, "人民币壹佰万零壹元整");
            CheckChinese(1419004m, "人民币壹佰肆拾壹万玖仟零肆元整");
            CheckChinese(100000000m, "人民币壹亿元整");
            CheckChinese(100000001m, "人民币壹亿零壹元整");
            CheckChinese(100010000m, "人民币壹亿零壹万元整");
            CheckChinese(123456789m, "人民币壹亿贰仟叁佰肆拾伍万陆仟柒佰捌拾玖元整");
            CheckChinese(1000000000000m, "人民币壹万亿元整");

            CheckParse("1,234.5678", "万元", 1234.5678m, true);
            CheckParse("１２３４．５", "万元", 1234.5m, true);
            CheckParse("3333", "元", 0.3333m, true);
            CheckParse("100万元", "万元", 100m, true);
            CheckParse("￥ 1,000.00", "元", 0.1m, true);
            CheckParse("", "万元", 0m, false);
            CheckParse("abc", "万元", 0m, false);
            CheckParse("-1", "万元", 0m, false);
            CheckParse("0", "万元", 0m, false);
            CheckParse("1.2.3", "万元", 0m, false);

            Console.WriteLine("----------------------------------------");
            Console.WriteLine(string.Format("通过 {0} 项，失败 {1} 项", _passed, _failed));
            if (_failed > 0)
            {
                Console.WriteLine();
                Console.WriteLine("失败明细：");
                for (int i = 0; i < _failures.Count; i++)
                {
                    Console.WriteLine("  - " + _failures[i]);
                }
                return 1;
            }
            Console.WriteLine("SELFTEST OK");
            return 0;
        }

        private static void CheckFee(string name, decimal amountWan, decimal expectedRounded, decimal expectedEffective)
        {
            try
            {
                FeeResult result = FeeCalculator.Calculate(amountWan);
                bool ok = result.FeeYuan == expectedRounded &&
                          Math.Abs(result.EffectiveRate - expectedEffective) < 0.0000005m;
                Report(ok, name + string.Format("：结果 {0} 元，综合费率 {1}%",
                    FeeCalculator.FormatYuanInteger(result.FeeYuan),
                    result.EffectiveRate.ToString("0.######", CultureInfo.InvariantCulture)));
            }
            catch (Exception ex)
            {
                Report(false, name + "：异常 " + ex.Message);
            }
        }

        private static void CheckExact(string name, decimal amountWan, decimal expectedExact)
        {
            try
            {
                FeeResult result = FeeCalculator.Calculate(amountWan);
                bool ok = result.FeeYuanExact == expectedExact;
                Report(ok, name + "：计算值 " + result.FeeYuanExact.ToString("0.####", CultureInfo.InvariantCulture) + " 元");
            }
            catch (Exception ex)
            {
                Report(false, name + "：异常 " + ex.Message);
            }
        }

        private static void CheckSegments(string name, decimal amountWan, int expected)
        {
            FeeResult result = FeeCalculator.Calculate(amountWan);
            Report(result.Segments.Count == expected,
                name + "：实际 " + result.Segments.Count + " 档，预期 " + expected + " 档");
        }

        private static void CheckChinese(decimal amount, string expected)
        {
            string actual = ChineseMoney.ToChineseYuan(amount);
            Report(actual == expected, "大写 " + amount.ToString(CultureInfo.InvariantCulture) + "： " + actual +
                (actual == expected ? "" : "（预期 " + expected + "）"));
        }

        private static void CheckParse(string input, string unit, decimal expectedWan, bool expectedOk)
        {
            decimal wan;
            string error;
            bool ok = FeeCalculator.TryParseAmount(input, unit, out wan, out error);
            bool pass = ok == expectedOk && (!ok || wan == expectedWan);
            Report(pass, "解析 \"" + input + "\"（" + unit + "）： " +
                (ok ? wan.ToString("0.######", CultureInfo.InvariantCulture) + " 万元" : "拒绝：" + error));
        }

        private static void Report(bool ok, string message)
        {
            if (ok)
            {
                _passed++;
                Console.WriteLine("[通过] " + message);
            }
            else
            {
                _failed++;
                _failures.Add(message);
                Console.WriteLine("[失败] " + message);
            }
        }
    }
}
