using UnityEngine;

namespace Chronoblade.CombatSystem
{
    // This rig uses local, neutral joint rotations. Pose data never moves the controller.
    public sealed class ArticulatedView : CharacterView
    {
        [System.Serializable]
        private struct Side
        {
            public Transform thigh, shin, upperArm, forearm, coat;
        }

        [SerializeField] private Transform pelvis, chest, head, sash, weapon;
        [SerializeField] private Side left, right;
        private Vector3 restPosition;
        private float stride, run, breath;

        private void Awake() => restPosition = pelvis.localPosition;

        public override void Present(PlayerMachine machine, float planarSpeed, float deltaSeconds)
        {
            PlayerAction state = machine.State;
            bool moving = state == PlayerAction.Grounded;
            run = Mathf.MoveTowards(run, moving ? Mathf.Clamp01(planarSpeed / 5f) : 0, deltaSeconds * 10);
            stride += Mathf.Min(planarSpeed, 7) * deltaSeconds * 2.85f;
            breath += deltaSeconds * 3;
            float swing = Mathf.Sin(stride) * run;
            float air = state == PlayerAction.Airborne || state == PlayerAction.Air1 ||
                        state == PlayerAction.Air2 || state == PlayerAction.Air3 ? 1 : 0;
            float crouch = state == PlayerAction.Dodge || state == PlayerAction.Impact ? 1 : 0;
            float flinch = machine.Stunned ? 1 : 0;
            float rush = state == PlayerAction.Dash ? 1 : 0;
            float plunge = state == PlayerAction.Plunge ? 1 : 0;
            float pull = state == PlayerAction.Pull ? 1 : 0;
            float lean = 3 + run * 16 + crouch * 34 + rush * 40 + plunge * 26 - flinch * 22 - pull * 14;
            float twist = -13 + swing * 12;
            float swordPitch = 23 - run * 12 + plunge * 58;
            float swordYaw = 122 + run * 33 - plunge * 111;
            float arm = 9 + swing * 22 + rush * 35;
            float elbow = -25 - run * 14;
            float recoil = 0;
            AttackSpec attack = machine.Attack;
            if (attack != null)
            {
                float cut = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(attack.hitStart * .28f, attack.hitEnd, machine.Elapsed));
                float strength = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(attack.hitEnd, attack.duration, machine.Elapsed));
                bool reverse = state == PlayerAction.Ground2 || state == PlayerAction.Air2;
                bool rising = state == PlayerAction.Launcher;
                float turn = (reverse ? -1 : 1) * (1 - 2 * cut);
                recoil = Mathf.Sin(cut * Mathf.PI);
                twist = Mathf.Lerp(twist, 62 * turn, strength);
                lean += (rising ? 23 - cut * 38 : 18 * recoil) * strength;
                arm = Mathf.Lerp(arm, rising ? -12 - cut * 118 : -62 - recoil * 28, strength);
                elbow = Mathf.Lerp(elbow, -16 - 28 * (1 - cut), strength);
                swordYaw = Mathf.Lerp(swordYaw, rising ? 13 : 87 * turn, strength);
                swordPitch = Mathf.Lerp(swordPitch, rising ? 44 - 113 * cut : turn * 13, strength);
            }

            float drop = .24f * crouch + .09f * rush + .045f * recoil +
                         run * (.063f - .039f * Mathf.Cos(stride * 2));
            pelvis.localPosition = restPosition + Vector3.up * (.006f * Mathf.Sin(breath) - drop);
            chest.localRotation = Quaternion.Euler(lean, twist, crouch * 24 - swing * 4);
            head.localRotation = Quaternion.Euler(-lean * .63f, -twist * .73f, -crouch * 12);
            left.upperArm.localRotation = Quaternion.Euler(6 - swing * 44 - air * 25 - pull * 78, pull * 18, -7 - air * 42 - pull * 16);
            left.forearm.localRotation = Quaternion.Euler(-20 - 51 * run - crouch * 36 - pull * 22, 0, 0);
            right.upperArm.localRotation = Quaternion.Euler(arm + pull * 18, 0, 10 + recoil * 18);
            right.forearm.localRotation = Quaternion.Euler(elbow, 0, -5);
            weapon.rotation = transform.rotation * Quaternion.Euler(swordPitch, swordYaw, 14);
            sash.localRotation = Quaternion.Euler(run * 28 + 9 * Mathf.Sin(breath * 2), swing * 11, 0);
            PoseLeg(left, -1, swing, air, crouch, rush);
            PoseLeg(right, 1, -swing, air, crouch, rush);
        }

        private void PoseLeg(Side leg, int side, float swing, float air, float crouch, float rush)
        {
            float lift = Mathf.Max(0, Mathf.Cos(stride) * side) * run;
            float pitch = swing * 38 - run * 12 - crouch * 46 + (air + rush) * (side * 34 - 19);
            float bend = 4 + 63 * lift + crouch * 80 + air * 44 + rush * 28;
            leg.thigh.localRotation = Quaternion.Euler(pitch, side * 5, side * (3 + crouch * 14));
            leg.shin.localRotation = Quaternion.Euler(bend, 0, 0);
            leg.coat.localRotation = Quaternion.Euler(5 + run * 27 + rush * 41 + air * 24 +
                Mathf.Sin(breath * 1.7f + side) * 5, 0, side * (5 + run * 9));
        }
    }
}
