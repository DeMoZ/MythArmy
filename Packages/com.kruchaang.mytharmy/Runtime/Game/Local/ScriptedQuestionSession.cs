using System;
using UnityEngine;
using UnityEngine.UI;

namespace MythArmy
{
    public class ScriptedQuestionSession : IQuestionSession
    {
        readonly QuestionPreset preset;
        GameObject panel;
        Text label;
        int number = 1;

        public ScriptedQuestionSession(QuestionPreset preset, RectTransform area)
        {
            this.preset = preset;
            IsOpen = true;
            BuildPanel(area);
            Refresh();
        }

        public event Action<AnswerResult> Answered;
        public event Action Closed;

        public bool IsOpen { get; private set; }

        public void AnswerNext(bool isCorrect)
        {
            if (!IsOpen)
            {
                return;
            }

            Answered?.Invoke(new AnswerResult(isCorrect, preset.Kind));
            if (isCorrect)
            {
                number++;
                Refresh();
            }
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            if (panel != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(panel);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(panel);
                }
            }

            Closed?.Invoke();
        }

        void Refresh()
        {
            if (label != null)
            {
                label.text = $"Fake question {number}\n{Describe()}";
            }
        }

        string Describe()
        {
            return preset.Kind == QuestionKind.SelectWord
                ? $"SelectWord, prompt {preset.Prompt}, {preset.Options} options, transliteration {preset.ShowTransliteration}"
                : $"BuildSentence, {preset.WordsToPlace} places, {preset.ExtraWords} extra, transliteration {preset.ShowTransliteration}, translation {preset.ShowTranslation}";
        }

        void BuildPanel(RectTransform area)
        {
            panel = new GameObject("FakeQuestionPanel", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(area, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);

            label = CreateText("Label", rect, new Vector2(0f, 0.4f), new Vector2(1f, 1f));
            CreateButton("Right", rect, new Vector2(0f, 0.2f), new Vector2(0.5f, 0.4f), () => AnswerNext(true));
            CreateButton("Wrong", rect, new Vector2(0.5f, 0.2f), new Vector2(1f, 0.4f), () => AnswerNext(false));
            CreateButton("Close", rect, new Vector2(0f, 0f), new Vector2(1f, 0.2f), Close);
        }

        static Text CreateText(string text, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-8f, -8f);
            var label = go.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.text = text;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 8;
            label.resizeTextMaxSize = 36;
            return label;
        }

        static void CreateButton(string text, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject($"{text}Button", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-8f, -8f);
            go.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.25f, 1f);
            go.GetComponent<Button>().onClick.AddListener(onClick);
            CreateText(text, rect, Vector2.zero, Vector2.one);
        }
    }
}
