using EntityStates;
using RoR2;
using RoR2.Skills;
using System;
using UnityEngine;
using UnityEngine.Networking;

namespace Aspirant;

public class SpiritLaser : EntityStates.BaseState, SteppedSkillDef.IStepSetter
{
    public GameObject tracerEffectPrefab = Main.laserTracer;
    public GameObject impactEffectPrefab = Main.laserImpactEffect;
    public GameObject muzzleflashEffectPrefab = Main.laserMuzzleEffect;
    public float procCoefficient = 1f;
    public float damageCoefficient = 1.5f;
    public float dmgBuffIncrease = 0.2f;
    public float comboDamageCoefficient = 0f;
    public float force = 10f;
    public static float attackSpeedAltAnimationThreshold;
    public float baseDuration = 0.5f;
    public float paddingBetweenAttacks = 0.2f;
    public string attackSoundString = "Play_seeker_skill1_fire";
    public string attackSoundStringAlt = "Play_seeker_skill1_fire_orb";
    public float attackSoundPitch = 1f;
    public float bloom = 0f;

    private float duration;
    private bool hasFiredGauntlet;
    private string muzzleString;
    private Transform muzzleTransform;
    private Animator animator;
    private ChildLocator childLocator;
    private SpiritLaser.Gauntlet gauntlet;
    private float extraDmgFromBuff;
    public static float recoilAmplitude;
    private string animationStateName;
    public static event Action<bool> onSpiritOrbFired;
    public void SetStep(int i) => this.gauntlet = (SpiritLaser.Gauntlet)i;

    public override void OnEnter()
    {
        base.OnEnter();
        this.duration = this.baseDuration / this.attackSpeedStat;
        this.characterBody.SetAimTimer(2f);
        this.animator = this.GetModelAnimator();
        if ((bool)this.animator)
            this.childLocator = this.animator.GetComponent<ChildLocator>();
        switch (this.gauntlet)
        {
            case SpiritLaser.Gauntlet.Left:
                this.muzzleString = "MuzzleLeft";
                this.animationStateName = "Cast1Left";
                break;
            case SpiritLaser.Gauntlet.Right:
                this.muzzleString = "MuzzleRight";
                this.animationStateName = "Cast1Right";
                break;
        }
        int num = this.animator.GetBool("isMoving") ? 1 : 0;
        bool flag = this.animator.GetBool("isGrounded");
        if ((num != 0 ? 0 : (flag ? 1 : 0)) != 0)
        {
            this.PlayCrossfade("FullBody, Override", this.animationStateName, "FireGauntlet.playbackRate", this.duration, 0.025f);
        }
        else
        {
            this.PlayCrossfade("Gesture, Additive", this.animationStateName, "FireGauntlet.playbackRate", this.duration, 0.025f);
            this.PlayCrossfade("Gesture, Override", this.animationStateName, "FireGauntlet.playbackRate", this.duration, 0.025f);
        }
    }

    public override void OnExit() => base.OnExit();

    private void FireGauntlet()
    {
        if (this.hasFiredGauntlet)
            return;
        Ray aimRay = this.GetAimRay();
        if ((bool)this.childLocator)
            this.muzzleTransform = this.childLocator.FindChild(this.muzzleString);
        if ((bool)this.muzzleflashEffectPrefab)
            EffectManager.SimpleMuzzleFlash(this.muzzleflashEffectPrefab, this.gameObject, this.muzzleString, false);
        if (this.isAuthority)
        {
            // float num = this.damageStat * (this.damageCoefficient + this.extraDmgFromBuff);
            new BulletAttack()
            {
                owner = this.gameObject,
                weapon = this.gameObject,
                origin = aimRay.origin,
                aimVector = aimRay.direction,
                minSpread = 0.0f,
                maxSpread = this.characterBody.spreadBloomAngle,
                damage = this.damageCoefficient * this.damageStat,
                force = this.force,
                tracerEffectPrefab = this.tracerEffectPrefab,
                muzzleName = this.muzzleString,
                hitEffectPrefab = this.impactEffectPrefab,
                isCrit = Util.CheckRoll(this.critStat, this.characterBody.master),
                radius = 0.1f,
                smartCollision = false,
                falloffModel = BulletAttack.FalloffModel.None
            }.Fire();
            /*
                projectilePrefab = this.projectilePrefab,
                position = this.muzzleTransform.position,
                rotation = Util.QuaternionSafeLookRotation(aimRay.direction),
                owner = this.gameObject,
                damage = num,
                force = this.force,
                crit = Util.CheckRoll(this.critStat, this.characterBody.master),
                damageColorIndex = DamageColorIndex.Default,
                speedOverride = (float)(70.0 + (double)this.attackSpeedStat * 2.0),
                damageTypeOverride = new DamageTypeCombo?(DamageTypeCombo.GenericPrimary)
            */
            // this.AddRecoil(-0.1f * SpiritLaser.recoilAmplitude, 0.1f * SpiritLaser.recoilAmplitude, -1f * SpiritLaser.recoilAmplitude, 1f * SpiritLaser.recoilAmplitude);
        }
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        if ((double)this.fixedAge < (double)this.duration - (double)this.duration * 0.25 && !this.hasFiredGauntlet)
            return;
        if (!this.hasFiredGauntlet)
        {
            Util.PlayAttackSpeedSound(this.attackSoundString, this.gameObject, this.attackSoundPitch);
            this.FireGauntlet();
            this.hasFiredGauntlet = true;
            Action<bool> onSpiritOrbFired = SpiritLaser.onSpiritOrbFired;
            if (onSpiritOrbFired != null)
                onSpiritOrbFired(false);
        }
        if (!this.isAuthority || (double)this.fixedAge < this.duration + this.duration * (double)this.paddingBetweenAttacks)
            return;
        if (this.inputBank.skill1.down)
            this.outer.SetNextState(new SpiritLaser()
            {
                gauntlet = this.gauntlet == SpiritLaser.Gauntlet.Left ? SpiritLaser.Gauntlet.Right : SpiritLaser.Gauntlet.Left
            });
        else
            this.outer.SetNextStateToMain();
    }

    public override InterruptPriority GetMinimumInterruptPriority() => InterruptPriority.Skill;

    public override void OnSerialize(NetworkWriter writer)
    {
        base.OnSerialize(writer);
        writer.Write((byte)this.gauntlet);
    }

    public override void OnDeserialize(NetworkReader reader)
    {
        base.OnDeserialize(reader);
        this.gauntlet = (SpiritLaser.Gauntlet)reader.ReadByte();
    }

    public enum Gauntlet
    {
        Left,
        Right
    }
}
