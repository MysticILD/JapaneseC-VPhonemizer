using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using OpenUtau.Api;
using OpenUtau.Core.Ustx;

namespace JapaneseC_VPhonemizer
{
    [Phonemizer("Japanese C+V Phonemizer", "JA C+V", author: "MysticILD", language: "JA")]
    public class JapaneseCVPhonemizer : Phonemizer
    {
        private USinger singer;

        private static readonly HashSet<string> Vowels = new HashSet<string>() { "a", "i", "u", "e", "o", "nn" };

        private static readonly Dictionary<string, string> KanaToRomaji = new Dictionary<string, string>();

        static JapaneseCVPhonemizer()
        {
            InitializeKanaMap();
        }

        public override void SetSinger(USinger singer) => this.singer = singer;

        public override Result Process(Note[] notes, Note? prev, Note? next, Note? prevNeighbour, Note? nextNeighbour, Note[] prevs)
        {
            var note = notes[0];

            var currentLyric = !string.IsNullOrEmpty(note.phoneticHint) ? note.phoneticHint : note.lyric;
            currentLyric = currentLyric?.Normalize() ?? string.Empty;

            if (string.IsNullOrEmpty(currentLyric)) return new Result { phonemes = new Phoneme[0] };

            if (currentLyric == "R") currentLyric = "h";
            else if (currentLyric.EndsWith("R")) currentLyric = currentLyric.Replace("R", "h");

            string processedLyric = ConvertKanaToRomaji(currentLyric);

            if (!Regex.IsMatch(processedLyric, @"^[a-zA-Z]+$"))
            {
                return MakeSimpleResult(currentLyric);
            }

            var normalized = processedLyric.ToLowerInvariant();

            var elems = ToUnicodeElements(normalized).ToList();
            if (elems.Count == 0) return MakeSimpleResult(normalized);

            if (elems.Count == 1 && elems[0] == "n") elems[0] = "nn";
            else if (elems.Count >= 1 && elems[^1] == "n") elems[^1] = "nn";

            if (elems.Count == 1 && elems[0] == "nn")
            {
                return new Result { phonemes = new[] { new Phoneme { phoneme = "nn", position = 0 } } };
            }

            string vowel = elems.Last();
            int vowelIndex = elems.Count - 1;
            bool vowelFound = false;

            for (int i = elems.Count - 1; i >= 0; --i)
            {
                if (Vowels.Contains(elems[i]))
                {
                    vowel = elems[i];
                    vowelIndex = i;
                    vowelFound = true;
                    break;
                }
            }

            if (!vowelFound) return MakeSimpleResult(normalized);

            string consonant = string.Concat(elems.Take(vowelIndex));
            var phonemeList = new List<Phoneme>();

            if (!string.IsNullOrEmpty(consonant) && vowel == "i")
            {
                if (TryGetMappedOto(consonant + "y", note, out var kyOto))
                {
                    phonemeList.Add(new Phoneme { phoneme = kyOto.Alias, position = 0 });
                    if (TryGetMappedOto("i", note, out var iOto)) phonemeList.Add(new Phoneme { phoneme = iOto.Alias, position = 0 });
                    else phonemeList.Add(new Phoneme { phoneme = "i", position = 0 });
                    return new Result { phonemes = phonemeList.ToArray() };
                }

                if (TryGetMappedOto(consonant, note, out var cOto)) phonemeList.Add(new Phoneme { phoneme = cOto.Alias, position = 0 });
                else phonemeList.Add(new Phoneme { phoneme = consonant, position = 0 });

                if (TryGetMappedOto("i", note, out var iOto2)) phonemeList.Add(new Phoneme { phoneme = iOto2.Alias, position = 0 });
                else phonemeList.Add(new Phoneme { phoneme = "i", position = 0 });

                return new Result { phonemes = phonemeList.ToArray() };
            }

            if (!string.IsNullOrEmpty(consonant) && consonant.EndsWith("y") && !string.IsNullOrEmpty(vowel))
            {
                string ky = consonant;
                string baseC = consonant.Substring(0, consonant.Length - 1);

                if (TryGetMappedOto(ky, note, out var kyOto2))
                {
                    if (TryGetMappedOto("y", note, out var yOto))
                    {
                        phonemeList.Add(new Phoneme { phoneme = kyOto2.Alias, position = 0 });
                        phonemeList.Add(new Phoneme { phoneme = yOto.Alias, position = 0 });
                        if (TryGetMappedOto(vowel, note, out var vOto1)) phonemeList.Add(new Phoneme { phoneme = vOto1.Alias, position = 0 });
                        else phonemeList.Add(new Phoneme { phoneme = vowel, position = 0 });
                        return new Result { phonemes = phonemeList.ToArray() };
                    }

                    if (TryGetMappedOto("i", note, out var iOto3))
                    {
                        phonemeList.Add(new Phoneme { phoneme = kyOto2.Alias, position = 0 });
                        phonemeList.Add(new Phoneme { phoneme = iOto3.Alias, position = 0 });
                        if (TryGetMappedOto(vowel, note, out var vOto2)) phonemeList.Add(new Phoneme { phoneme = vOto2.Alias, position = 0 });
                        else phonemeList.Add(new Phoneme { phoneme = vowel, position = 0 });
                        return new Result { phonemes = phonemeList.ToArray() };
                    }

                    phonemeList.Add(new Phoneme { phoneme = kyOto2.Alias, position = 0 });
                    if (TryGetMappedOto(vowel, note, out var vOto3)) phonemeList.Add(new Phoneme { phoneme = vOto3.Alias, position = 0 });
                    else phonemeList.Add(new Phoneme { phoneme = vowel, position = 0 });
                    return new Result { phonemes = phonemeList.ToArray() };
                }

                if (!string.IsNullOrEmpty(baseC) && TryGetMappedOto(baseC, note, out var baseCOto))
                {
                    if (TryGetMappedOto("y", note, out var yOto2))
                    {
                        phonemeList.Add(new Phoneme { phoneme = baseCOto.Alias, position = 0 });
                        phonemeList.Add(new Phoneme { phoneme = yOto2.Alias, position = 0 });
                        if (TryGetMappedOto(vowel, note, out var vOto4)) phonemeList.Add(new Phoneme { phoneme = vOto4.Alias, position = 0 });
                        else phonemeList.Add(new Phoneme { phoneme = vowel, position = 0 });
                        return new Result { phonemes = phonemeList.ToArray() };
                    }

                    if (TryGetMappedOto("i", note, out var iOto4))
                    {
                        phonemeList.Add(new Phoneme { phoneme = baseCOto.Alias, position = 0 });
                        phonemeList.Add(new Phoneme { phoneme = iOto4.Alias, position = 0 });
                        if (TryGetMappedOto(vowel, note, out var vOto5)) phonemeList.Add(new Phoneme { phoneme = vOto5.Alias, position = 0 });
                        else phonemeList.Add(new Phoneme { phoneme = vowel, position = 0 });
                        return new Result { phonemes = phonemeList.ToArray() };
                    }

                    phonemeList.Add(new Phoneme { phoneme = baseCOto.Alias, position = 0 });
                    if (TryGetMappedOto(vowel, note, out var vOto6)) phonemeList.Add(new Phoneme { phoneme = vOto6.Alias, position = 0 });
                    else phonemeList.Add(new Phoneme { phoneme = vowel, position = 0 });
                    return new Result { phonemes = phonemeList.ToArray() };
                }

                foreach (var ch in consonant.Select(c => c.ToString()))
                {
                    if (TryGetMappedOto(ch, note, out var chOto)) phonemeList.Add(new Phoneme { phoneme = chOto.Alias, position = 0 });
                    else phonemeList.Add(new Phoneme { phoneme = ch, position = 0 });
                }
                if (TryGetMappedOto(vowel, note, out var lastVoto)) phonemeList.Add(new Phoneme { phoneme = lastVoto.Alias, position = 0 });
                else phonemeList.Add(new Phoneme { phoneme = vowel, position = 0 });
                return new Result { phonemes = phonemeList.ToArray() };
            }

            if (!string.IsNullOrEmpty(consonant))
            {
                if (TryGetMappedOto(consonant, note, out var cOto2)) phonemeList.Add(new Phoneme { phoneme = cOto2.Alias, position = 0 });
                else
                {
                    foreach (var ch in consonant.Select(c => c.ToString()))
                    {
                        if (TryGetMappedOto(ch, note, out var chOto2)) phonemeList.Add(new Phoneme { phoneme = chOto2.Alias, position = 0 });
                        else phonemeList.Add(new Phoneme { phoneme = ch, position = 0 });
                    }
                }
            }

            if (!string.IsNullOrEmpty(vowel))
            {
                if (TryGetMappedOto(vowel, note, out var vOtoFinal)) phonemeList.Add(new Phoneme { phoneme = vOtoFinal.Alias, position = 0 });
                else phonemeList.Add(new Phoneme { phoneme = vowel, position = 0 });
            }

            if (phonemeList.Count == 0) return MakeSimpleResult(string.Concat(elems));
            return new Result { phonemes = phonemeList.ToArray() };
        }

