using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Remilia.RemiliaCode.Audio;
using Remilia.RemiliaCode.Settings;

namespace Remilia.RemiliaCode.Character;

/// <summary>
///     蕾米莉亚战斗表情与死亡状态控制器（Track 1 叠加）：
///     - 根据待机/低血量/攻击/施法/受击/胜利/死亡/复活等情景动态切换面部表情。
///     - 死亡时锁定悲伤表情（404_Sad）并屏蔽残留动画触发，避免倒地姿势被意外切回站立。
/// </summary>
public static class RemiliaCombatVisuals
{
    private const int ExpressionTrackId = 1;

    private const string ExprNeutral = "401_Neutral";
    private const string ExprSmile = "402_Smile";
    private const string ExprAngry = "403_Angry";
    private const string ExprSad = "404_Sad";
    private const string ExprSurprised = "405_Surprised";

    private static readonly ConditionalWeakTable<NCreature, CombatExpressionController> CombatTrackers = new();
    private static Harmony? _harmony;

    public static void Register()
    {
        if (_harmony != null)
            return;

        _harmony = new Harmony($"{MainFile.ModId}.CombatVisuals");
        _harmony.Patch(
            AccessTools.Method(typeof(NCreature), nameof(NCreature._Ready)),
            postfix: new HarmonyMethod(typeof(RemiliaCombatVisuals), nameof(OnCreatureReady)));
        _harmony.Patch(
            AccessTools.Method(typeof(NCreature), nameof(NCreature.SetAnimationTrigger)),
            prefix: new HarmonyMethod(typeof(RemiliaCombatVisuals), nameof(OnSetAnimationTriggerPrefix)),
            postfix: new HarmonyMethod(typeof(RemiliaCombatVisuals), nameof(OnSetAnimationTriggerPostfix)));
        var immediatelySetIdle = AccessTools.Method(typeof(NCreature), "ImmediatelySetIdle");
        if (immediatelySetIdle != null)
        {
            _harmony.Patch(
                immediatelySetIdle,
                postfix: new HarmonyMethod(typeof(RemiliaCombatVisuals), nameof(OnImmediatelySetIdlePostfix)));
        }
    }

    private static void OnCreatureReady(NCreature __instance)
    {
        try
        {
            if (RemiliaModSettingsStore.UseStaticInGameArt)
                return;

            var entity = __instance.Entity;
            if (entity?.Player?.Character is not Remilia)
                return;

            if (__instance.Visuals?.SpineBody == null)
                return;

            if (CombatTrackers.TryGetValue(__instance, out _))
                return;

            var controller = new CombatExpressionController(__instance, entity);
            CombatTrackers.Add(__instance, controller);
            controller.Attach();
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to initialize Remilia combat visuals: {ex}");
        }
    }

