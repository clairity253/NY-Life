using UnityEngine;

namespace NycGame.Life
{
    /// <summary>A few people standing together; one talks while the others listen, and the talk passes round.</summary>
    public class IndoorGroup : MonoBehaviour
    {
        public IndoorPerson[] members;
        public int seed;
        GroupTurns turns;
        bool pending;

        void OnEnable()
        {
            turns = new GroupTurns(members.Length, seed);
            pending = true; // the members start listening in their own OnEnable, which may run after this one
        }

        void Update()
        {
            if (turns.Advance(Time.deltaTime) || pending)
            {
                pending = false;
                for (int i = 0; i < members.Length; i++) members[i].Speak(i == turns.Speaker);
            }
        }
    }
}
