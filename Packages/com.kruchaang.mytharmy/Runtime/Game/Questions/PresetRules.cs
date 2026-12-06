using System.Collections.Generic;

namespace MythArmy
{
    public static class PresetRules
    {
        public const int MinOptions = 2;
        public const int MaxOptions = 6;
        public const int MinWordsToPlace = 1;
        public const int MaxWordsToPlace = 4;
        public const int MinExtraWords = 0;
        public const int MaxExtraWords = 6;

        public static bool Validate(QuestionPreset preset)
        {
            switch (preset.Kind)
            {
                case QuestionKind.SelectWord:
                    return preset.Options >= MinOptions && preset.Options <= MaxOptions;
                case QuestionKind.BuildSentence:
                    return preset.WordsToPlace >= MinWordsToPlace
                        && preset.WordsToPlace <= MaxWordsToPlace
                        && preset.ExtraWords >= MinExtraWords
                        && preset.ExtraWords <= MaxExtraWords;
                default:
                    return false;
            }
        }

        public static (bool needsWords, int minSentenceWords) RequiredContent(QuestionPreset preset)
        {
            return preset.Kind == QuestionKind.SelectWord
                ? (true, 0)
                : (false, preset.WordsToPlace);
        }

        public static List<int> SelectHiddenIndices(IReadOnlyList<int> displayIndices, int count)
        {
            var positions = new List<int>();
            for (var i = 0; i < displayIndices.Count; i++)
            {
                positions.Add(i);
            }

            if (count >= positions.Count)
            {
                return positions;
            }

            positions.Sort((a, b) =>
            {
                var byIndex = displayIndices[a].CompareTo(displayIndices[b]);
                return byIndex != 0 ? byIndex : a.CompareTo(b);
            });

            var result = positions.GetRange(0, count > 0 ? count : 0);
            result.Sort();
            return result;
        }
    }
}
