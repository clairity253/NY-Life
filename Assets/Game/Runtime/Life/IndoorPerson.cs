using NycGame.World;
using UnityEngine;

namespace NycGame.Life
{
    public enum IndoorRole { Single, Group, Walker }

    /// <summary>
    /// Someone in a lobby, a shop or an observatory. Singles idle, browse or check their phone, changing every 8-20 s; group
    /// members talk or listen as their <see cref="IndoorGroup"/> passes the talk round; walkers stroll a short loop and wait
    /// for the player. Everyone turns their head to look at the player passing within <see cref="HeadTurn.Range"/>.
    /// </summary>
    public class IndoorPerson : MonoBehaviour
    {
        public Animator animator;
        /// <summary>Metres a second the walk clip covers at normal speed.</summary>
        public float walkStride = 1.4f;
        public string[] singleStates = { "Idle" };
        public IndoorRole role;
        public Vector3[] loop;
        public float[] pauses;
        public float walkSpeed = 1.3f;
        public int seed;

        static readonly string[] Talk = { "Talk", "Talk2" }, Listen = { "Listen", "Listen2" };
        static readonly int WalkScale = Animator.StringToHash("WalkScale");
        Transform head, neck, player;
        System.Random rng;
        LoopWalk walk;
        string current;
        float next, still;
        Vector2 look;
        Quaternion neckBase, headBase, neckWrote, headWrote;

        void Awake()
        {
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            rng = new System.Random(seed);
            if (role != IndoorRole.Walker || loop == null || loop.Length < 2) return;
            var points = new Vector2[loop.Length];
            for (int i = 0; i < loop.Length; i++) points[i] = new Vector2(loop[i].x, loop[i].z);
            walk = new LoopWalk(points, pauses, walkSpeed);
        }

        void OnEnable()
        {
            var tracker = FindAnyObjectByType<AreaTracker>();
            player = tracker != null ? tracker.transform : null;
            current = null;
            Play(role == IndoorRole.Walker ? "Walk" : Pick(role == IndoorRole.Group ? Listen : singleStates), (float)rng.NextDouble());
            next = Hold();
        }

        public void Speak(bool speaking) => Play(Pick(speaking ? Talk : Listen), 0f, 0.4f);

        void Update()
        {
            if (walk != null) { Walk(); return; }
            if (role != IndoorRole.Single) return;
            next -= Time.deltaTime;
            if (next > 0f) return;
            next = Hold();
            Play(Pick(singleStates), 0f, 0.5f);
        }

        void Walk()
        {
            bool blocked = player != null && Mathf.Abs(player.position.y - transform.position.y) < 1.5f
                && LoopWalk.Blocks(walk.Position, walk.Yaw, new Vector2(player.position.x, player.position.z));
            walk.Step(Time.deltaTime, blocked);
            transform.SetPositionAndRotation(new Vector3(walk.Position.x, transform.position.y, walk.Position.y), Quaternion.Euler(0f, walk.Yaw, 0f));
            still = walk.Moving ? 0f : still + Time.deltaTime;
            Play(still > 0.3f ? "Idle" : "Walk", 0f, 0.3f);
            animator.SetFloat(WalkScale, walkSpeed / walkStride);
        }

        void LateUpdate()
        {
            if (head == null || neck == null) return;
            // a culled Animator leaves the bones as we wrote them last frame; turn from the last animated pose instead
            if (neck.localRotation != neckWrote) neckBase = neck.localRotation;
            if (head.localRotation != headWrote) headBase = head.localRotation;
            neck.localRotation = neckBase;
            head.localRotation = headBase;
            var target = Vector2.zero;
            if (player != null)
                target = HeadTurn.Angles(transform.InverseTransformPoint(player.position + Vector3.up * 1.55f) - transform.InverseTransformPoint(head.position));
            look = Vector2.Lerp(look, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if (look.sqrMagnitude >= 0.01f)
            {
                var turn = Quaternion.AngleAxis(look.y, transform.up) * Quaternion.AngleAxis(look.x, transform.right);
                neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.4f) * neck.rotation;
                head.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.6f) * head.rotation;
            }
            neckWrote = neck.localRotation;
            headWrote = head.localRotation;
        }

        void Play(string state, float offset, float fade = 0f)
        {
            if (state == current) return;
            current = state;
            if (fade <= 0f) animator.Play(state, 0, offset);
            else animator.CrossFadeInFixedTime(state, fade);
        }

        float Hold() => 8f + (float)rng.NextDouble() * 12f;
        string Pick(string[] states) => states[rng.Next(states.Length)];
    }
}
