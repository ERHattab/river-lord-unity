using System;
using System.Collections.Generic;
using UnityEngine;

namespace RiverLord.Story
{
    [Serializable]
    public sealed class StoryCharacterDef
    {
        public string id;
        public string name;
        public string heroId;
        public string role;
    }

    [Serializable]
    public sealed class StoryLineDef
    {
        public string speakerId;
        public string lineEn;
        public string lineTr;
        public string buildingId;

        public string Line(string language) => language == "tr" && !string.IsNullOrEmpty(lineTr) ? lineTr : lineEn;
    }

    [Serializable]
    public sealed class StoryStageDef
    {
        public string id;
        public string titleEn;
        public string note;
    }

    [Serializable]
    public sealed class StorySceneDef
    {
        public string id;
        public string kind;
        public string bossId;
        public string titleEn;
        public bool advanceOnTapOnly;
        public bool allowSkip;
        public string tapHintEn;
        public string tapHintTr;
        public int approxSeconds;
        public StoryStageDef[] stages;
        public StoryLineDef[] lines;
    }

    [Serializable]
    public sealed class WitheredRiverStoryData
    {
        public string storyId;
        public string titleEn;
        public string defaultLanguage;
        public string mainHeroId;
        public string mainHeroDisplayName;
        public string mainHeroModel;
        public StoryCharacterDef[] characters;
        public StorySceneDef[] scenes;
    }

    /// <summary>Loads the story "The Withered River" from Resources/RiverLord/story_withered_river.json.</summary>
    public static class WitheredRiverStory
    {
        public const string ResourcePath = "RiverLord/story_withered_river";
        public const string OpeningSceneId = "opening";
        private static WitheredRiverStoryData _data;

        /// <summary>In-game language. English is the default; "tr" uses the Turkish localization lines.</summary>
        public static string Language = "en";

        public static WitheredRiverStoryData Data
        {
            get
            {
                if (_data == null) Reload();
                return _data;
            }
        }

        public static void Reload()
        {
            var ta = Resources.Load<TextAsset>(ResourcePath);
            _data = ta != null ? JsonUtility.FromJson<WitheredRiverStoryData>(ta.text) : null;
        }

        public static StorySceneDef FindScene(string id)
        {
            var d = Data;
            if (d?.scenes == null) return null;
            for (int i = 0; i < d.scenes.Length; i++)
                if (d.scenes[i] != null && d.scenes[i].id == id) return d.scenes[i];
            return null;
        }

        public static StorySceneDef BattleIntro(string bossId) => FindScene("battle_intro_" + bossId);
        public static StorySceneDef BattleOutro(string bossId) => FindScene("battle_outro_" + bossId);

        public static string CharacterName(string speakerId)
        {
            var d = Data;
            if (d?.characters == null) return speakerId;
            for (int i = 0; i < d.characters.Length; i++)
                if (d.characters[i] != null && d.characters[i].id == speakerId) return d.characters[i].name;
            return speakerId;
        }

        public static List<StorySceneDef> ScenesOfKind(string kind)
        {
            var list = new List<StorySceneDef>();
            var d = Data;
            if (d?.scenes == null) return list;
            foreach (var s in d.scenes) if (s != null && s.kind == kind) list.Add(s);
            return list;
        }
    }

    /// <summary>
    /// Dialogue card cursor. When tapOnly is set, the card advances only on a tap; time never advances it.
    /// </summary>
    public sealed class DialogueCardCursor
    {
        public readonly StorySceneDef Scene;
        public readonly bool TapOnly;
        public int Index { get; private set; }
        public bool Finished { get; private set; }

        public DialogueCardCursor(StorySceneDef scene)
        {
            Scene = scene;
            TapOnly = scene == null || scene.advanceOnTapOnly;
            Finished = scene?.lines == null || scene.lines.Length == 0;
        }

        public StoryLineDef Current => !Finished && Scene?.lines != null && Index < Scene.lines.Length ? Scene.lines[Index] : null;
        public string CurrentSpeaker => Current != null ? WitheredRiverStory.CharacterName(Current.speakerId) : null;
        public string CurrentLine => Current != null ? Current.Line(WitheredRiverStory.Language) : null;

        /// <summary>Time passing never moves a tap-only card.</summary>
        public void Tick(float deltaSeconds) { }

        public bool Tap()
        {
            if (Finished) return false;
            Index++;
            if (Scene?.lines == null || Index >= Scene.lines.Length) Finished = true;
            return true;
        }
    }
}
