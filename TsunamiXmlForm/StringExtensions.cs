namespace TsunamiXmlForm
{
    internal static class StringExtensions
    {
        /// <summary>
        /// この文字列のコピーを半角文字に変換して返します。
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static string ToHankaku(this string str)
        {
            if (string.IsNullOrEmpty(str))
            {
                return str;
            }

            var charArray = str.ToCharArray();
            for (var i = 0; i < charArray.Length; i++)
            {
                var ch = charArray[i];
                if ('０' <= ch && ch <= '９')
                {
                    charArray[i] = (char)(ch - 0xFEE0);
                }
                else if ('Ａ' <= ch && ch <= 'Ｚ')
                {
                    charArray[i] = (char)(ch - 0xFEE0);
                }
                else if ('ａ' <= ch && ch <= 'ｚ')
                {
                    charArray[i] = (char)(ch - 0xFEE0);
                }
                else
                {
                    switch (ch)
                    {
                        case '　':
                            charArray[i] = ' ';
                            continue;
                        case '．':
                            charArray[i] = '.';
                            continue;
                    }
                }
            }

            return new string(charArray);
        }
    }
}
