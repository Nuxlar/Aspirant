using BepInEx;
using EntityStates.Seeker;
using R2API;
using RoR2;
using RoR2.ContentManagement;
using RoR2.Projectile;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Aspirant
{
  [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
  public class Main : BaseUnityPlugin
  {
    public const string PluginGUID = PluginAuthor + "." + PluginName;
    public const string PluginAuthor = "Nuxlar";
    public const string PluginName = "Aspirant";
    public const string PluginVersion = "1.0.0";

    internal static Main Instance { get; private set; }
    public static string PluginDirectory { get; private set; }

    public static GameObject laserTracer;
    public static GameObject laserImpactEffect;
    public static GameObject laserMuzzleEffect;

    public void Awake()
    {
      Instance = this;

      Log.Init(Logger);

      LoadAssets();
      TweakAssets();

      On.EntityStates.Seeker.SpiritPunch.OnEnter += Glorp;
    }

    private void Glorp(On.EntityStates.Seeker.SpiritPunch.orig_OnEnter orig, SpiritPunch self)
    {
      self.outer.SetState(new SpiritLaser());
    }

    private void AddContent()
    {
      ContentAddition.AddEntityState<SpiritLaser>(out _);
    }

    private static void TweakAssets()
    {
      AssetReferenceT<GameObject> m1ProjectileRef = new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Seeker.SpiritPunchProjectile_prefab);
      AssetAsyncReferenceManager<GameObject>.LoadAsset(m1ProjectileRef).Completed += (obj) =>
      {
        AssetReferenceT<GameObject> effectRef = new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Seeker.SpiritPunchOmniImpactVFX_prefab);
        GameObject impactEffect = AssetAsyncReferenceManager<GameObject>.LoadAsset(effectRef).WaitForCompletion();
        /*
        GameObject projectile = obj.Result;
        ProjectileImpactExplosion pie = projectile.AddComponent<ProjectileImpactExplosion>();
        pie.impactOnWorld = true;
        pie.destroyOnEnemy = false;
        pie.destroyOnWorld = true;
        pie.lifetime = 0.75f;
        pie.lifetimeAfterImpact = 0.05f;
        pie.impactEffect = impactEffect;
        pie.blastRadius = 2.5f;
        pie.hasImpact = true;
*/
        // projectile.GetComponent<SphereCollider>().isTrigger = false;
        // PrefabAPI.InstantiateClone(projectile, "SpiritPalmProjectileNux");
      };
      AssetReferenceT<GameObject> tracerRef = new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_VoidSurvivor.VoidSurvivorBeamTracer_prefab);
      AssetAsyncReferenceManager<GameObject>.LoadAsset(tracerRef).Completed += (x) =>
      {
        GameObject originalPrefab = x.Result;
        GameObject newPrefab = PrefabAPI.InstantiateClone(originalPrefab, "SpiritLaserNux");
        AssetReferenceT<Material> matRef = new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Seeker.matSpiritPunchSoftRay_mat);
        Material baseMat = AssetAsyncReferenceManager<Material>.LoadAsset(matRef).WaitForCompletion();
        Material newMat = new Material(baseMat);
        LineRenderer line = newPrefab.GetComponent<LineRenderer>();
        line.material = newMat;
        //Tracer tracer = newPrefab.GetComponent<Tracer>();
        // tracer.speed = 360f;
        //tracer.length = 100f;
        ContentAddition.AddEffect(newPrefab);
        laserTracer = newPrefab;
      };
    }
    private static void LoadAssets()
    {
      AssetReferenceT<GameObject> impactRef = new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Seeker.SpiritPunchOmniImpactVFX_prefab);
      AssetAsyncReferenceManager<GameObject>.LoadAsset(impactRef).Completed += (x) =>
      {
        laserImpactEffect = x.Result;
      };
      AssetReferenceT<GameObject> muzzleRef = new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Seeker.SpiritPunchOmniImpactVFX_prefab);
      AssetAsyncReferenceManager<GameObject>.LoadAsset(muzzleRef).Completed += (x) =>
      {
        GameObject killingMyself = x.Result;
        GameObject newKms = PrefabAPI.InstantiateClone(killingMyself, "kms");
        foreach (Transform child in newKms.transform)
        {
          child.localScale /= 3f;
        }
        ContentAddition.AddEffect(newKms);
        laserMuzzleEffect = newKms;
      };
    }
  }
}