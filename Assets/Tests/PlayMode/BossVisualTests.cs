#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class BossVisualTests : ScopeBTestFixture
{
    [UnityTest, Timeout(180000)]
    public IEnumerator WaveTen_PlayingFor45Seconds_ShowsDodgeAndBossHealthWithNormalPressure()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        var player = game.Player;
        Vector3 arenaCenter = player.transform.position;
        Assert.That(NavMesh.SamplePosition(arenaCenter + new Vector3(2.5f, 0f, -5.5f),
            out NavMeshHit approach, 0.5f, NavMesh.AllAreas), Is.True);
        Assert.That(Vector3.Distance(approach.position, arenaCenter), Is.GreaterThan(5f));

        var markers = LevelManager.Instance.CurrentMap.ZombieSpawnPoints;
        var markerPositions = new Vector3[markers.Count];
        for (int i = 0; i < markerPositions.Length; i++)
        {
            markerPositions[i] = markers[i].position;
            markers[i].position = approach.position;
        }

        typeof(GamePlayController).GetField("m_remainingTime", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(game, 45f);
        string stem = ".verification/scope-b/task07-visual-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        File.WriteAllText(stem + ".txt", "45 gameplay seconds at timeScale=1. First named approach staged on a cloned map instance. Movement and fire use Gamepad actions.\n");
        var pad = InputSystem.AddDevice<Gamepad>();
        var seenKinds = new HashSet<string>();
        ZombieController boss = null;
        BossAoEController stomp = null;
        bool dodgeStarted = false;
        bool dodgeProved = false;
        bool ringFrameSaved = false;
        bool lootSeen = false;
        bool damageTextSeen = false;
        float wingTime = 0f;
        float healthBeforeDodge = 0f;
        float angle = 0f;
        int safetyHeals = 0;
        Vector3 ringCenter = Vector3.zero;
        Vector2 escape = Vector2.zero;
        void RecordBoss(ZombieController zombie)
        {
            boss = zombie;
            stomp = boss.GetComponent<BossAoEController>();
            Assert.That(stomp, Is.Not.Null);
            for (int i = 0; i < markerPositions.Length; i++)
                markers[i].position = markerPositions[i];
        }

        spawner.BossSpawned += RecordBoss;
        try
        {
            player.GetComponent<PlayerInput>().SwitchCurrentControlScheme("GamePad", pad);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            while (game.IsRunActive)
            {
                game.OnUpdate();
                if (!game.IsRunActive)
                    break;

                ZombieController nearest = null;
                float nearestDistance = float.PositiveInfinity;
                foreach (var zombie in Object.FindObjectsByType<ZombieController>())
                {
                    if (!zombie.IsSpawnReady || !zombie.Stats.IsAlive)
                        continue;

                    var data = zombie.Stats.Data;
                    if (seenKinds.Add(data.name))
                        File.AppendAllText(stem + ".txt", $"{45f - game.RemainingTime:F2}s saw {data.name}\n");
                    if (!dodgeStarted && data.GuaranteedGunDrop != null)
                    {
                        zombie.Stats.TakeDamage(new DamageInfo(10000f, zombie.transform.position, Vector3.forward, 0f, null));
                        continue;
                    }

                    float distance = (zombie.transform.position - player.transform.position).sqrMagnitude;
                    if (zombie != boss && distance < nearestDistance)
                    {
                        nearest = zombie;
                        nearestDistance = distance;
                    }
                }

                var move = Vector2.zero;
                var aim = Vector2.zero;
                if (stomp != null && stomp.IsWindingUp && !dodgeStarted)
                {
                    dodgeStarted = true;
                    wingTime = Time.time;
                    healthBeforeDodge = player.Stats.CurrentHealth;
                    ringCenter = boss.transform.position;
                    escape = Flatten(player.transform.position - ringCenter).normalized;
                    File.AppendAllText(stem + ".txt", $"Wind-up center {ringCenter}. Player at {player.transform.position}, HP {healthBeforeDodge}.\n");
                }
                if (dodgeStarted && !dodgeProved)
                {
                    if (stomp.IsWindingUp)
                    {
                        move = escape;
                        aim = Flatten(ringCenter - player.transform.position).normalized;
                        if (!ringFrameSaved && Time.time - wingTime > 0.42f)
                        {
                            ringFrameSaved = true;
                            ScreenCapture.CaptureScreenshot(stem + "-windup.png");
                        }
                    }
                    else
                    {
                        dodgeProved = true;
                        float distance = Flatten(player.transform.position - ringCenter).magnitude;
                        Assert.That(distance, Is.GreaterThan(3f));
                        Assert.That(player.Stats.CurrentHealth, Is.EqualTo(healthBeforeDodge));
                        File.AppendAllText(stem + ".txt", $"Gamepad dodge resolved at {distance:F2}m, HP {player.Stats.CurrentHealth}.\n");
                        ScreenCapture.CaptureScreenshot(stem + "-dodge.png");
                    }
                }
                else if (dodgeProved)
                {
                    Vector3 waypoint = arenaCenter + new Vector3(7f * Mathf.Cos(angle), 0f, 5f * Mathf.Sin(angle));
                    move = Flatten(waypoint - player.transform.position);
                    if (move.sqrMagnitude < 1.45f)
                        angle += Mathf.PI / 4f;
                    move = move.normalized;
                    if (nearest != null)
                        aim = Flatten(nearest.transform.position - player.transform.position).normalized;
                    if (player.ActiveWeapon.AmmoInMagazine == 0)
                        player.onReloadGun();
                    if (player.Stats.CurrentHealth < 40f)
                    {
                        player.Stats.RestoreFullHealth();
                        safetyHeals++;
                    }
                }

                if (!lootSeen && Object.FindObjectsByType<WeaponPickup>().Length > 0)
                    lootSeen = true;
                if (!damageTextSeen && Object.FindAnyObjectByType<DamageNumberView>() != null &&
                    boss != null && boss.Stats.CurrentHealth < 1200f)
                {
                    damageTextSeen = true;
                    ScreenCapture.CaptureScreenshot(stem + "-damage-number.png");
                }

                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = move, rightStick = aim });
                yield return null;
            }

            File.AppendAllText(stem + ".txt",
                $"Win {game.LastRunResult.isWin}; timer {game.RemainingTime:F2}s; safety heals {safetyHeals}; ground pickup observed {lootSeen}; boss damage text observed {damageTextSeen}.\n");
            Assert.That(game.LastRunResult.isWin, Is.True);
            Assert.That(seenKinds, Does.Contain("Walker").And.Contain("Runner").And.Contain("Tank").And.Contain("BossBrute"));
            Assert.That(dodgeProved && ringFrameSaved, Is.True);
            Assert.That(lootSeen, Is.True);
            Assert.That(damageTextSeen, Is.True);
        }
        finally
        {
            spawner.BossSpawned -= RecordBoss;
            InputSystem.RemoveDevice(pad);
        }
    }

    private static Vector2 Flatten(Vector3 direction)
    {
        return new Vector2(direction.x, direction.z);
    }
}
#endif
