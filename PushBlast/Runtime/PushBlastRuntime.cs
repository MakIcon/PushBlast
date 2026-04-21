using System;
using System.Reflection;
using HarmonyLib;
using PushBlast.Settings;
using UnityEngine;
using Zorro.Settings;

namespace PushBlast.Runtime;

internal static class PushBlastRuntime
{
    private const float CooldownSeconds = 1.5f;
    private const float RayDistance = 7f;
    private const float RayStartOffset = 0.3f;
    private const float FallMultiplier = 1.5f;
    private const float FalloffRadius = 5f;
    private const float MinimumDirectionSqrMagnitude = 0.0001f;

    private static float _lastPushTime = -1f;
    private static bool _initialized;
    private static bool _loggedReflectionFailure;

    private static Type? _inputType;
    private static MethodInfo? _getKeyDownMethod;

    private static Type? _physicsType;
    private static Type? _raycastHitType;
    private static MethodInfo? _raycastMethod;
    private static MethodInfo? _raycastHitTransformGetter;

    private static MethodInfo? _pushWithFalloffMethod;
    private static MethodInfo? _pushBasicMethod;

    public static void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;

        _inputType = AccessTools.TypeByName("UnityEngine.Input")
                     ?? Type.GetType("UnityEngine.Input, UnityEngine.InputLegacyModule");
        _getKeyDownMethod = _inputType?.GetMethod(
            "GetKeyDown",
            BindingFlags.Public | BindingFlags.Static,
            binder: null,
            types: new[] { typeof(KeyCode) },
            modifiers: null);

        _physicsType = AccessTools.TypeByName("UnityEngine.Physics")
                       ?? Type.GetType("UnityEngine.Physics, UnityEngine.PhysicsModule");
        _raycastHitType = AccessTools.TypeByName("UnityEngine.RaycastHit")
                          ?? Type.GetType("UnityEngine.RaycastHit, UnityEngine.PhysicsModule");

        if (_physicsType != null && _raycastHitType != null)
        {
            _raycastMethod = _physicsType.GetMethod(
                "Raycast",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: new[]
                {
                    typeof(Vector3),
                    typeof(Vector3),
                    _raycastHitType.MakeByRefType(),
                    typeof(float)
                },
                modifiers: null);

            _raycastHitTransformGetter = _raycastHitType.GetMethod(
                "get_transform",
                BindingFlags.Public | BindingFlags.Instance);
        }

        _pushWithFalloffMethod = AccessTools.Method(
            typeof(Player),
            "CallTakeDamageAndAddForceAndFallWithFallof",
            new[]
            {
                typeof(float),
                typeof(Vector3),
                typeof(float),
                typeof(Vector3),
                typeof(float)
            });

        _pushBasicMethod = AccessTools.Method(
            typeof(Player),
            "CallTakeDamageAndAddForceAndFall",
            new[]
            {
                typeof(float),
                typeof(Vector3),
                typeof(float)
            });
    }

    public static void Tick(Player localPlayer)
    {
        Initialize();

        if (!CanPushNow())
        {
            return;
        }

        var forceSetting = GetSetting<PushForceSetting>();
        var playersSetting = GetSetting<CanPushPlayersSetting>();
        var monstersSetting = GetSetting<CanPushMonstersSetting>();
        var keySetting = GetSetting<PushKeySetting>();

        var pushKey = keySetting?.Keycode() ?? KeyCode.F;
        if (!IsKeyPressed(pushKey))
        {
            return;
        }

        var localHead = localPlayer.refs != null ? localPlayer.refs.headPos : null;
        if (localHead == null)
        {
            return;
        }

        if (!TryRaycast(localHead.position + localHead.forward * RayStartOffset, localHead.forward, RayDistance, out var hitTransform))
        {
            return;
        }

        var targetPlayer = ResolveTargetPlayer(hitTransform);
        if (targetPlayer == null || targetPlayer == localPlayer)
        {
            return;
        }

        var canPushPlayers = playersSetting?.Value != 0;
        var canPushMonsters = monstersSetting?.Value != 0;

        if (targetPlayer.ai)
        {
            if (!canPushMonsters)
            {
                return;
            }
        }
        else
        {
            if (!canPushPlayers)
            {
                return;
            }
        }

        var targetHead = targetPlayer.refs != null ? targetPlayer.refs.headPos : null;
        var targetPosition = targetHead != null ? targetHead.position : targetPlayer.transform.position;
        var localPosition = localHead.position;

        var rawDirection = targetPosition - localPosition;
        if (rawDirection.sqrMagnitude < MinimumDirectionSqrMagnitude)
        {
            rawDirection = localHead.forward;
        }

        var pushForce = Mathf.Max(0f, forceSetting?.Value ?? 250f);
        var forceVector = rawDirection.normalized * pushForce;

        if (!InvokePush(targetPlayer, forceVector, targetPosition))
        {
            LogReflectionFailureOnce();
            return;
        }

        _lastPushTime = Time.time;
    }

    private static bool CanPushNow()
    {
        return _lastPushTime < 0f || Time.time - _lastPushTime >= CooldownSeconds;
    }

    private static T? GetSetting<T>() where T : Setting
    {
        try
        {
            return GameHandler.Instance?.SettingsHandler?.GetSetting<T>();
        }
        catch
        {
            return null;
        }
    }

    private static bool IsKeyPressed(KeyCode key)
    {
        if (_getKeyDownMethod == null)
        {
            return false;
        }

        try
        {
            return (_getKeyDownMethod.Invoke(null, new object[] { key }) as bool?) == true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryRaycast(Vector3 origin, Vector3 direction, float distance, out Transform? hitTransform)
    {
        hitTransform = null;

        if (_raycastMethod == null || _raycastHitType == null || _raycastHitTransformGetter == null)
        {
            return false;
        }

        try
        {
            var hitInfo = Activator.CreateInstance(_raycastHitType);
            if (hitInfo == null)
            {
                return false;
            }

            var args = new[] { (object)origin, direction, hitInfo, distance };
            var didHit = (_raycastMethod.Invoke(null, args) as bool?) == true;
            if (!didHit)
            {
                return false;
            }

            hitTransform = _raycastHitTransformGetter.Invoke(args[2], null) as Transform;
            return hitTransform != null;
        }
        catch
        {
            return false;
        }
    }

    private static Player? ResolveTargetPlayer(Transform? transform)
    {
        var current = transform;

        while (current != null)
        {
            var player = current.GetComponent<Player>();
            if (player != null)
            {
                return player;
            }

            current = current.parent;
        }

        return null;
    }

    private static bool InvokePush(Player targetPlayer, Vector3 forceVector, Vector3 targetPosition)
    {
        try
        {
            if (_pushWithFalloffMethod != null)
            {
                _pushWithFalloffMethod.Invoke(
                    targetPlayer,
                    new object[]
                    {
                        0f,
                        forceVector,
                        FallMultiplier,
                        targetPosition,
                        FalloffRadius
                    });
                return true;
            }

            if (_pushBasicMethod != null)
            {
                _pushBasicMethod.Invoke(
                    targetPlayer,
                    new object[]
                    {
                        0f,
                        forceVector,
                        FallMultiplier
                    });
                return true;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[PushBlast] Failed to invoke push method: {ex}");
        }

        return false;
    }

    private static void LogReflectionFailureOnce()
    {
        if (_loggedReflectionFailure)
        {
            return;
        }

        _loggedReflectionFailure = true;
        Debug.LogWarning("[PushBlast] Could not resolve a compatible push method on Player.");
    }
}
