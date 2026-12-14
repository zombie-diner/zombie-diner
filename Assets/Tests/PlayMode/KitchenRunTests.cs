using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class KitchenRunTests
{
    [UnityTest]
    public IEnumerator BurgerFundsAWeaponPurchaseAndTheNextWave()
    {
        float previousTimeScale = Time.timeScale;
        try
        {
            yield return SceneManager.LoadSceneAsync("HalfwayDemo");
            Time.timeScale = 6f;
            yield return null;

            Component game = Find("GameManager", "GameManager");
            Component wallet = Find("GameManager", "PlayerWallet");
            Component quota = Find("GameManager", "RevenueQuota");
            Component wave = Find("WaveSpawner", "WaveSpawner");
            Component debug = Find("DebugTools", "DebugZombieKiller");

            yield return ClearFirstWave(wave, debug);
            Assert.That(Read<bool>(game, "IsIntermission"), Is.False, "The revenue quota is still due.");

            Component pan = Find("Pan", "CookingPan");
            Component patty = SpawnFrom("Patty crate");
            Call(patty, "PlaceOn", pan);
            yield return WaitFor(() => !Read<bool>(patty.GetComponent("Ingredient"), "NeedsCooking"),
                "the pan to cook the patty");

            Component orderQueue = Find("GameManager", "OrderQueue");
            yield return WaitFor(() => HasOrder(orderQueue, "Burger"), "a burger order");

            Component plate = SpawnFrom("Plate crate");
            Component layers = plate.GetComponent("Plate");
            Call(layers, "Add", SpawnFrom("Bun crate").GetComponent("Ingredient"));
            Call(layers, "Add", patty.GetComponent("Ingredient"));
            Call(layers, "Add", SpawnFrom("Lettuce crate").GetComponent("Ingredient"));
            Call(layers, "Add", SpawnFrom("Bun crate").GetComponent("Ingredient"));

            Component serving = Find("Serving counter", "ServingTable");
            Assert.That(Call(serving, "CanAccept", plate), Is.EqualTo(true));
            Call(plate, "PlaceOn", serving);
            Assert.That(Read<int>(wallet, "Balance"), Is.EqualTo(45));
            Assert.That(Read<int>(quota, "Earned"), Is.EqualTo(45));
            Assert.That(Read<bool>(game, "IsIntermission"), Is.True);

            Component player = Find("TestPlayer", "PlayerCarry");
            Call(Find("Shotgun shop", "ShopOffer"), "TryPurchase", player);
            Assert.That(Read<int>(wallet, "Balance"), Is.Zero);
            Component held = Read<Component>(player, "Held");
            Assert.That(held, Is.Not.Null);
            Assert.That(Read<ScriptableObject>(held.GetComponent("WeaponPickup"), "Weapon").name,
                Is.EqualTo("Shotgun"));

            yield return WaitFor(() => Read<int>(wave, "CurrentWave") == 2, "wave 2 after the shop closes");
            Assert.That(Read<bool>(game, "IsIntermission"), Is.False);
            Assert.That(Read<int>(quota, "Earned"), Is.Zero);
            Assert.That(Read<int>(quota, "Target"), Is.EqualTo(25));
        }
        finally
        {
            Time.timeScale = previousTimeScale;
        }
    }

    [UnityTest]
    public IEnumerator UnmetQuotaRestartsTheRunAtWaveOne()
    {
        float previousTimeScale = Time.timeScale;
        try
        {
            yield return SceneManager.LoadSceneAsync("HalfwayDemo");
            Time.timeScale = 8f;
            yield return null;

            Component wave = Find("WaveSpawner", "WaveSpawner");
            Component debug = Find("DebugTools", "DebugZombieKiller");
            Component player = Find("TestPlayer", "Health");
            Component quota = Find("GameManager", "RevenueQuota");
            float deadline = Read<float>(quota, "EndsAt");
            yield return ClearFirstWave(wave, debug);

            yield return WaitFor(() => player != null && Time.time >= deadline && Read<bool>(player, "IsDead"),
                "the quota to expire");
            yield return WaitFor(() => player == null, "the demo scene to reload");
            yield return null;

            Assert.That(Read<int>(Find("WaveSpawner", "WaveSpawner"), "CurrentWave"), Is.EqualTo(1));
            Assert.That(Read<int>(Find("GameManager", "PlayerWallet"), "Balance"), Is.Zero);
            Assert.That(Read<float>(Find("TestPlayer", "Health"), "Current"), Is.EqualTo(100f));
        }
        finally
        {
            Time.timeScale = previousTimeScale;
        }
    }

    private static IEnumerator ClearFirstWave(Component wave, Component debug)
    {
        yield return WaitFor(() => Read<int>(wave, "AliveCount") == 4, "all wave 1 zombies to spawn");
        Call(debug, "KillAll");
        Assert.That(Read<bool>(wave, "WaveActive"), Is.False);
    }

    private static bool HasOrder(Component orderQueue, string recipeName)
    {
        foreach (ScriptableObject recipe in Read<IEnumerable>(orderQueue, "Pending"))
        {
            if (recipe.name == recipeName) return true;
        }
        return false;
    }

    private static Component SpawnFrom(string crateName)
    {
        Component crate = Find(crateName, "FoodCrate");
        return (Component)Call(crate, "Spawn", crate.transform);
    }

    private static Component Find(string objectName, string componentName)
    {
        GameObject obj = GameObject.Find(objectName);
        Assert.That(obj, Is.Not.Null, objectName);
        Component component = obj.GetComponent(componentName);
        Assert.That(component, Is.Not.Null, $"{objectName} needs {componentName}");
        return component;
    }

    // Gameplay scripts are in Unity's predefined Assembly-CSharp assembly.
    private static T Read<T>(Component target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, propertyName);
        return (T)property.GetValue(target);
    }

    private static object Call(Component target, string methodName, params object[] args)
    {
        MethodInfo method = target.GetType().GetMethod(methodName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, methodName);
        return method.Invoke(target, args);
    }

    private static IEnumerator WaitFor(Func<bool> condition, string milestone)
    {
        float deadline = Time.realtimeSinceStartup + 25f;
        while (!condition())
        {
            if (Time.realtimeSinceStartup >= deadline)
                Assert.Fail($"Timed out waiting for {milestone}.");
            yield return null;
        }
    }
}
