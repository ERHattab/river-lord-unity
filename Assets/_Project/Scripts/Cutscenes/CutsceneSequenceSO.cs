using System;
using System.Collections.Generic;
using UnityEngine;

namespace RiverLord.Cutscenes
{
    [Serializable]
    public sealed class CutsceneBeat
    {
        public string speakerId;
        public string speakerNameTr;
        public Sprite speakerPortrait;
        [TextArea(2, 4)] public string dialogueTr;
        public string actorMoveTag;       // e.g., "rowan", "lord", "lina"
        public Vector3 actorTargetOffset; // Relative world offset actor runs toward
        public string faceTargetTag;      // Actor turns smoothly to face this actor
        public Vector3 cameraOffset = new Vector3(0f, 6.5f, -9f);
        public float durationSeconds = 4.2f;
    }

    [CreateAssetMenu(fileName = "CutsceneSequence", menuName = "River Lord/Cutscene Sequence")]
    public sealed class CutsceneSequenceSO : ScriptableObject
    {
        public string cutsceneId;
        public string titleTr;
        public bool playOnceOnly = true;
        public List<CutsceneBeat> beats = new List<CutsceneBeat>();
    }
}
