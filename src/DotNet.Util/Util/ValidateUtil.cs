//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace DotNet.Util
{
    /// <summary>
    /// 验证工具
    /// </summary>
    public static class ValidateUtil
    {
        /// <summary>
        /// 正整数
        /// </summary>
        public static string PositiveInteger = @"^[0-9]*[1-9][0-9]*$";// 正整数正则表达式
        /// <summary>
        /// 整数
        /// </summary>
        public static string Integer = @"^-?\d+$";// 整数正则表达式
        /// <summary>
        /// 浮点数
        /// </summary>
        public static string Float = @"^[+|-]?\d*\.?\d*$";// 浮点数正则表达式

        #region P-4 静态只读正则（避免方法内 new Regex 每次调用重新解析模式并构建自动机）
        // 原实现在方法体内 new Regex(...)，每次调用都要重新解析模式串、构建自动机；
        // 其中 IsDateTime 的模式串约 1000 字符且被 DbUtil.ToDbTime 逐个日期参数调用，开销最重。
        // 改为 static readonly 复用同一个实例。模式串、RegexOptions、timeout 均与原实现逐字一致，匹配语义不变。
        private static readonly Regex Ipv6FullRegex =
            new(@"^([\da-f]{1,4}:){7}[\da-f]{1,4}$", RegexOptions.None, TimeSpan.FromSeconds(1));

        private static readonly Regex Ipv6CompressedRegex =
            new(@"^([\da-f]{1,4}:){0,5}::([\da-f]{1,4}:){0,5}[\da-f]{1,4}$", RegexOptions.None, TimeSpan.FromSeconds(1));

        private static readonly Regex DateTimeRegex =
            new(@"(((^((1[8-9]\d{2})|([2-9]\d{3}))([-\/\._])(10|12|0?[13578])([-\/\._])(3[01]|[12][0-9]|0?[1-9]))|(^((1[8-9]\d{2})|([2-9]\d{3}))([-\/\._])(11|0?[469])([-\/\._])(30|[12][0-9]|0?[1-9]))|(^((1[8-9]\d{2})|([2-9]\d{3}))([-\/\._])(0?2)([-\/\._])(2[0-8]|1[0-9]|0?[1-9]))|(^([2468][048]00)([-\/\._])(0?2)([-\/\._])(29))|(^([3579][26]00)([-\/\._])(0?2)([-\/\._])(29))|(^([1][89][0][48])([-\/\._])(0?2)([-\/\._])(29))|(^([2-9][0-9][0][48])([-\/\._])(0?2)([-\/\._])(29))|(^([1][89][2468][048])([-\/\._])(0?2)([-\/\._])(29))|(^([2-9][0-9][2468][048])([-\/\._])(0?2)([-\/\._])(29))|(^([1][89][13579][26])([-\/\._])(0?2)([-\/\._])(29))|(^([2-9][0-9][13579][26])([-\/\._])(0?2)([-\/\._])(29)))((\s+(0?[1-9]|1[012])(:[0-5]\d){0,2}(\s[AP]M))?$|(\s+([01]\d|2[0-3])(:[0-5]\d){0,2})?$))",
                RegexOptions.None, TimeSpan.FromSeconds(1));

        private static readonly Regex EmailRegex =
            new(@"^([\p{L}0-9_\-\.]+)@((\[[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.)|(([\p{L}0-9\-]+\.)+))([\p{L}]{2,}|[0-9]{1,3})(\]?)$",
                RegexOptions.None, TimeSpan.FromSeconds(1));

        private static readonly Regex EmailLooseRegex =
            new(@"[\w-]+@([\w-]+\.)+[\w-]+", RegexOptions.None, TimeSpan.FromSeconds(1));

        private static readonly Regex MobileRegex =
            new(@"^1(3[0-9]|4[56789]|5[0-35-9]|6[2567]|7[012345678]|8[0123456789]|9[1389])\d{8}$",
                RegexOptions.None, TimeSpan.FromSeconds(1));

        private static readonly Regex UserNameRegex = new(@"^[0-9a-zA-Z._@]{3,30}$", RegexOptions.None, TimeSpan.FromSeconds(1));

        private static readonly Regex LetterOrIsDigitRegex = new(@"^[0-9a-zA-Z]{3,30}$", RegexOptions.None, TimeSpan.FromSeconds(1));

        private static readonly Regex RealNameRegex = new(@"[\u4e00-\u9fa5]{2,}", RegexOptions.None, TimeSpan.FromSeconds(1));
        #endregion

        /// <summary>
        /// 匹配是否是ipV4地址
        /// </summary>
        /// <param name="ipAddress"></param>
        /// <returns>是返回 true 不是返回false</returns>
        public static bool IsIpv4(string ipAddress)
        {
            // 修复：原正则首段缺少对 0 的处理（如 0.0.0.0 / 0.1.2.3 会被误判为 false），
            // 且 ipAddress 为 null 时 match.IsMatch 会抛出 ArgumentNullException。
            // 改用 IPAddress.TryParse 严格判定 IPv4（AddressFamily == InterNetwork），
            // 并要求标准“四段点分”格式（恰好 3 个点），避免 .NET 对 1.2.3 这类宽松写法的误判；
            // 不再回退到 IsIpv6（方法名即“是否为 IPv4”，回退会导致语义与名称不符）。
            if (ipAddress == null)
            {
                return false;
            }
            var dotCount = 0;
            foreach (var c in ipAddress)
            {
                if (c == '.') dotCount++;
            }
            if (dotCount != 3)
            {
                return false;
            }
            return IPAddress.TryParse(ipAddress, out var address)
                && address.AddressFamily == AddressFamily.InterNetwork;
        }

        /// <summary>
        /// 判断输入的字符串是否是合法的IPV6 地址
        /// </summary>
        /// <param name="ipAddress"></param>
        /// <returns></returns>
        public static bool IsIpv6(string ipAddress)
        {
            // 修复：原实现未处理 null，调用方传入 null 会抛 NullReferenceException
            if (ipAddress == null)
            {
                return false;
            }
            var pattern = "";
            var temp = ipAddress;
            var strs = temp.Split(':');
            if (strs.Length > 8)
            {
                return false;
            }
            var count = GetStringCount(ipAddress, "::");
            if (count > 1)
            {
                return false;
            }
            else if (count == 0)
            {
                pattern = @"^([\da-f]{1,4}:){7}[\da-f]{1,4}$";

                return Ipv6FullRegex.IsMatch(ipAddress);
            }
            else
            {
                pattern = @"^([\da-f]{1,4}:){0,5}::([\da-f]{1,4}:){0,5}[\da-f]{1,4}$";
                return Ipv6CompressedRegex.IsMatch(ipAddress);
            }
        }

        /* *******************************************************************
         * 1、通过“:”来分割字符串看得到的字符串数组长度是否小于等于8
         * 2、判断输入的IPV6字符串中是否有“::”。
         * 3、如果没有“::”采用 ^([\da-f]{1,4}:){7}[\da-f]{1,4}$ 来判断
         * 4、如果有“::” ，判断"::"是否止出现一次
         * 5、如果出现一次以上 返回false
         * 6、^([\da-f]{1,4}:){0,5}::([\da-f]{1,4}:){0,5}[\da-f]{1,4}$
         * ******************************************************************/
        /// <summary>
        /// 判断字符串compare 在 input字符串中出现的次数
        /// </summary>
        /// <param name="input">源字符串</param>
        /// <param name="compare">用于比较的字符串</param>
        /// <returns>字符串compare 在 input字符串中出现的次数</returns>
        private static int GetStringCount(string input, string compare)
        {
            var index = input.IndexOf(compare, StringComparison.Ordinal);
            if (index != -1)
            {
                return 1 + GetStringCount(input.Substring(index + compare.Length), compare);
            }
            else
            {
                return 0;
            }
        }

        /// <summary>
        /// 验证是否为正整数
        /// </summary>
        /// <param name="expression">表达式</param>
        /// <returns></returns>
        public static bool UnsafeCharacter(string expression)
        {
            // 修复 R9-3：null 直接返回 false（不含任何不安全字符），避免 IndexOf 抛 NRE
            if (expression == null)
            {
                return false;
            }
            var result = false;
            if (!result)
            {
                result = expression.IndexOf('\'') >= 0;
            }
            if (!result)
            {
                result = expression.IndexOf('<') >= 0;
            }
            if (!result)
            {
                result = expression.IndexOf('>') >= 0;
            }
            if (!result)
            {
                result = expression.IndexOf('%') >= 0;
            }
            if (!result)
            {
                result = expression.IndexOf('_') >= 0;
            }
            if (!result)
            {
                result = expression.IndexOf('?') >= 0;
            }
            return result;
        }

        /// <summary>
        /// 验证是否为正整数
        /// </summary>
        /// <param name="expression">表达式</param>
        /// <returns></returns>
        public static bool IsInt(string expression)
        {
            var result = false;
            if (!string.IsNullOrWhiteSpace(expression))
            {
                result = Regex.IsMatch(expression.Trim(), @"^[0-9]*$", RegexOptions.None, TimeSpan.FromSeconds(1));
            }
            return result;
        }

        /// <summary>
        /// 验证是否为正整数
        /// </summary>
        /// <param name="expression">表达式</param>
        /// <returns></returns>
        public static bool IsLong(string expression)
        {
            var result = false;
            if (!string.IsNullOrWhiteSpace(expression))
            {
                //修复：原正则 ^[1-9]*$ 不包含 0，导致 IsLong("10")/IsLong("0") 等返回 false
                result = Regex.IsMatch(expression.Trim(), @"^[0-9]+$", RegexOptions.None, TimeSpan.FromSeconds(1));
            }
            return result;
        }
        /// <summary>
        /// 是否为Boolean
        /// </summary>
        /// <param name="expression"></param>
        /// <returns></returns>
        public static bool IsBoolean(string expression)
        {
            var result = false;
            if (!string.IsNullOrWhiteSpace(expression))
            {
                if (expression.Equals(true.ToString())
                    || expression.Equals(false.ToString()))
                {
                    result = true;
                }
            }
            return result;
        }


        /// <summary>
        /// 判断对象是否为Numeric类型的数字
        /// </summary>
        /// <param name="expression">表达式</param>
        /// <returns></returns>
        public static bool IsNumeric(object expression)
        {
            var result = false;
            if (expression != null)
            {
                // 装箱数值的 ToString() 随当前区域变化（de-DE 下 1234.56 → "1234,56"），
                // 再按 Invariant 解析会误判。这里统一用 InvariantCulture 取字符串。
                double value;
                result = double.TryParse(Convert.ToString(expression, CultureInfo.InvariantCulture), NumberStyles.Any, NumberFormatInfo.InvariantInfo, out value);
            }
            return result;
        }

        /*
        /// <summary>是否数字</summary>
        /// <param name="strInput">输入字符串</param>
        /// <returns>true/false</returns>
        public static bool IsNumeric(string inputNumeric)
        {
            if (inputNumeric.IsNullOrEmpty())
            {
                return false;
            }
            var reg = new Regex(@"^[-]?\d+[.]?\d*$");
            return reg.IsMatch(inputNumeric);
        }
        */
        /// <summary>
        /// 是否为Double
        /// </summary>
        /// <param name="expression"></param>
        /// <returns></returns>
        public static bool IsDouble(object expression)
        {
            var result = false;
            if (expression != null)
            {
                result = Regex.IsMatch(Convert.ToString(expression, CultureInfo.InvariantCulture) ?? string.Empty, @"^[0-9]+(\.[0-9]+)?$", RegexOptions.None, TimeSpan.FromSeconds(1));
            }
            return result;
        }

        /// <summary>
        /// 判断给定的字符串数组(strNumber)中的数据是不是都为数值型
        /// </summary>
        /// <param name="numbers">要确认的字符串数组</param>
        /// <returns>是则返加true 不是则返回 false</returns>
        public static bool IsNumericArray(string[] numbers)
        {
            if (numbers == null || numbers.Length < 1)
            {
                return false;
            }
            foreach (var id in numbers)
            {
                if (!IsNumeric(id))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 是不是时间类型数据
        /// </summary>
        /// <param name="expression">表达式</param>
        /// <returns></returns>
        public static bool IsDateTime(string expression)
        {
            var result = false;
            if (!string.IsNullOrWhiteSpace(expression))
            {
                expression = expression.Trim();
                result = DateTimeRegex.IsMatch(expression);

                //加强判断 Troy.Cui 2016-07-02
                if (!result)
                {
                    result = DateTime.TryParse(expression, CultureInfo.InvariantCulture, DateTimeStyles.None, out _) || DateTime.TryParse(expression, out _);
                }
            }
            return result;
        }

        /// <summary>
        /// 检查邮件是否何法 add by wxg 20090531
        /// </summary>
        /// <param name="email"></param>
        /// <returns></returns>
        public static bool IsEmail(string email)
        {
            var result = false;
            if (!string.IsNullOrWhiteSpace(email))
            {
                email = email.Trim();
                // R9-15：修复 TLD 长度上限 [a-zA-Z]{2,4} 误拒长 TLD（.travel/.engineering/.management 等）
                // 及国际化域名（IDN，如 .中国）；放宽 TLD 为 [\p{L}]{2,} 并允许域名标签/TLD 含 Unicode 字母
                const string regexString =
                    @"^([\p{L}0-9_\-\.]+)@((\[[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.)|(([\p{L}0-9\-]+\.)+))([\p{L}]{2,}|[0-9]{1,3})(\]?)$";
                // const string regexString =
                //    @"^\\w+((-\\w+)|(\\.\\w+))*\\@[A-Za-z0-9]+((\\.|-)[A-Za-z0-9]+)*\\.[A-Za-z0-9]+$";
                result = EmailRegex.IsMatch(email);
            }
            return result;
        }
        /// <summary>
        /// 检查邮件
        /// </summary>
        /// <param name="email"></param>
        /// <returns></returns>
        public static bool CheckEmail(string email)
        {
            // 修复 R9-3：null 不是合法邮箱，返回 false，避免 email.Trim() 抛 NRE
            if (email == null)
            {
                return false;
            }
            var result = true;
            if (email.Trim().Length == 0)
            {
                // 先按可以为空
                result = true;
            }
            else
            {
                if (!EmailLooseRegex.IsMatch(email))
                {
                    result = false;
                }
            }
            return result;
        }

        /// <summary>
        /// 检手机号码是否何法
        /// </summary>
        /// <param name="mobile">手机号码</param>
        /// <returns>格式正确</returns>
        public static bool IsMobile(string mobile)
        {
            var result = false;

            // 2015-12-12 吉日嘎拉 手机号码是空的，认为不准确就可以了
            if (!mobile.IsNullOrEmpty())
            {
                mobile = mobile.Trim();
                //const string regexString = @"^(1(([34578][0-9])|(47)|[8][01236789]))\d{8}$";
                //根据最新号码段更新 https://www.qqzeng.com/article/phone.html 2021.07.22
                //const string regexString = @"^1([38][0-9]|4[579]|5[0-3,5-9]|6[6]|7[0135678]|9[89])\d{8}$";
                const string regexString = @"^1(3[0-9]|4[56789]|5[0-35-9]|6[2567]|7[012345678]|8[0123456789]|9[1389])\d{8}$";
                result = MobileRegex.IsMatch(mobile);
            }

            return result;
        }

        /// <summary>
        /// 是否身份证号码（15位/18位，18位含 GB 11643-1999 校验码验证）
        /// </summary>
        /// <param name="idCard">身份证号码</param>
        /// <returns>格式正确</returns>
        public static bool IsIdCard(string idCard)
        {
            if (idCard.IsNullOrEmpty())
            {
                return false;
            }
            idCard = idCard.Trim();

            // 15位身份证（旧版）：6位地区码 + 6位出生日期YYMMDD + 3位顺序码
            if (idCard.Length == 15)
            {
                if (!Regex.IsMatch(idCard, @"^\d{15}$", RegexOptions.None, TimeSpan.FromSeconds(1)))
                {
                    return false;
                }
                // 出生日期（第7-12位），15位身份证默认补足为 19xx 年（即 20 世纪）
                if (!DateTime.TryParseExact("19" + idCard.Substring(6, 6), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                {
                    return false;
                }
                return true;
            }

            // 18位身份证（新版）：6位地区码 + 8位出生日期YYYYMMDD + 3位顺序码 + 1位校验码
            if (idCard.Length == 18)
            {
                if (!Regex.IsMatch(idCard, @"^\d{17}[\dXx]$", RegexOptions.None, TimeSpan.FromSeconds(1)))
                {
                    return false;
                }
                // 出生日期（第7-14位）
                if (!DateTime.TryParseExact(idCard.Substring(6, 8), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                {
                    return false;
                }
                // 校验码验证（GB 11643-1999）
                var weights = new[] { 7, 9, 10, 5, 8, 4, 2, 1, 6, 3, 7, 9, 10, 5, 8, 4, 2 };
                const string checkChars = "10X98765432";
                var sum = 0;
                for (var i = 0; i < 17; i++)
                {
                    sum += (idCard[i] - '0') * weights[i];
                }
                var checkChar = checkChars[sum % 11];
                return char.ToUpperInvariant(idCard[17]) == checkChar;
            }

            return false;
            // const string regexString = @"[\d]{6}(19|20)*[\d]{2}((0[1-9])|(11|12))*[\d]{2}((0[1-9])|^2[\d]{1}([0-9])|(30|31))*[\d]{3}[xX]|[\d]{4}";
            // const string regexString = @"^(^[1-9]\d{7}((0\d)|(1[0-2]))(([0|1|2]\d)|3[0-1])\d{3}$)|(^[1-9]\d{5}[1-9]\d{3}((0\d)|(1[0-2]))(([0|1|2]\d)|3[0-1])((\d{4})|\d{3}[Xx])$)$";
            // var regex = new Regex(regexString);
            // return regex.IsMatch(idCard);
        }

        /// <summary>
        /// 是否英文或者数字
        /// </summary>
        /// <param name="userName">文字或者数字</param>
        /// <returns></returns>
        public static bool IsUserName(string userName)
        {
            if (userName.IsNullOrEmpty())
            {
                userName = string.Empty;
            }
            const string regexString = @"^[0-9a-zA-Z._@]{3,30}$";
            return UserNameRegex.IsMatch(userName);
        }

        /// <summary>
        /// 是否英文或者数字
        /// </summary>
        /// <param name="letterOrIsDigit">文字或者数字</param>
        /// <returns></returns>
        public static bool IsLetterOrIsDigit(string letterOrIsDigit)
        {
            if (letterOrIsDigit.IsNullOrEmpty())
            {
                letterOrIsDigit = string.Empty;
            }
            const string regexString = @"^[0-9a-zA-Z]{3,30}$";
            return LetterOrIsDigitRegex.IsMatch(letterOrIsDigit);
        }

        /// <summary>
        /// 是否电话号码
        /// </summary>
        /// <param name="telephone">电话号码</param>
        /// <returns></returns>
        public static bool IsTelephone(string telephone)
        {
            // 修复 R18：原实现 result 初值为 true，null/空串直接返回 true（空值被当成合法电话）；
            // 且纯 "-" 也通过。与其他校验方法一致：空值返回 false，且至少要有一位数字。
            if (telephone.IsNullOrEmpty())
            {
                return false;
            }
            var result = true;
            var hasDigit = false;
            foreach (var t in telephone)
            {
                //修正：char.Equals(string) 恒为 false，需改为字符直接比较
                if (t == '-')
                {
                    continue;
                }
                if (t >= '0' && t <= '9')
                {
                    hasDigit = true;
                    continue;
                }
                result = false;
                break;
            }
            return result && hasDigit;
        }

        /// <summary>
        /// 是否汉子姓名
        /// </summary>
        /// <param name="realName">姓名</param>
        /// <returns></returns>
        public static bool IsChineseCharacters(string realName)
        {
            if (realName.IsNullOrEmpty())
            {
                return false;
            }
            realName = realName.Trim();
            const string regexString = @"[\u4e00-\u9fa5]{2,}";
            return RealNameRegex.IsMatch(realName);
        }

        /// <summary>
        /// 文件夹名检查
        /// </summary>
        /// <param name="folderName">文件夹名</param>
        /// <returns>检查通过</returns>
        public static bool CheckFolderName(string folderName)
        {
            var result = true;
            if (string.IsNullOrWhiteSpace(folderName))
            {
                return false;
            }
            if (folderName.Trim().Length == 0)
            {
                result = false;
            }
            else
            {
                if ((folderName.IndexOfAny(Path.GetInvalidPathChars()) >= 0) || (folderName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
                {
                    result = false;
                }
            }
            return result;
        }

        /// <summary>
        /// 密码强度检查
        /// </summary>
        /// <param name="password">密码</param>
        /// <param name="userName"></param>
        /// <returns>检查通过</returns>
        public static bool CheckPasswordStrength(string password, string userName = null)
        {
            // 修复 R18：原实现空密码直接返回 true（result 初值 true，if 块被跳过），
            // 与 Validation.CheckPasswordStrength 的空值语义相反；空值应视为不通过。
            if (password.IsNullOrEmpty())
            {
                return false;
            }
            var result = true;
            var isDigit = false;
            var isLetter = false;
            foreach (var t in password)
            {
                if (!isDigit)
                {
                    isDigit = char.IsDigit(t);
                }

                if (!isLetter)
                {
                    isLetter = char.IsLetter(t);
                }
            }

            //修复：原代码中“包含123”的判断会被下面的赋值覆盖（死代码），需要合并进最终结果
            result = isDigit && isLetter && password.IndexOf("123", StringComparison.OrdinalIgnoreCase) < 0;
            // 密码至少为8位，为数字加字母
            if (password.Length < 8)
            {
                result = false;
            }

            return result;
        }

        /// <summary>
        /// 文件名检查
        /// </summary>
        /// <param name="fileName"></param>
        /// <returns>检查通过</returns>
        public static bool CheckFileName(string fileName)
        {
            var result = true;
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return false;
            }

            if (fileName.Trim().Length == 0)
            {
                result = false;
            }
            else
            {
                if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                {
                    result = false;
                }
            }

            return result;
        }

        /// <summary>
        /// 验证QQ格式
        /// </summary>
        /// <param name="qq">QQ</param>
        /// <returns>成功与否</returns>
        public static bool IsQq(string qq)
        {
            // 修复 R9-3：null 直接返回 false，避免 Regex.IsMatch(null) 抛 ArgumentNullException
            if (qq == null)
            {
                return false;
            }
            // 最多10位
            var format = @"^[1-9]*[1-9][0-9]*$";
            return Regex.IsMatch(qq, format, RegexOptions.None, TimeSpan.FromSeconds(1));
        }

        #region UPC-A
        /// <summary>
        /// 是否为UPC-A编码
        /// </summary>
        /// <param name="code">UPC-A code</param>
        /// <returns></returns>
        public static bool IsUPCA(string code)
        {
            var result = false;
            if (!code.IsNullOrEmpty())
            {
                var isDigitsOnly = IsDigitsOnly(code);
                //UPC-A 编码固定为12位数字（11位数据 + 1位校验码）
                //修正：12位时校验码应取最后一位数字（code[11] - '0'），
                //原实现直接取 char 的 ASCII 值导致合法编码永远校验失败；
                //同时移除了“11位自动补校验码后必然通过”的无意义逻辑。
                if (isDigitsOnly && code.Length == 12)
                {
                    var checkDigit = code[11] - '0';
                    result = checkDigit == CalculateUPCACheckDigit(code);
                }
            }
            return result;
        }

        /// <summary>
        /// Calculate UPCA Check Digit
        /// </summary>
        /// <param name="code">This should exclude the check digit</param>
        /// <returns></returns>
        private static int CalculateUPCACheckDigit(string code)
        {
            //5 - step algorithm for check digit calculation:
            //Let's assume that we are using the fictitious code 05432122345.
            //Add all of the digits in the odd positions(digits in position 1, 3, 5, 7, 9, and 11)
            //0 + 4 + 2 + 2 + 3 + 5 = 16
            //Multiply by 3.
            //16 * 3 = 48
            //Add all of the digits in even positions(digits in position 2, 4, 6, 8 and 10).
            //5 + 3 + 1 + 2 + 4 = 15
            //Sum the results of steps 3 and 2.
            //48 + 15 = 63
            //Determine what number needs to be added to the result of step 4 in order to create a multiple of 10.
            //63 + 7 = 70
            //The check digit therefore equals 7.
            var check = 0;
            var sum = 0;
            if (code.Length >= 11)
            {
                code = code.Cut(11);
                for (var i = 0; i < code.Length; i++)
                {
                    if (i % 2 == 0)
                    {
                        sum += code.Substring(code.Length - 1 - i, 1).ToInt() * 3;
                    }
                    else
                    {
                        sum += code.Substring(code.Length - 1 - i, 1).ToInt();
                    }

                }
                check = (10 - (sum % 10)) % 10;
            }
            return check;
        }

        private static bool IsDigitsOnly(string str)
        {
            foreach (var c in str)
            {
                if (c < '0' || c > '9')
                    return false;
            }

            return true;
        }
        #endregion

        #region VIN

        /// <summary>
        /// 是否为合法的VIN
        /// </summary>
        /// <param name="vin"></param>
        /// <returns></returns>
        public static bool IsVIN(string vin)
        {
            var result = false;
            //修复：空值直接返回，避免 vin.ToUpper() 抛 NullReferenceException
            if (vin.IsNullOrEmpty())
            {
                return result;
            }
            var upperVin = vin.ToUpperInvariant();
            //排除字母I、O、Q
            if (vin.Length == 17 && !(upperVin.IndexOf("I", StringComparison.OrdinalIgnoreCase) >= 0 || upperVin.IndexOf("O", StringComparison.OrdinalIgnoreCase) >= 0 || upperVin.IndexOf("Q", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                // VIN码从第1位到第17位的“加权值”：
                var vinMapWeighting = new Dictionary<int, int>
                    {
                        { 1, 8 },
                        { 2, 7 },
                        { 3, 6 },
                        { 4, 5 },
                        { 5, 4 },
                        { 6, 3 },
                        { 7, 2 },
                        { 8, 10 },
                        { 9, 0 },
                        { 10, 9 },
                        { 11, 8 },
                        { 12, 7 },
                        { 13, 6 },
                        { 14, 5 },
                        { 15, 4 },
                        { 16, 3 },
                        { 17, 2 }
                    };
                // VIN码各位数字的“对应值”
                var vinMapValue = new Dictionary<string, int>
                    {
                        { "0", 0 },
                        { "1", 1 },
                        { "2", 2 },
                        { "3", 3 },
                        { "4", 4 },
                        { "5", 5 },
                        { "6", 6 },
                        { "7", 7 },
                        { "8", 8 },
                        { "9", 9 },
                        { "A", 1 },
                        { "B", 2 },
                        { "C", 3 },
                        { "D", 4 },
                        { "E", 5 },
                        { "F", 6 },
                        { "G", 7 },
                        { "H", 8 },
                        //{ "I", 9 },
                        { "J", 1 },
                        { "K", 2 },
                        { "L", 3 },
                        { "M", 4 },
                        { "N", 5 },
                        //{ "O", 6 },
                        { "P", 7 },
                        //{ "Q", 8 },
                        { "R", 9 },
                        { "S", 2 },
                        { "T", 3 },
                        { "U", 4 },
                        { "V", 5 },
                        { "W", 6 },
                        { "X", 7 },
                        { "Y", 8 },
                        { "Z", 9 }
                    };

                var len = upperVin.Length;
                var vinArr = new string[len];
                for (var i = 0; i < len; i++)
                {
                    vinArr[i] = upperVin.Substring(i, 1);
                }
                var amount = 0;
                for (var i = 0; i < vinArr.Length; i++)
                {
                    //VIN码从从第一位开始，码数字的对应值×该位的加权值，计算全部17位的乘积值相加
                    // 修复 R16：ToUpper 改 ToUpperInvariant，避免 tr-TR 区域性差异
                    if (vinMapValue.ContainsKey(vinArr[i].ToUpperInvariant()))
                        amount += vinMapValue[vinArr[i].ToUpperInvariant()] * vinMapWeighting[i + 1];
                }
                //乘积值相加除以11、若余数为10，即为字母Ｘ
                if (amount % 11 == 10)
                {
                    if (vinArr[8].ToUpperInvariant() == "X")
                    {
                        result = true;
                    }

                }
                else
                {
                    //VIN码从从第一位开始，码数字的对应值×该位的加权值，计算全部17位的乘积值相加除以11，所得的余数，即为第九位校验值
                    if (vinMapValue.ContainsKey(vinArr[8].ToUpperInvariant()))
                    {
                        if (amount % 11 == vinMapValue[vinArr[8].ToUpperInvariant()])
                        {
                            result = true;
                        }
                    }
                }

            }
            return result;
        }

        #endregion

        #region IsPlateNumber
        /// <summary>
        /// 是否为车牌号
        /// </summary>
        /// <param name="plateNumber">车牌号</param>
        /// <returns></returns>
        public static bool IsPlateNumber(string plateNumber)
        {
            var result = false;
            if (!plateNumber.IsNullOrEmpty() && plateNumber.Length == 7)
            {
                const string pattern = @"^[京津沪渝冀豫云辽黑湘皖鲁新苏浙赣鄂桂甘晋蒙陕吉闽贵粤青藏川宁琼使领A-Z]{1}[A-Z]{1}[A-Z0-9]{4}[A-Z0-9挂学警港澳]{1}$";
                result = Regex.IsMatch(plateNumber, pattern, RegexOptions.None, TimeSpan.FromSeconds(1));
            }
            return result;
        }

        #endregion

    }
}
