using System;
using UnityEngine;

namespace RiverLord.Story
{
    [Serializable]
    public sealed class SagaBeat
    {
        public string beatId;
        public StoryEra era;
        public string titleTr;
        public string speakerTr;
        public string portraitId;
        public string dialogueTr;
        public Vector3 cameraPosition;
        public Vector3 lookAt;
        public float durationSeconds = 3.6f;
        public string actorId;
        public Vector3 actorMove;
        public bool spawnRaiders;
        public bool lordCharge;
    }

    [Serializable]
    public sealed class SagaSequence
    {
        public string sequenceId;
        public StoryEra era;
        public string titleTr;
        public bool playOnce = true;
        public SagaBeat[] beats;
    }
}
