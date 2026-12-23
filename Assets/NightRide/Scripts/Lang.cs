using System;
using System.Collections.Generic;

namespace NightRide
{
    /// <summary>한국어 원문을 열쇠로 쓰는 번역표. Unity에 의존하지 않는다.</summary>
    public static class Lang
    {
        static readonly Dictionary<string, string> table = new Dictionary<string, string>();

        /// <summary>번역 파일의 내용을 읽어 쓴다. null이면 한국어 원문을 그대로 쓴다.</summary>
        public static void Use(string file)
        {
            table.Clear();
            if (file == null) return;
            string source = null;
            foreach (string raw in file.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line == "" || line[0] == '#' || line[0] == '@') continue;
                if (line.StartsWith("= ", StringComparison.Ordinal)) table[source] = line.Substring(2);
                else source = line;
            }
        }

        /// <summary>파일 첫 줄 "@ English"에 적힌 언어 이름.</summary>
        public static string NameOf(string file) => file.Substring(0, file.IndexOf('\n')).Trim('@', ' ', '\r', '\uFEFF');

        /// <summary>지금 언어로 바꾼다. 번역이 없으면 원문을 돌려준다.</summary>
        public static string T(string korean) => table.TryGetValue(korean, out string text) ? text : korean;

        public static string T(string korean, params object[] args) => string.Format(T(korean), args);
    }
}