    private static bool OnSetAnimationTriggerPrefix(NCreature __instance, string trigger)
    {
        try
        {
            if (CombatTrackers.TryGetValue(__instance, out var controller))
            {
                return controller.ShouldAllowTrigger(trigger);
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed in Remilia SetAnimationTrigger prefix: {ex}");
        }

        return true;
    }

    private static void OnSetAnimationTriggerPostfix(NCreature __instance, string trigger)
    {
        try
        {
            if (CombatTrackers.TryGetValue(__instance, out var controller))
            {
                controller.OnAnimationTrigger(trigger);
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed in Remilia SetAnimationTrigger postfix: {ex}");
        }
    }

    private static void OnImmediatelySetIdlePostfix(NCreature __instance)
    {
        try
        {
            if (CombatTrackers.TryGetValue(__instance, out var controller))
            {
                controller.OnImmediatelySetIdle();
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed in Remilia ImmediatelySetIdle postfix: {ex}");
        }
    }

    private sealed class CombatExpressionController
    {
        private readonly NCreature _node;
        private readonly Creature _entity;
        private readonly Random _rng = new();
        private Godot.Timer? _revertTimer;
        private Godot.Timer? _blinkTimer;
        private bool _isDead;
        private bool _isRelaxed;
        private bool _inTempExpression;
        private bool _wasLowHp;
        private string _currentExpression = ExprNeutral;
        private bool _detached;

        public CombatExpressionController(NCreature node, Creature entity)
        {
            _node = node;
            _entity = entity;
        }

        public void Attach()
        {
            _entity.CurrentHpChanged += OnHpOrMaxHpChanged;
            _entity.MaxHpChanged += OnHpOrMaxHpChanged;
            _node.TreeExiting += Detach;

            _revertTimer = new Godot.Timer { Name = "RemiliaExprRevertTimer", OneShot = true };
            _revertTimer.Timeout += OnRevertTimerTimeout;
            _node.AddChild(_revertTimer);

            _blinkTimer = new Godot.Timer { Name = "RemiliaExprBlinkTimer", OneShot = true };
            _blinkTimer.Timeout += OnBlinkTimerTimeout;
            _node.AddChild(_blinkTimer);

            Callable.From(ApplyInitialExpression).CallDeferred();
        }

        private void Detach()
        {
            if (_detached)
                return;
            _detached = true;
            _entity.CurrentHpChanged -= OnHpOrMaxHpChanged;
            _entity.MaxHpChanged -= OnHpOrMaxHpChanged;
            if (_revertTimer != null && GodotObject.IsInstanceValid(_revertTimer))
            {
                _revertTimer.Stop();
                _revertTimer.Timeout -= OnRevertTimerTimeout;
            }
            if (_blinkTimer != null && GodotObject.IsInstanceValid(_blinkTimer))
            {
                _blinkTimer.Stop();
                _blinkTimer.Timeout -= OnBlinkTimerTimeout;
            }
        }

        public bool ShouldAllowTrigger(string trigger)
        {
            if (_detached)
                return true;

            if ((_isDead || !_entity.IsAlive) &&
                !string.Equals(trigger, "Dead", StringComparison.Ordinal) &&
                !string.Equals(trigger, "Revive", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        public void OnAnimationTrigger(string trigger)
        {
            if (_detached)
                return;

            switch (trigger)
            {
                case "Dead":
                    _isDead = true;
                    _isRelaxed = false;
                    _inTempExpression = false;
                    StopTimers();
                    ApplyExpression(ExprSad, force: true);
                    RemiliaVoicePlayer.PlayDefeat();
                    break;

                case "Revive":
                    _isDead = false;
                    _isRelaxed = false;
                    _inTempExpression = false;
                    SyncIdleExpression(force: true);
                    ScheduleBlink();
                    RemiliaVoicePlayer.PlayRevive();
                    break;

                case "Relaxed":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    _isRelaxed = true;
                    _inTempExpression = false;
                    StopTimers();
                    ApplyExpression(ExprSmile, force: true);
                    RemiliaVoicePlayer.PlayVictory();
                    break;

                case "Hit":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    PlayTemporaryExpression(ExprSurprised, 0.65);
                    if (_wasLowHp || !IsLowHp())
                        RemiliaVoicePlayer.PlayHit();
                    break;

                case "Attack":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    PlayTemporaryExpression(ExprAngry, 1.00);
                    RemiliaVoicePlayer.PlayAttack();
                    break;

                case "Cast":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    PlayTemporaryExpression(ExprAngry, 1.20);
                    RemiliaVoicePlayer.PlayCast();
                    break;

                case "Idle":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    _isRelaxed = false;
                    if (!_inTempExpression)
                    {
                        SyncIdleExpression(force: false);
                        ScheduleBlink();
                    }
                    break;
            }
        }

        public void OnImmediatelySetIdle()
        {
            if (_detached || !_entity.IsAlive)
                return;

            _isDead = false;
            _isRelaxed = false;
            _inTempExpression = false;
            SyncIdleExpression(force: true);
            ScheduleBlink();
        }

        private void ApplyInitialExpression()
        {
            if (_detached || !GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree())
                return;

            if (_isDead || !_entity.IsAlive)
            {
                ApplyExpression(ExprSad, force: true);
                return;
            }

            _wasLowHp = IsLowHp();
            SyncIdleExpression(force: true);
            ScheduleBlink();
            RemiliaVoicePlayer.PlayCombatStart();
        }

        private void OnHpOrMaxHpChanged(int _, int __)
        {
            if (_detached || !_entity.IsAlive)
                return;

            if (_isDead)
            {
                _isDead = false;
                _inTempExpression = false;
            }

            var nowLowHp = IsLowHp();
            if (nowLowHp && !_wasLowHp)
            {
                RemiliaVoicePlayer.PlayLowHp();
            }
            _wasLowHp = nowLowHp;

            if (!_inTempExpression && !_isRelaxed)
            {
                SyncIdleExpression(force: false);
            }
        }

        private bool IsLowHp() =>
            _entity.MaxHp > 0 && _entity.CurrentHp * 100 <= _entity.MaxHp * 35;

        private string ResolveIdleExpression() =>
            IsLowHp() ? ExprAngry : ExprNeutral;

        private void SyncIdleExpression(bool force)
        {
            ApplyExpression(ResolveIdleExpression(), force);
        }

        private void PlayTemporaryExpression(string expr, double durationSec)
        {
            _inTempExpression = true;
            StopBlinkTimer();
            ApplyExpression(expr, force: true);

            if (_revertTimer != null && GodotObject.IsInstanceValid(_revertTimer) && _revertTimer.IsInsideTree())
            {
                _revertTimer.Stop();
                _revertTimer.WaitTime = durationSec;
                _revertTimer.Start();
            }
        }

        private void OnRevertTimerTimeout()
        {
            if (_detached || _isDead || !_entity.IsAlive)
                return;

            _inTempExpression = false;
            if (_isRelaxed)
            {
                ApplyExpression(ExprSmile, force: true);
                return;
            }

            SyncIdleExpression(force: true);
            ScheduleBlink();
        }

        private void OnBlinkTimerTimeout()
        {
            if (_detached || _isDead || _isRelaxed || _inTempExpression || !_entity.IsAlive)
                return;

            var idleExpr = ResolveIdleExpression();
            if (!IsClosedEyeExpression(idleExpr))
            {
                ApplyExpression(idleExpr, force: true);
            }

            ScheduleBlink();
        }

        private void ScheduleBlink()
        {
            if (_detached || _isDead || _isRelaxed || _inTempExpression || !_entity.IsAlive)
                return;
            if (IsClosedEyeExpression(_currentExpression))
                return;
            if (_blinkTimer == null || !GodotObject.IsInstanceValid(_blinkTimer) || !_blinkTimer.IsInsideTree())
                return;

            _blinkTimer.Stop();
            _blinkTimer.WaitTime = 2.8 + _rng.NextDouble() * 2.4;
            _blinkTimer.Start();
        }

        private void StopBlinkTimer()
        {
            if (_blinkTimer != null && GodotObject.IsInstanceValid(_blinkTimer))
                _blinkTimer.Stop();
        }

        private void StopTimers()
        {
            if (_revertTimer != null && GodotObject.IsInstanceValid(_revertTimer))
                _revertTimer.Stop();
            StopBlinkTimer();
        }

        private static bool IsClosedEyeExpression(string expr) =>
            string.Equals(expr, ExprSmile, StringComparison.Ordinal) ||
            string.Equals(expr, ExprSad, StringComparison.Ordinal);

        private void ApplyExpression(string expr, bool force)
        {
            if (!force && string.Equals(_currentExpression, expr, StringComparison.Ordinal))
                return;

            var spine = _node.Visuals?.SpineBody;
            if (spine == null)
                return;

            var resolved = spine.HasAnimation(expr)
                ? expr
                : spine.HasAnimation(ExprNeutral) ? ExprNeutral : null;
            if (resolved == null)
                return;

            var state = spine.TryGetAnimationState();
            if (state == null)
                return;

            _currentExpression = resolved;
            state.SetAnimation(resolved, false, ExpressionTrackId);
        }
    }
}
