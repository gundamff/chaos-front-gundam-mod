using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CfGundamMod.Patches
{
    /// <summary>
    /// Drives unitBack/unit SpriteRenderer frames in LateUpdate (after Unity Animator evaluates
    /// transitions, localPosition shakes/dashes, m_Color fades, and child weapon/explosion effects).
    /// </summary>
    internal sealed class GundamFightAnimator : MonoBehaviour
    {
        private const string ControllerPrefix = "GundamAC_";

        private static readonly int HashFloat = Animator.StringToHash("float");
        private static readonly int HashMove = Animator.StringToHash("move");
        private static readonly int HashRun = Animator.StringToHash("run");
        private static readonly int HashWeapon1 = Animator.StringToHash("weapon1");
        private static readonly int HashWeapon2 = Animator.StringToHash("weapon2");
        private static readonly int HashDodge = Animator.StringToHash("dodge");
        private static readonly int HashGhostDodge = Animator.StringToHash("ghostDodge");
        private static readonly int HashHurt = Animator.StringToHash("hurt");
        private static readonly int HashDead = Animator.StringToHash("dead");
        private static readonly int HashShield = Animator.StringToHash("shield");
        private static readonly int HashShieldBreak = Animator.StringToHash("shieldBreak");
        private static readonly int HashParryAttack = Animator.StringToHash("parryAttack");
        private static readonly int HashParryDefence = Animator.StringToHash("parryDefence");

        private Animator _anim;
        private SpriteRenderer _unitSr;
        private Material _origMaterial;
        private static Material _defaultSpriteMaterial;
        private TextureCache.FightSpritePack _pack;
        private int _unitId;
        private int _cloneFrom;

        public static void SyncFromAnimator(Animator anim)
        {
            if (anim == null || !Plugin.EnableContent.Value)
                return;

            var ctrl = anim.runtimeAnimatorController;
            if (ctrl != null && !string.IsNullOrEmpty(ctrl.name)
                && ctrl.name.StartsWith(ControllerPrefix, StringComparison.Ordinal)
                && int.TryParse(ctrl.name.Substring(ControllerPrefix.Length), out int unitId))
            {
                var driver = anim.GetComponent<GundamFightAnimator>()
                             ?? anim.gameObject.AddComponent<GundamFightAnimator>();
                driver.Configure(anim, unitId);
            }
            else
            {
                var driver = anim.GetComponent<GundamFightAnimator>();
                if (driver != null)
                    driver.Clear();
            }
        }

        private void Configure(Animator anim, int unitId)
        {
            _anim = anim;
            if (_unitId != unitId || _pack == null)
            {
                _unitId = unitId;
                _pack = TextureCache.GetFightPack(unitId);
                _cloneFrom = ContentCatalog.TryGetUnit(unitId, out var u) ? u.cloneFrom : 0;
            }

            if (_unitSr == null && anim != null)
            {
                var t = anim.transform.Find("unitBack/unit");
                if (t != null)
                    _unitSr = t.GetComponent<SpriteRenderer>();
                if (_unitSr == null)
                {
                    var fuc = anim.GetComponentInParent<FightUnitController>();
                    if (fuc != null)
                        _unitSr = fuc.unitSprite;
                }
                if (_unitSr != null && _origMaterial == null)
                    _origMaterial = _unitSr.sharedMaterial;
            }

            // Replace SwapColor shader with Sprites/Default so Gundam RGB colors are not palette-remapped to black/red blocks
            if (_unitSr != null)
            {
                var defMat = GetDefaultSpriteMaterial(anim);
                if (defMat != null && _unitSr.sharedMaterial != defMat)
                    _unitSr.sharedMaterial = defMat;
            }

            ApplyCurrentFrame();
        }

        private static Material GetDefaultSpriteMaterial(Animator anim)
        {
            if (_defaultSpriteMaterial != null)
                return _defaultSpriteMaterial;

            if (anim != null)
            {
                var fe = anim.transform.Find("effects/frontEffect1")?.GetComponent<SpriteRenderer>();
                if (fe != null && fe.sharedMaterial != null)
                {
                    _defaultSpriteMaterial = fe.sharedMaterial;
                    return _defaultSpriteMaterial;
                }
            }

            var sh = Shader.Find("Sprites/Default");
            if (sh != null)
                _defaultSpriteMaterial = new Material(sh);
            return _defaultSpriteMaterial;
        }

        private void Clear()
        {
            _unitId = 0;
            _cloneFrom = 0;
            _pack = null;
            if (_unitSr != null && _origMaterial != null && _unitSr.sharedMaterial != _origMaterial)
                _unitSr.sharedMaterial = _origMaterial;
        }

        private void OnEnable()
        {
            ApplyCurrentFrame();
        }

        private void LateUpdate()
        {
            ApplyCurrentFrame();
        }

        public void ApplyCurrentFrame()
        {
            if (_unitId <= 0 || _anim == null || _unitSr == null || _pack?.Frames == null || _pack.Frames.Length == 0)
                return;

            var info = _anim.IsInTransition(0)
                ? _anim.GetNextAnimatorStateInfo(0)
                : _anim.GetCurrentAnimatorStateInfo(0);

            int idx = SelectFrameIndex(info.shortNameHash, info.normalizedTime);
            if (idx < 0 || idx >= _pack.Frames.Length)
                idx = 0;

            var sp = _pack.Frames[idx];
            if (sp != null && _unitSr.sprite != sp)
                _unitSr.sprite = sp;
        }

        private int SelectFrameIndex(int hash, float normalizedTime)
        {
            float t = Mathf.Clamp01(normalizedTime);

            if (hash == HashFloat)
                return 0;
            if (hash == HashMove || hash == HashRun)
                return 1;
            if (hash == HashDodge || hash == HashGhostDodge)
                return 4;
            if (hash == HashHurt)
                return t < 0.78f ? 5 : 0;
            if (hash == HashShield || hash == HashParryDefence)
                return 6;
            if (hash == HashShieldBreak)
                return t < 0.35f ? 6 : 5;
            if (hash == HashDead)
                return t < 0.30f ? 5 : 7;
            if (hash == HashParryAttack)
                return t < 0.35f ? 2 : (t < 0.75f ? 3 : 0);

            if (hash == HashWeapon1)
            {
                // Unit 49 (Zaku II) fires a 6-round rapid burst over 1.42s
                if (_cloneFrom == 49)
                    return t >= 0.85f ? 0 : (((int)(t * 12f) % 2 == 0) ? 2 : 3);

                if (t < 0.22f)
                    return 2;
                if (t < 0.62f)
                    return 3;
                if (t < 0.82f)
                    return 2;
                return 0;
            }

            if (hash == HashWeapon2)
                return t >= 0.85f ? 0 : (((int)(t * 8f) % 2 == 0) ? 2 : 3);

            return 0;
        }
    }

    [HarmonyPatch]
    internal static class Patch_AnimatorPlayString
    {
        private static MethodBase TargetMethod()
        {
            return typeof(Animator).GetMethod(
                nameof(Animator.Play),
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new[] { typeof(string) },
                null);
        }

        private static void Postfix(Animator __instance)
        {
            GundamFightAnimator.SyncFromAnimator(__instance);
        }
    }

    [HarmonyPatch(typeof(FightUnitController), nameof(FightUnitController.Init))]
    internal static class Patch_FightUnitInit
    {
        private static void Postfix(FightUnitController __instance)
        {
            if (__instance != null)
                GundamFightAnimator.SyncFromAnimator(__instance.anim);
        }
    }

    [HarmonyPatch(typeof(CollectionController), nameof(CollectionController.ShowUnit))]
    internal static class Patch_CollectionShowUnit
    {
        private static readonly FieldInfo UnitCtrlField =
            AccessTools.Field(typeof(CollectionController), "unitCtrl");

        private static void Postfix(CollectionController __instance)
        {
            var uc = __instance != null && UnitCtrlField != null
                ? UnitCtrlField.GetValue(__instance) as FightUnitController
                : null;
            if (uc != null)
                GundamFightAnimator.SyncFromAnimator(uc.anim);
        }
    }

    [HarmonyPatch(typeof(StrategyDataArmsState), "ShowSArms")]
    internal static class Patch_StrategyDataShowSArms
    {
        private static readonly FieldInfo OwnerField =
            AccessTools.Field(typeof(StrategyState), "owner");

        private static void Postfix(StrategyDataArmsState __instance)
        {
            SyncOwner(__instance);
        }

        internal static void SyncOwner(StrategyState state)
        {
            var sc = state != null && OwnerField != null
                ? OwnerField.GetValue(state) as StrategyController
                : null;
            var senceUnitBack = sc?.senceUnitBack;
            if (senceUnitBack == null)
                return;
            for (int i = 0; i < senceUnitBack.childCount; i++)
            {
                var fuc = senceUnitBack.GetChild(i).GetComponent<FightUnitController>();
                if (fuc != null)
                    GundamFightAnimator.SyncFromAnimator(fuc.anim);
            }
        }
    }

    [HarmonyPatch(typeof(StrategyDataArmsState), "ShowLArms")]
    internal static class Patch_StrategyDataShowLArms
    {
        private static void Postfix(StrategyDataArmsState __instance)
        {
            Patch_StrategyDataShowSArms.SyncOwner(__instance);
        }
    }

    [HarmonyPatch(typeof(StrategyDataShipState), "ShowShip")]
    internal static class Patch_StrategyDataShowShip
    {
        private static void Postfix(StrategyDataShipState __instance)
        {
            Patch_StrategyDataShowSArms.SyncOwner(__instance);
        }
    }
}