        private bool TryGetMappedOto(string alias, Note note, out UOto oto)
        {
            oto = default;
            if (string.IsNullOrEmpty(alias) || singer == null) return false;
            var attr = note.phonemeAttributes?.FirstOrDefault(a => a.index == 0) ?? default;
            string color = attr.voiceColor ?? string.Empty;

            if (singer.TryGetMappedOto(alias + attr.alternate, note.tone + attr.toneShift, color, out var otoAlt))
            {
                oto = otoAlt;
                return true;
            }
            if (singer.TryGetMappedOto(alias, note.tone + attr.toneShift, color, out var otoBase))
            {
                oto = otoBase;
                return true;
            }
            return false;
        }

        private string ConvertKanaToRomaji(string lyric)
        {
            if (Regex.IsMatch(lyric, @"^[\u0000-\u007F]+$")) return lyric;

            string processed = lyric;

            foreach (var key in KanaToRomaji.Keys)
            {
                if (processed.Contains(key))
                {
                    processed = processed.Replace(key, KanaToRomaji[key]);
                }
            }
            return processed;
        }

        private static void InitializeKanaMap()
        {
            KanaToRomaji["あ"] = "a"; KanaToRomaji["い"] = "i"; KanaToRomaji["う"] = "u"; KanaToRomaji["え"] = "e"; KanaToRomaji["お"] = "o";
            KanaToRomaji["ア"] = "a"; KanaToRomaji["イ"] = "i"; KanaToRomaji["ウ"] = "u"; KanaToRomaji["エ"] = "e"; KanaToRomaji["オ"] = "o";
            KanaToRomaji["ん"] = "nn"; KanaToRomaji["ン"] = "nn";

            KanaToRomaji["か"] = "ka"; KanaToRomaji["き"] = "ki"; KanaToRomaji["く"] = "ku"; KanaToRomaji["け"] = "ke"; KanaToRomaji["こ"] = "ko";
            KanaToRomaji["カ"] = "ka"; KanaToRomaji["キ"] = "ki"; KanaToRomaji["ク"] = "ku"; KanaToRomaji["ケ"] = "ke"; KanaToRomaji["コ"] = "ko";

            KanaToRomaji["さ"] = "sa"; KanaToRomaji["し"] = "shi"; KanaToRomaji["す"] = "su"; KanaToRomaji["せ"] = "se"; KanaToRomaji["そ"] = "so";
            KanaToRomaji["サ"] = "sa"; KanaToRomaji["シ"] = "shi"; KanaToRomaji["ス"] = "su"; KanaToRomaji["セ"] = "se"; KanaToRomaji["ソ"] = "so";

            KanaToRomaji["た"] = "ta"; KanaToRomaji["ち"] = "chi"; KanaToRomaji["つ"] = "tsu"; KanaToRomaji["て"] = "te"; KanaToRomaji["と"] = "to";
            KanaToRomaji["タ"] = "ta"; KanaToRomaji["チ"] = "chi"; KanaToRomaji["ツ"] = "tsu"; KanaToRomaji["テ"] = "te"; KanaToRomaji["ト"] = "to";

            KanaToRomaji["な"] = "na"; KanaToRomaji["に"] = "ni"; KanaToRomaji["ぬ"] = "nu"; KanaToRomaji["ね"] = "ne"; KanaToRomaji["の"] = "no";
            KanaToRomaji["ナ"] = "na"; KanaToRomaji["ニ"] = "ni"; KanaToRomaji["ヌ"] = "nu"; KanaToRomaji["ネ"] = "ne"; KanaToRomaji["ノ"] = "no";

            KanaToRomaji["は"] = "ha"; KanaToRomaji["ひ"] = "hi"; KanaToRomaji["ふ"] = "fu"; KanaToRomaji["へ"] = "he"; KanaToRomaji["ほ"] = "ho";
            KanaToRomaji["ハ"] = "ha"; KanaToRomaji["ヒ"] = "hi"; KanaToRomaji["フ"] = "fu"; KanaToRomaji["ヘ"] = "he"; KanaToRomaji["ホ"] = "ho";

            KanaToRomaji["ま"] = "ma"; KanaToRomaji["み"] = "mi"; KanaToRomaji["む"] = "mu"; KanaToRomaji["め"] = "me"; KanaToRomaji["も"] = "mo";
            KanaToRomaji["マ"] = "ma"; KanaToRomaji["ミ"] = "mi"; KanaToRomaji["ム"] = "mu"; KanaToRomaji["メ"] = "me"; KanaToRomaji["モ"] = "mo";

            KanaToRomaji["や"] = "ya"; KanaToRomaji["ゆ"] = "yu"; KanaToRomaji["よ"] = "yo";
            KanaToRomaji["ヤ"] = "ya"; KanaToRomaji["ユ"] = "yu"; KanaToRomaji["ヨ"] = "yo";

            KanaToRomaji["ら"] = "ra"; KanaToRomaji["り"] = "ri"; KanaToRomaji["る"] = "ru"; KanaToRomaji["れ"] = "re"; KanaToRomaji["ろ"] = "ro";
            KanaToRomaji["ラ"] = "ra"; KanaToRomaji["リ"] = "ri"; KanaToRomaji["ル"] = "ru"; KanaToRomaji["レ"] = "re"; KanaToRomaji["ロ"] = "ro";

            KanaToRomaji["わ"] = "wa"; KanaToRomaji["を"] = "o";
            KanaToRomaji["ワ"] = "wa"; KanaToRomaji["ヲ"] = "o";

            KanaToRomaji["が"] = "ga"; KanaToRomaji["ぎ"] = "gi"; KanaToRomaji["ぐ"] = "gu"; KanaToRomaji["げ"] = "ge"; KanaToRomaji["ご"] = "go";
            KanaToRomaji["ガ"] = "ga"; KanaToRomaji["ギ"] = "gi"; KanaToRomaji["グ"] = "gu"; KanaToRomaji["ゲ"] = "ge"; KanaToRomaji["ゴ"] = "go";

            KanaToRomaji["ざ"] = "za"; KanaToRomaji["じ"] = "ji"; KanaToRomaji["ず"] = "zu"; KanaToRomaji["ぜ"] = "ze"; KanaToRomaji["ぞ"] = "zo";
            KanaToRomaji["ザ"] = "za"; KanaToRomaji["ジ"] = "ji"; KanaToRomaji["ズ"] = "zu"; KanaToRomaji["ゼ"] = "ze"; KanaToRomaji["ゾ"] = "zo";

            KanaToRomaji["だ"] = "da"; KanaToRomaji["ぢ"] = "ji"; KanaToRomaji["づ"] = "zu"; KanaToRomaji["で"] = "de"; KanaToRomaji["ど"] = "do";
            KanaToRomaji["ダ"] = "da"; KanaToRomaji["ヂ"] = "ji"; KanaToRomaji["ヅ"] = "zu"; KanaToRomaji["デ"] = "de"; KanaToRomaji["ド"] = "do";

            KanaToRomaji["ば"] = "ba"; KanaToRomaji["び"] = "bi"; KanaToRomaji["ぶ"] = "bu"; KanaToRomaji["べ"] = "be"; KanaToRomaji["ぼ"] = "bo";
            KanaToRomaji["バ"] = "ba"; KanaToRomaji["ビ"] = "bi"; KanaToRomaji["ブ"] = "bu"; KanaToRomaji["ベ"] = "be"; KanaToRomaji["ボ"] = "bo";

            KanaToRomaji["ぱ"] = "pa"; KanaToRomaji["ぴ"] = "pi"; KanaToRomaji["ぷ"] = "pu"; KanaToRomaji["ぺ"] = "pe"; KanaToRomaji["ぽ"] = "po";
            KanaToRomaji["パ"] = "pa"; KanaToRomaji["ピ"] = "pi"; KanaToRomaji["プ"] = "pu"; KanaToRomaji["ペ"] = "pe"; KanaToRomaji["ポ"] = "po";

            var yoon = new Dictionary<string, string>
            {
                {"きゃ", "kya"}, {"きゅ", "kyu"}, {"きょ", "kyo"},
                {"しゃ", "sha"}, {"しゅ", "shu"}, {"しょ", "sho"},
                {"ちゃ", "cha"}, {"ちゅ", "chu"}, {"ちょ", "cho"},
                {"にゃ", "nya"}, {"にゅ", "nyu"}, {"にょ", "nyo"},
                {"ひゃ", "hya"}, {"ひゅ", "hyu"}, {"ひょ", "hyo"},
                {"みゃ", "mya"}, {"みゅ", "myu"}, {"みょ", "myo"},
                {"りゃ", "rya"}, {"りゅ", "ryu"}, {"りょ", "ryo"},
                {"ぎゃ", "gya"}, {"ぎゅ", "gyu"}, {"ぎょ", "gyo"},
                {"じゃ", "ja"},  {"じゅ", "ju"},  {"じょ", "jo"},
                {"びゃ", "bya"}, {"びゅ", "byu"}, {"びょ", "byo"},
                {"ぴゃ", "pya"}, {"ぴゅ", "pyu"}, {"ぴょ", "pyo"},
                {"キャ", "kya"}, {"キュ", "kyu"}, {"キョ", "kyo"},
                {"シャ", "sha"}, {"シュ", "shu"}, {"ショ", "sho"},
                {"チャ", "cha"}, {"チュ", "chu"}, {"チョ", "cho"},
                {"ニャ", "nya"}, {"ニュ", "nyu"}, {"ニョ", "nyo"},
                {"ヒャ", "hya"}, {"ヒュ", "hyu"}, {"ヒョ", "hyo"},
                {"ミャ", "mya"}, {"ミュ", "myu"}, {"ミョ", "myo"},
                {"リャ", "rya"}, {"リュ", "ryu"}, {"リョ", "ryo"},
                {"ギャ", "gya"}, {"ギュ", "gyu"}, {"ギョ", "gyo"},
                {"ジャ", "ja"},  {"ジュ", "ju"},  {"ジョ", "jo"},
                {"ビャ", "bya"}, {"ビュ", "byu"}, {"ビョ", "byo"},
                {"ピャ", "pya"}, {"ピュ", "pyu"}, {"ピョ", "pyo"},
            };
            foreach (var kv in yoon) KanaToRomaji[kv.Key] = kv.Value;

            KanaToRomaji["っ"] = "t";
            KanaToRomaji["ッ"] = "t";
        }
    }
}
