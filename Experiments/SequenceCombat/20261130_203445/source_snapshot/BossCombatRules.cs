using UnityEngine;

namespace ThesisBoss
{
    public struct BossAttack
    {
        public int action;
        public Vector2 origin, target, axis;
    }

    // Shared by the interactive arena and the fixed-step experiment. No reward lookup table.
    public static class BossCombatRules
    {
        public const float Telegraph = .8f, Outcome = .2f, Recovery = .85f;
        public const float AttackCooldown = 2.4f, DodgeDuration = .22f, DodgeCooldown = 1.1f;
        public const float WalkSpeed = 4.5f, DodgeSpeed = 12f, PlayerRadius = .32f;
        public static readonly Vector2 BossPosition = new Vector2(0, 1);
        public static bool AcceptCompletedDodge(string policy,float started,float completed,float impact,float close)
        {
            if(policy!="impact-v1" && policy!="outcome-close-v1") throw new System.ArgumentException("Unknown observation policy");
            float cutoff=policy=="outcome-close-v1"?close:impact;
            return started>=0 && completed>=started && started<=impact+.0001f && completed<=cutoff+.0001f;
        }
        public static bool[] Allowed(float now, float[] ready, float distance)
        {
            var result = new bool[5];
            for (int i = 0; i < 5; i++) result[i] = now >= ready[i] && (i != 2 || distance < 3.4f);
            return result;
        }
        public static BossAttack Lock(int action, Vector2 origin, Vector2 player)
        {
            return new BossAttack { action = action, origin = origin,
                target = player + (action == 0 ? Vector2.right * 1.5f : action == 1 ? Vector2.left * 1.5f : Vector2.zero),
                axis = (player - origin).sqrMagnitude > .0001f ? (player - origin).normalized : Vector2.down };
        }
        public static bool Overlaps(BossAttack attack, Vector2 player)
        {
            if (attack.action == 2) return Vector2.Distance(player, attack.origin) < 2.6f + PlayerRadius;
            if (attack.action == 3)
            {
                Vector2 delta = player - attack.origin;
                float along = Vector2.Dot(delta, attack.axis);
                return along >= -PlayerRadius && along <= 10 + PlayerRadius &&
                    Mathf.Abs(delta.x * attack.axis.y - delta.y * attack.axis.x) < .55f + PlayerRadius;
            }
            return Vector2.Distance(player, attack.target) < (attack.action == 4 ? 1.3f : 1.5f) + PlayerRadius;
        }
        public static Vector2 Move(Vector2 position, Vector2 velocity, float dt, Vector2 boss)
        {
            position += velocity * dt;
            position = new Vector2(Mathf.Clamp(position.x, -7.5f, 7.5f), Mathf.Clamp(position.y, -3.6f, 3.6f));
            Vector2 separation = position - boss;
            if (separation.magnitude < 1) position = boss + (separation.sqrMagnitude < .001f ? Vector2.down : separation.normalized);
            return position;
        }
        public static int CompletedDirection(Vector2 start, Vector2 end)
        {
            Vector2 displacement = end - start;
            if (displacement.magnitude < .1f || Mathf.Abs(displacement.normalized.x) < .4f) return 0;
            return displacement.x > 0 ? 1 : -1;
        }
    }
}
